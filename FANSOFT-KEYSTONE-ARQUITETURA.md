# Fansoft.Keystone — Arquitetura .NET 10 — Backend WebAPI + Frontend MVC

> Documento de referência para implementação. Todas as decisões estão fechadas.

---

## 1. Visão Geral

Dois projetos independentes se comunicando via HTTP/JSON:

```
┌─────────────────────┐         HTTP/JSON          ┌─────────────────────┐
│   Frontend (MVC)    │  ◄────────────────────►     │   Backend (WebAPI)  │
│   :5010             │                             │   :5020             │
│                     │                             │                     │
│  - Razor Views      │                             │  - Minimal API      │
│  - HttpClient       │                             │  - EF Core          │
│  - Cookie Auth      │                             │  - JWT Auth         │
│    (session local)  │                             │  - SQL Server       │
└─────────────────────┘                             └────────┬────────────┘
                                                             │
                                                    ┌────────▼────────────┐
                                                    │  Azure SQL Edge     │
                                                    │  Container Docker   │
                                                    │  ARM64 (Mac M1)    │
                                                    │  :1433              │
                                                    └─────────────────────┘
```

**Execução:**
- SQL Server → Docker Compose (Azure SQL Edge, ARM64 nativo, com volume)
- API e MVC → `dotnet run` local

---

## 2. Stack Tecnológica

| Componente       | Tecnologia                          |
|------------------|-------------------------------------|
| Backend          | .NET 10, Minimal API                |
| Frontend         | ASP.NET Core MVC 10, Razor Views   |
| ORM              | Entity Framework Core               |
| Banco de Dados   | Azure SQL Edge (container ARM64)    |
| Autenticação API | JWT Bearer com permissions claims   |
| Autenticação MVC | Cookie Authentication               |
| Hash de Senha    | BCrypt                              |
| UI               | Bootstrap (simples)                 |
| Comunicação      | HttpClient (MVC → API)              |

---

## 3. Fluxo de Autenticação

### Duas camadas:

**API → JWT com Permissions no token**

A API emite JWTs. O token carrega as claims de permissions resolvidas a partir das roles do usuário. Endpoints protegidos validam o Bearer token e as permissions via policies.

**MVC → Cookie Authentication com JWT armazenado**

O MVC recebe usuário/senha, chama a API, recebe o JWT, cria cookie de autenticação com as claims espelhadas, e armazena o JWT na sessão para reenviar nas chamadas subsequentes.

### Fluxo passo a passo:

```
Usuário → [Login Form MVC] → MVC AuthController
    → HttpClient POST /api/auth/login { email, senha }
        → API valida credenciais no banco
        → API resolve permissions do usuário (User → UserRoles → Roles → RolePermissions → Permissions)
        → API gera JWT com claims:
            {
              "sub": "user-id",
              "email": "admin@keystone.local",
              "permissions": [
                "Customers.View",
                "Customers.Create",
                "Customers.Edit",
                "Customers.Delete",
                "Users.View",
                ...
              ]
            }
        → Retorna { token, expiration }
    ← MVC recebe o JWT
    ← MVC cria cookie de autenticação com claims extraídas do JWT
    ← MVC armazena o JWT na sessão (para reenviar nas próximas chamadas à API)
    → Redirect para Home

Chamadas subsequentes:
    MVC Controller → HttpClient com header "Authorization: Bearer {jwt}"
        → API valida token e permissions → retorna dados
```

---

## 4. Sistema de Permissões Granulares

### Conceito

Autorização por **Permission** (Resource + Action) vinculada a **Roles**. Não é autorização direta por Role.

```
Users ──┐
        ├── UserRoles ──┐
Roles ──┘               │
        ┌───────────────┘
        ├── RolePermissions ──┐
Permissions ──────────────────┘
```

### Permissions (Seed)

Combinações de Resource × Action, criadas automaticamente no seed:

| Resource    | View | Create | Edit | Delete |
|-------------|------|--------|------|--------|
| Customers   | ✓    | ✓      | ✓    | ✓      |
| Users       | ✓    | ✓      | ✓    | ✓      |
| Roles       | ✓    | ✓      | ✓    | ✓      |
| Permissions | ✓    | —      | —    | —      |

### Roles de Seed com Permissions

**Admin (Deus)**
- TODAS as permissions

**Manager (Opera clientes, visualiza o resto)**
- Customers.View, Customers.Create, Customers.Edit (sem Delete)
- Users.View
- Roles.View

**Viewer (Só leitura)**
- Customers.View
- Users.View
- Roles.View

> Roles são dinâmicas — o Admin pode criar novas roles e atribuir qualquer combinação de permissions.

### Autorização na API

