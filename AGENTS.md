# AGENTS.md

This file provides authoritative guidance for working in the **AydoganERP** repository.

## Project Overview

AydoganERP is a multi-tenant Modular Monolith ERP built with .NET 9, PostgreSQL (with Row-Level Security), MassTransit + RabbitMQ, Carter minimal APIs, and Vue 3 (`src/WebUI`).

## Solution & Module Structure

- `src/BuildingBlocks/`: Shared primitives (`BuildingBlocks.Domain`, `BuildingBlocks.Application`, `BuildingBlocks.Infrastructure`)
- `src/Modules/<Module>/`: Self-contained business modules (`CompanySettings`, `Customers`, `EInvoice`, `Finance`, `Identity`, `Inventory`, `Shared`, `SystemReference`, `TenantManagement`), each split into:
  - `<Module>.Domain` — Entities, enums (`Enums/`), value objects, domain rules
  - `<Module>.Contracts` — Cross-module interfaces and integration events
  - `<Module>.Application` — Strict Vertical Slice CQRS (`Features/<Aggregate>/Commands|Queries/<UseCase>/`)
  - `<Module>.Infrastructure` — Module `DbContext` (with RLS where tenant-scoped), EF configurations, consumers, services
  - `<Module>.Endpoints` — Thin Carter HTTP endpoint adapters split by aggregate (`<Aggregate>Endpoints.cs`)
- `src/WebAPI/AydoganERP.WebAPI/`: Composition root (`Program.cs`), middleware, host configuration
- `src/Tests/AydoganERP.Tests/`: Unit and integration tests

## Mandatory Architectural Rules

Detailed binding rules are split into focused documents (all `.md` files must stay ≤ 200 lines):

- **CQRS & Application Layer:** [docs/rules/cqrs-architecture.md](docs/rules/cqrs-architecture.md)
  - Always use `ICommand<T>` / `ICommandHandler<,>` for writes and `IQuery<T>` / `IQueryHandler<,>` with `.AsNoTracking()` for reads.
  - One use case per folder, one file per responsibility (no mega-files).
  - Zero `DbContext` or business logic in Endpoints; register each module via `Add<Module>Application()` and `Add<Module>Infrastructure(IConfiguration)`.
- **Messaging (Transactional Outbox & Inbox):** [docs/rules/messaging-outbox-inbox.md](docs/rules/messaging-outbox-inbox.md)
  - Never call `IPublishEndpoint.Publish(...)` directly; always persist to `OutboxMessages` in the same DB transaction.
  - Every `IConsumer<T>` must wrap execution in `db.TryExecuteInboxAsync(...)`.
- **Cross-Module Queries & Read Models:** [docs/rules/cross-module-queries.md](docs/rules/cross-module-queries.md)
  - Use an Outbox/Inbox-fed RLS read-model snapshot for sortable/filterable cross-module list data; use batch `<Module>.Contracts` readers for real-time lookups (never cross-module `DbContext`/schema joins or N+1 calls).
  - Annotate cross-module, sortable, or filterable DTO properties with `[ApiField(...)]` so OpenAPI emits `x-source-module`, `x-freshness`, `x-sortable`, `x-sort-key`, and `x-filterable`.
- **Backend-Driven & Thin Frontend:** [docs/rules/backend-driven-thin-frontend.md](docs/rules/backend-driven-thin-frontend.md)
  - Backend is the single source of truth for all business logic, calculations, state transitions (`canEdit`/`allowedActions`), server-side paging/filtering, reference data, and validation; never trust client-computed totals or duplicate domain rules/joins in the UI.
- **HTTP Idempotency-Key:** [docs/rules/http-idempotency.md](docs/rules/http-idempotency.md)
  - All new side-effecting `POST`/`PATCH` endpoints must support `Idempotency-Key` via `IdempotencyMiddleware`; critical financial, monetary, and stock-mutating `POST` endpoints must chain `.RequireIdempotencyKey()`.
  - Only stateless/read-like `POST` endpoints may opt out via `.DisableIdempotency()`.
  - Clients must send a unique `Idempotency-Key` (UUID v4) per user action and reuse it on retries.
- **Enums & File Organization:** [docs/rules/enum-organization.md](docs/rules/enum-organization.md)
  - Use standard C# `enum` types with explicit values (never `const int` static classes).
  - Strictly one enum per `<EnumName>.cs` file — never embedded in entities, services, helpers, commands, queries, or bundled `*Enums.cs` files.
  - Place Domain, Contracts, and library enums in `Enums/` with folder-matching namespaces (`<Project>.Enums`).
- **Multi-Tenant Architecture & RLS:** [architecture.md](architecture.md)
- **Subagent Delegation (Gemini Helium):** [docs/rules/subagent-delegation.md](docs/rules/subagent-delegation.md)
  - Delegate implementation, multi-file coding, migration, and test tasks to subagents via `invoke_subagent` using **Gemini Helium** (`Model: "Gemini Helium (High)"` by default, or `"Gemini Helium (Medium)"` for routine tasks) unless the user explicitly specifies another model or direct execution; the main agent plans, coordinates, verifies, and reports.
- **Development Journal:** [docs/journal/README.md](docs/journal/README.md)
  - After completing any feature, architectural/rule change, migration, or multi-step phase, record a concise entry in `docs/journal/YYYY-MM-DD.md` (using the current date) and keep the index table in `docs/journal/README.md` up to date.
  - Include a Mermaid `flowchart` for multi-step/phased work and split into a follow-up file (`YYYY-MM-DD-part2.md`) if a day's log would exceed 200 lines.
- **Markdown Documentation Rule:** Keep every `.md` file at or under **200 lines**. When a document grows beyond 200 lines, split it into focused files under `docs/` and link them from an index `.md` file.

## Development Commands

```bash
# Build solution
dotnet build AydoganERP.sln

# Run unit tests
dotnet test src/Tests/AydoganERP.Tests/AydoganERP.Tests.csproj --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Live"

# Run API
dotnet run --project src/WebAPI/AydoganERP.WebAPI/AydoganERP.WebAPI.csproj

# Code formatting (CSharpier: 130 char line width, 4-space indent)
dotnet csharpier .
```

## Code Style

- Follow `.editorconfig` and `.csharpierrc`: file-scoped namespaces, 4-space indentation, no `this.` qualification, expression-bodied members where concise, pattern matching preferred over `as` + null checks.
- FluentValidation validators are auto-registered per module via `Add<Module>Application()` and executed by `ValidationBehaviour`.
- Use Carter (`ICarterModule`) for endpoint definitions and `BuildingBlocks.Infrastructure.Security` permission/feature extensions for authorization.
