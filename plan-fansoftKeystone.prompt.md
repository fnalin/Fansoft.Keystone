## Plan: Construção incremental do Fansoft.Keystone

Implementar a solução em fatias verticais pequenas, começando por fundação de backend e autenticação, validando cada etapa antes de seguir. As revisões focarão primeiro em risco funcional e segurança (auth/permissões), depois consistência arquitetural e qualidade.

**Steps**
1. Fase 0 - Preparação do repositório: criar solução .NET com projetos API e MVC, definir estrutura de pastas conforme arquitetura e configurar referências básicas. Dependência: nenhuma.
2. Fase 1 - Modelo e persistência: implementar entidades, AppDbContext, mappings, migrations iniciais e docker compose do SQL Edge. Depende da etapa 1.
3. Fase 2 - Segurança base: implementar BCrypt, login, geração JWT com claims de permissions, policies de autorização e DataSeeder (permissions, roles, admin). Depende da etapa 2.
4. Fase 3 - Endpoints de domínio: implementar Auth, Customers, Users, Roles e Permissions conforme rotas definidas. Depende da etapa 3.
5. Fase 4 - MVC e integração: implementar Cookie Auth, TokenStore, ApiClient e fluxos de telas/controles por permissão. Depende da etapa 4.
6. Fase 5 - Hardening e validação final: testes de autorização por perfil (Admin/Manager/Viewer), validação de menus condicionais, smoke tests E2E e ajustes finais. Depende da etapa 5.
7. Ciclo de revisão incremental: a cada PR/etapa, revisar em ordem: regressão funcional, segurança de auth/autorização, consistência com arquitetura, validação/erros, cobertura mínima de testes. Paralelo às etapas 2-6.

**Relevant files**
- /Users/fabianonalin/Development/estudos/sistemas/Fansoft.Keystone/FANSOFT-KEYSTONE-ARQUITETURA.md - fonte de verdade da arquitetura e critérios de aceitação

**Verification**
1. Subir banco local com Docker e validar conectividade da API.
2. Executar migrations e confirmar tabelas (Users, Roles, UserRoles, Permissions, RolePermissions, Customers).
3. Validar login e emissão de JWT com claim permissions.
4. Validar autorização por policy nos endpoints (incluindo negativas 401/403).
5. Validar fluxo MVC completo: login, armazenamento do token, chamadas autenticadas e renderização condicional por permission.
6. Rodar testes automatizados disponíveis e smoke manual por perfil Admin/Manager/Viewer.

**Decisions**
- Incluído: construção incremental guiada pelo documento de arquitetura e revisões por checkpoint.
- Excluído por enquanto: otimizações avançadas, refresh token e mudanças de escopo fora do documento.
- Critério de handoff por etapa: somente após evidência de execução local e checks mínimos de auth/autorização.

**Further Considerations**
1. Definir convenção de checkpoints para revisão (por fase completa ou por feature vertical curta).
2. Opcional: criar .github/copilot-instructions.md para padronizar como eu devo revisar seu código em todas as próximas interações.