```csharp
// Registro das policies (Program.cs)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Customers.View", p =>
        p.RequireClaim("permissions", "Customers.View"));
    options.AddPolicy("Customers.Create", p =>
        p.RequireClaim("permissions", "Customers.Create"));
    options.AddPolicy("Customers.Edit", p =>
        p.RequireClaim("permissions", "Customers.Edit"));
    options.AddPolicy("Customers.Delete", p =>
        p.RequireClaim("permissions", "Customers.Delete"));
    // ... demais resources
});

// Uso nos endpoints
app.MapGet("/api/customers", handler).RequireAuthorization("Customers.View");
app.MapPost("/api/customers", handler).RequireAuthorization("Customers.Create");
app.MapPut("/api/customers/{id}", handler).RequireAuthorization("Customers.Edit");
app.MapDelete("/api/customers/{id}", handler).RequireAuthorization("Customers.Delete");
```

---

## 5. Modelo de Dados (6 tabelas)

### Users
| Campo        | Tipo              | Restrição      |
|--------------|-------------------|----------------|
| Id           | uniqueidentifier  | PK             |
| Name         | nvarchar(200)     |                |
| Email        | nvarchar(200)     | Unique         |
| PasswordHash | nvarchar(500)     |                |
| IsActive     | bit               | Default true   |
| CreatedAt    | datetime2         |                |
| UpdatedAt    | datetime2         |                |

### Roles
| Campo       | Tipo              | Restrição      |
|-------------|-------------------|----------------|
| Id          | uniqueidentifier  | PK             |
| Name        | nvarchar(100)     | Unique         |
| Description | nvarchar(300)     |                |
| IsActive    | bit               | Default true   |
| CreatedAt   | datetime2         |                |

### UserRoles
| Campo  | Tipo              | Restrição      |
|--------|-------------------|----------------|
| UserId | uniqueidentifier  | FK → Users     |
| RoleId | uniqueidentifier  | FK → Roles     |
| PK composta (UserId, RoleId)                 |

### Permissions
| Campo       | Tipo              | Restrição              |
|-------------|-------------------|------------------------|
| Id          | uniqueidentifier  | PK                     |
| Resource    | nvarchar(100)     | Unique(Resource+Action)|
| Action      | nvarchar(50)      | Unique(Resource+Action)|
| Description | nvarchar(300)     |                        |

### RolePermissions
| Campo        | Tipo              | Restrição          |
|--------------|-------------------|--------------------|
| RoleId       | uniqueidentifier  | FK → Roles         |
| PermissionId | uniqueidentifier  | FK → Permissions   |
| PK composta (RoleId, PermissionId)                      |

### Customers
| Campo     | Tipo              | Restrição      |
|-----------|-------------------|----------------|
| Id        | uniqueidentifier  | PK             |
| Name      | nvarchar(200)     |                |
| Email     | nvarchar(200)     |                |
| Phone     | nvarchar(50)      |                |
| Document  | nvarchar(50)      |                |
| IsActive  | bit               | Default true   |
| CreatedAt | datetime2         |                |
| UpdatedAt | datetime2         |                |

---

## 6. Estrutura dos Projetos

### Backend — Fansoft.Keystone.Api

```
Fansoft.Keystone.Api/
├── Program.cs                   ← Configuração + registro de endpoints
├── appsettings.json             ← ConnectionString, JWT settings
├── Data/
│   ├── AppDbContext.cs
│   ├── Seed/
│   │   └── DataSeeder.cs        ← Cria permissions, roles, admin
│   └── Migrations/
├── Entities/
│   ├── User.cs
│   ├── Role.cs
│   ├── UserRole.cs
│   ├── Permission.cs
│   ├── RolePermission.cs
│   └── Customer.cs
├── Dtos/
│   ├── Auth/
│   │   ├── LoginRequest.cs
│   │   └── LoginResponse.cs
│   ├── Customer/
│   │   ├── CustomerRequest.cs
│   │   └── CustomerResponse.cs
│   ├── User/
│   │   ├── UserRequest.cs
│   │   └── UserResponse.cs
│   └── Role/
│       ├── RoleRequest.cs
│       └── RoleResponse.cs
├── Services/
│   ├── AuthService.cs           ← Login, geração JWT
│   ├── PermissionService.cs     ← Resolve permissions do usuário
│   └── PasswordHasher.cs        ← BCrypt wrapper
└── Endpoints/
    ├── AuthEndpoints.cs         ← POST /api/auth/login
    ├── CustomerEndpoints.cs     ← CRUD /api/customers
    ├── UserEndpoints.cs         ← CRUD /api/users
    ├── RoleEndpoints.cs         ← CRUD /api/roles (inclui atribuir permissions)
    └── PermissionEndpoints.cs   ← GET /api/permissions (lista disponíveis)
```

### Frontend — Fansoft.Keystone.Web

