# HTTP Idempotency-Key Rule

All future write endpoints in **AydoganERP** must follow the project-wide HTTP `Idempotency-Key` infrastructure implemented in `BuildingBlocks.Infrastructure.Idempotency` and `AydoganERP.WebAPI.Middleware.IdempotencyMiddleware`.

## Mandatory Rules

1. **Global Middleware Coverage (`POST` & `PATCH`)**
   - Every new side-effecting `POST` or state-changing/incremental `PATCH` endpoint (invoices, despatches, stock movements, payments, collections, transfers, billing records, opening balances, allocations) **must** support `Idempotency-Key`.
   - Do **not** build ad-hoc per-endpoint idempotency tables or manual duplicate-request caches; rely on `IdempotencyMiddleware` and `IIdempotencyStore`.

2. **Mandatory `.RequireIdempotencyKey()` on Critical Mutations**
   - All newly added financial, monetary, or stock-mutating `POST` endpoints (e.g., collections, payments, transfers, income/expense postings, opening balances, payment allocations, billing postings) **must** explicitly chain `.RequireIdempotencyKey()` in their Carter endpoint definition.
   - Missing or malformed `Idempotency-Key` headers on required endpoints return `400 Bad Request` (`ProblemDetails`).

3. **Explicit Opt-Out Only for Stateless / Read-Like Endpoints**
   - Never disable idempotency on write endpoints.
   - Only stateless or read-like `POST` endpoints (e.g., login, token refresh, pure search/filter queries) may use `.DisableIdempotency()`, and must include a brief comment explaining why.

4. **Retry & Transaction Safety**
   - Handlers must remain safe under `5xx` retries: keep writes inside a single DB transaction so failures roll back cleanly before the idempotency lock is released.
   - Never perform irreversible side effects (HTTP calls, direct broker publish) before the transaction commits; publish cross-module events exclusively through `OutboxMessages`.

5. **Client / Frontend Contract**
   - Frontend and API clients **must** generate a unique key per user action (recommended: `crypto.randomUUID()`) and send it in the `Idempotency-Key` header (`^[A-Za-z0-9\-_.:]{1,128}$`).
   - Keep the **same** `Idempotency-Key` when retrying the same action after a timeout or `5xx` error; generate a **new** key for a new user action or modified payload.
   - Expected server responses:
     - Same key + same payload (completed) → stored response with `Idempotency-Replayed: true`
     - Same key + different payload → `422 Unprocessable Entity`
     - Same key while still executing → `409 Conflict` with `Retry-After: 1`
     - `5xx` or unhandled exception → lock released for safe retry

6. **Database & Scope Isolation**
   - Idempotency uniqueness is scoped by `(ScopeKey, Method, Path, IdempotencyKey)` where `ScopeKey = {tenantId}:{companyId}:{userId}`.
   - Expired records are purged automatically by `IdempotencyCleanupService` according to `Idempotency:RetentionHours` (default: 24 hours).
