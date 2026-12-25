# Enum Organization Rules

All projects under `src/` MUST follow consistent, type-safe C# `enum` organization:

- **Standard C# `enum` types only:** Do NOT replace enums with `public const int` static classes and manual `GetName(int)` switches. Standard C# enums preserve compile-time type safety, FluentValidation `.IsInEnum()`, EF Core `int`/`short` mappings, OpenAPI schemas, and exhaustive `switch` checks. Use static catalog classes only when entries carry rich metadata or behavior (e.g., `TenantPlans`).
- **One enum per file — zero exceptions:** "One file per responsibility" applies to every layer (`Domain`, `Contracts`, `Application`, `Infrastructure`, `Endpoints`, `BuildingBlocks`). Never declare an enum inside an Entity, Service, Helper (e.g., `LotAllocationService`), Interface, Command, Query, or bundled `*Enums.cs` file.
- **Standard folder & namespace conventions** (matching `.editorconfig` `dotnet_style_namespace_match_folder = true`):
  - **Domain enums:** `<Module>.Domain/Enums/<EnumName>.cs` with `namespace <Module>.Domain.Enums;`
  - **Cross-module contract enums:** `<Module>.Contracts/Enums/<EnumName>.cs` with `namespace <Module>.Contracts.Enums;`
  - **Library / integrator abstraction enums:** `<Project>/Enums/<EnumName>.cs` with `namespace <Project>.Enums;` (e.g., `EInvoice.Abstractions/Enums/`, `Inventory.Barcodes/Enums/`)
  - **Feature-private outcome / filter enums** (used solely within one feature or use case): own file `<EnumName>.cs` in that feature folder (e.g., `Features/<Aggregate>/Commands/<UseCase>/<EnumName>.cs`, `Features/<Aggregate>/Common/<EnumName>.cs`, or `Features/<Aggregate>/Dtos/<EnumName>.cs`), never inside the Command/Query/Service file.
  - **Shared BuildingBlocks enums:** own file `<EnumName>.cs` in its cohesive primitive folder (e.g., `Common/Storage/`, `Idempotency/`).
- **Explicit numeric values & underlying types:** Always assign explicit numeric values on persisted and contract enums (and preserve `: short` for `smallint` columns and `[Flags]` where applicable) so reordering members never corrupts stored data or cross-module contracts.
- **Display names (when needed):** Keep English enum member names and add an extension method (e.g., `ToDisplayName(this <EnumName> value)`) rather than replacing the enum with `const int` constants.
