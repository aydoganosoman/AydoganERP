# Cross-Module Queries & Read Models

Every module owns its data exclusively on the write side. When a UI screen or API response needs data owned by another module (for example, showing a `Finance` balance inside a `Customers` list), follow the rules below instead of reaching into another module's database.

## Data Ownership Map

| Module | Owned Write Data |
| --- | --- |
| `Customers` | Customer/supplier cards, branches, contacts, bank accounts, e-document aliases, notes |
| `Finance` | Invoices, despatches, collections/payments, ledger movements, customer balances |
| `Inventory` | Products, categories, warehouses, stock balances, lots/serials, stock movements |
| `EInvoice` | GİB / integrator envelopes, transmission logs, e-document statuses |
| `CompanySettings` | Company profile, branches, document series/numberings, defaults |
| `Identity` | Users, roles, permissions, authentication/refresh tokens |
| `TenantManagement` | Tenants, companies, branches (`master.branches`), subscriptions, licenses, enabled features, quotas |
| `SystemReference` | Cities, districts, tax offices, currencies, unit codes, tax codes |
| `Shared` | Shared cross-cutting classifications, tags, or reference attachments owned by `Shared` |

## Decision Matrix

When evaluating a cross-module UI/API request (including incoming items from the designer's `backend-gereksinimleri.txt`), classify it using **Sorting**, **Filtering**, and **Freshness**:

| Requirement | Chosen Pattern |
| --- | --- |
| List screen requiring **sorting or filtering** on another module's field (a few seconds of eventual consistency is acceptable) | **CQRS Read Model / Projection:** Source module publishes an integration event via Outbox; consumer handles it via Inbox and writes to its own RLS-protected snapshot table; the list query joins locally. |
| **Single-record detail** or **strict real-time value** with no cross-module sort/filter | **Batch Contracts Query Interface:** Source module exposes a read interface in `<SourceModule>.Contracts` accepting `IReadOnlyCollection<Guid>` (e.g., `GetBalancesAsync(ids, ct)`) and returning a dictionary/lookup. |
| **Multi-module dashboards / analytical reports** | **Dedicated Reporting Read Model / Query:** Purpose-built aggregation view or projection fed by integration events. |

If a client only needs read-only display without server-side sorting or filtering, client-side composition may be acceptable only as a batch request—never per row. Prefer keeping the UI screen's query contract complete on the backend so UI code and AI agents consume a single typed endpoint.

## Hard Prohibitions

- **No internal module coupling:** Never reference another module's `DbContext`, tables, `Domain`, or `Infrastructure` project. Only `<Module>.Contracts` may be referenced across modules.
- **No cross-schema SQL joins:** Never join tables across PostgreSQL schemas (e.g., `customers.*` with `finance.*`).
- **No N+1 cross-module calls:** Never invoke a `<Module>.Contracts` reader inside a loop. All cross-module reads MUST accept and return batched collections.
- **Read-only projections:** Never mutate or enforce business invariants against a replicated snapshot table. Only the owning module computes and updates the authoritative value.

## Read Model / Projection Requirements

- **Transactional Outbox & Inbox:** Follow [messaging-outbox-inbox.md](messaging-outbox-inbox.md) strictly—publish via `OutboxMessages` and consume inside `db.TryExecuteInboxAsync(...)`.
- **Row-Level Security (RLS):** Snapshot tables inside tenant-scoped modules MUST include tenant/company scoping and PostgreSQL RLS policies matching the module's `DbContext`.
- **Out-of-order & duplicate safety:** Guard snapshot upserts with a monotonic `Version` or `OccurredAtUtc` check so stale or replayed events never overwrite newer state.
- **Rebuild / backfill path:** Provide a deterministic mechanism (migration backfill, admin command, or replay) to recreate the snapshot table from the owning module if drift occurs.

## OpenAPI Annotation & Designer Handoff

Annotate cross-module, sortable, or filterable DTO properties with `[ApiField(...)]` from `BuildingBlocks.Application.OpenApi` so `/openapi/v1.json` emits explicit metadata (`x-source-module`, `x-freshness`, `x-sortable`, `x-sort-key`, `x-filterable`):

```csharp
public sealed record CustomerSummaryDto(
    Guid Id,
    [property: ApiField(Sortable = true, Filterable = true)] string Code,
    [property: ApiField(SourceModule = "Finance", Freshness = DataFreshness.Eventual, Sortable = true)] decimal Balance);
```

### Closing a `backend-gereksinimleri.txt` Request

1. Read the request's **Sorting**, **Filtering**, and **Freshness** fields.
2. Select the single matching pattern from the **Decision Matrix** above.
3. Implement the query / projection / Contracts reader following module boundaries and RLS rules.
4. Expose the field on the endpoint DTO and annotate it with `[ApiField(...)]`.
5. Verify `/openapi/v1.json` output and run unit tests (including `OpenApiGuideTests`).
6. Share the updated OpenAPI spec with the UI designer so their agent uses the new contract without guessing.
