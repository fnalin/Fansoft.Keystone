# Workspace Instructions - Fansoft.Keystone

## Purpose
These instructions guide AI agents working in this repository.
Use them for implementation and reviews, always aligned with the architecture decisions.

## Source Of Truth
- Architecture: [FANSOFT-KEYSTONE-ARQUITETURA.md](../FANSOFT-KEYSTONE-ARQUITETURA.md)
- Execution plan: [plan-fansoftKeystone.prompt.md](../plan-fansoftKeystone.prompt.md)

Link to those files instead of re-describing their full content.

## Project Structure
- Solution: [src/Fansoft.Keystone.slnx](../src/Fansoft.Keystone.slnx)
- Backend API: [src/Fansoft.Keystone.Api](../src/Fansoft.Keystone.Api)
- Frontend MVC: [src/Fansoft.Keystone.Web](../src/Fansoft.Keystone.Web)
- Database container: [compose.yml](../compose.yml)

## Run Commands
Run from repository root.

1. Start database
   - `docker compose -f compose.yml up -d`
2. Run API
   - `dotnet run --project src/Fansoft.Keystone.Api/Fansoft.Keystone.Api.csproj`
3. Run MVC
   - `dotnet run --project src/Fansoft.Keystone.Web/Fansoft.Keystone.Web.csproj`
4. Build solution
   - `dotnet build src/Fansoft.Keystone.slnx`

## Architecture Boundaries
- API and MVC are independent apps communicating only via HTTP/JSON.
- API owns data access and EF Core DbContext.
- MVC must not access the database directly.
- Authentication layers:
  - API: JWT Bearer
  - MVC: Cookie auth + JWT stored in session for API calls

## Domain And Security Conventions
- Permission format must be exactly `Resource.Action` (example: `Customers.View`).
- Authorization is permission-based, not role-based.
- JWT must carry permissions claim collection under `permissions`.
- Keep roles dynamic and permission assignment data-driven.
- Do not introduce ASP.NET Identity unless explicitly requested.

## Implementation Conventions
- Keep target framework at `net10.0` unless explicitly changed.
- Follow feature folders planned in architecture for API (`Endpoints`, `Services`, `Dtos`, `Entities`, `Data`).
- Keep naming consistent with existing namespace prefix `Fansoft.Keystone`.
- Prefer small, reviewable commits/changes by phase.

## Pitfalls To Avoid
- Do not hardcode production secrets; current SQL password is for local development only.
- Ensure API CORS allows MVC origin when cross-origin requests are introduced.
- Keep API and MVC ports consistent with launch profiles and appsettings.
- Do not duplicate architecture tables/specs in new docs; reference the architecture file.

## Review Order
When reviewing changes, prioritize in this order:
1. Functional regressions
2. Auth and authorization safety
3. Alignment with architecture decisions
4. Validation and error handling
5. Test coverage gaps

## Definition Of Done Per Increment
- Code builds successfully.
- Local DB starts and app connects correctly.
- New endpoints enforce expected permission policy.
- MVC flow works with JWT session forwarding.
- Changes are consistent with architecture and plan documents.