```
Fansoft.Keystone.Web/
├── Program.cs                   ← Configuração, Cookie Auth, HttpClient
├── appsettings.json             ← URL da API
├── Controllers/
│   ├── AuthController.cs        ← Login/Logout
│   ├── CustomerController.cs    ← CRUD Clientes
│   ├── UserController.cs        ← CRUD Usuários (atribuir roles)
│   ├── RoleController.cs        ← CRUD Roles (atribuir permissions)
│   └── PermissionController.cs  ← Listagem de permissions
├── Models/                      ← ViewModels
│   ├── LoginViewModel.cs
│   ├── CustomerViewModel.cs
│   ├── UserViewModel.cs
│   └── RoleViewModel.cs
├── Views/
│   ├── Auth/
│   │   └── Login.cshtml
│   ├── Customer/
│   │   ├── Index.cshtml
│   │   ├── Create.cshtml
│   │   ├── Edit.cshtml
│   │   ├── Details.cshtml
│   │   └── Delete.cshtml
│   ├── User/
│   │   ├── Index.cshtml
│   │   ├── Create.cshtml
│   │   └── Edit.cshtml          ← Inclui atribuição de roles
│   ├── Role/
│   │   ├── Index.cshtml
│   │   ├── Create.cshtml
│   │   └── Edit.cshtml          ← Inclui atribuição de permissions
│   └── Shared/
│       ├── _Layout.cshtml       ← Menu dinâmico por permission
│       └── _ValidationScripts.cshtml
├── Services/
│   ├── ApiClient.cs             ← HttpClient wrapper centralizado
│   └── TokenStore.cs            ← Gerencia JWT na sessão
└── TagHelpers/
    └── PermissionTagHelper.cs   ← <div permission="Customers.Delete">
```

---

## 7. Docker Compose

```yaml
services:
  sqlserver:
    image: mcr.microsoft.com/azure-sql-edge:latest
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: "Keystone@12345"
    ports:
      - "1433:1433"
    volumes:
      - sqldata:/var/opt/mssql

volumes:
  sqldata:
```

> Azure SQL Edge: imagem ARM64 nativa, compatível com EF Core e T-SQL.

---

## 8. Endpoints da API

### Auth
| Método | Rota              | Permissão | Descrição         |
|--------|-------------------|-----------|-------------------|
| POST   | /api/auth/login   | Anônimo   | Login, retorna JWT|

### Customers
| Método | Rota                  | Permissão        | Descrição         |
|--------|-----------------------|------------------|-------------------|
| GET    | /api/customers        | Customers.View   | Listar            |
| GET    | /api/customers/{id}   | Customers.View   | Detalhe           |
| POST   | /api/customers        | Customers.Create | Criar             |
| PUT    | /api/customers/{id}   | Customers.Edit   | Editar            |
| DELETE | /api/customers/{id}   | Customers.Delete | Excluir           |

### Users
| Método | Rota                       | Permissão     | Descrição              |
|--------|----------------------------|---------------|------------------------|
| GET    | /api/users                 | Users.View    | Listar                 |
| GET    | /api/users/{id}            | Users.View    | Detalhe com roles      |
| POST   | /api/users                 | Users.Create  | Criar com roles        |
| PUT    | /api/users/{id}            | Users.Edit    | Editar + atualizar roles|
| DELETE | /api/users/{id}            | Users.Delete  | Desativar              |

### Roles
| Método | Rota                       | Permissão     | Descrição                  |
|--------|----------------------------|---------------|----------------------------|
| GET    | /api/roles                 | Roles.View    | Listar                     |
| GET    | /api/roles/{id}            | Roles.View    | Detalhe com permissions    |
| POST   | /api/roles                 | Roles.Create  | Criar com permissions      |
| PUT    | /api/roles/{id}            | Roles.Edit    | Editar + atualizar perms   |
| DELETE | /api/roles/{id}            | Roles.Delete  | Desativar                  |

### Permissions
| Método | Rota               | Permissão        | Descrição              |
|--------|---------------------|------------------|------------------------|
| GET    | /api/permissions    | Permissions.View | Listar todas disponíveis|

---

## 9. Seed Inicial

O `DataSeeder` executa no startup e cria:

1. **Todas as Permissions** (Resource × Action)
2. **3 Roles**: Admin, Manager, Viewer (com suas permissions)
3. **1 Usuário Admin**: admin@keystone.local / Admin@123

---

## 10. Decisões Fechadas

| Item              | Decisão                                                    |
|-------------------|------------------------------------------------------------|
| SQL Server        | Azure SQL Edge via Docker Compose, volume persistente      |
| Identity          | Sem ASP.NET Identity — tabelas manuais, BCrypt             |
| Roles             | Dinâmicas, CRUD completo                                   |
| Permissões        | Granulares (Resource + Action), vinculadas a Roles         |
| JWT               | Carrega lista de permissions como claims                   |
| MVC Auth          | Cookie com claims espelhadas do JWT                        |
| Refresh Token     | Não (escopo demo)                                          |
| UI                | Bootstrap simples                                          |
| DbContext         | Apenas na API, MVC não acessa banco                        |
| Execução          | SQL no container, API e MVC via dotnet run                 |
