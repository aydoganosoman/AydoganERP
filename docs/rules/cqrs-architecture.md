# CQRS & Application Layer Architecture Rules

All business modules under `src/Modules/<Module>/` MUST follow strict **Feature-Based Vertical Slice + CQRS** organization:

- **Explicit Command vs. Query separation:** Use `ICommand<TResponse>` / `ICommandHandler<TCommand, TResponse>` for state-changing operations and `IQuery<TResponse>` / `IQueryHandler<TQuery, TResponse>` for read-only operations (from `BuildingBlocks.Application.Messaging`). Do NOT use raw `IRequest<TResponse>` directly for application use cases.
- **Read-only Queries:** Queries MUST use `.AsNoTracking()`, MUST NOT mutate state or call `SaveChangesAsync`, and MUST NOT depend on write-only side effects.
- **Standard `<Module>.Application` folder hierarchy:**
  ```text
  <Module>.Application/
  ├── DependencyInjection.cs
  ├── Abstractions/
  │   └── I<Module>DbContext.cs (+ module request marker interfaces)
  ├── Behaviours/
  │   └── <Module>TransactionBehaviour.cs
  ├── Common/
  │   ├── Dtos/
  │   └── Helpers/
  └── Features/
      └── <Aggregate>/
          ├── Dtos/
          ├── Commands/
          │   └── <UseCase>/
          │       ├── <UseCase>Command.cs
          │       ├── <UseCase>CommandValidator.cs
          │       └── <UseCase>CommandHandler.cs
          └── Queries/
              └── <UseCase>/
                  ├── <UseCase>Query.cs
                  └── <UseCase>QueryHandler.cs
  ```
- **One file, one responsibility (No mega-files):** Never bundle multiple commands, queries, handlers, validators, enums, helpers, or unrelated DTOs into a single `.cs` file. Every use case gets its own folder under `Features/<Aggregate>/Commands/<UseCase>/` or `Features/<Aggregate>/Queries/<UseCase>/`, with separate files for the request, validator (when applicable), and handler. See [enum-organization.md](enum-organization.md) for enum placement rules.
- **No `DbContext` or business logic in Endpoints:** Carter modules under `<Module>.Endpoints` MUST be thin HTTP adapters only (route mapping, parameter binding, auth attributes, and `ISender.Send(...)`). Never inject a `DbContext` into an endpoint or implement validation/domain logic in endpoints. Split endpoints per aggregate (`<Aggregate>Endpoints.cs`) rather than putting an entire module into one giant endpoint file.
- **Modular DI registration:** Every module MUST expose `DependencyInjection.cs` in both its Application layer (`Add<Module>Application()`) and its Infrastructure layer (`Add<Module>Infrastructure(IConfiguration)`), keeping `Program.cs` clean and declarative. Never register module DbContexts, services, handlers, or validators directly in `Program.cs`.
