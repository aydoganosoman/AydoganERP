# Backend-Driven Architecture & Thin Frontend Rule

In **AydoganERP**, the backend is the **single source of truth** for all business logic, calculations, state transitions, authorization decisions, and data composition. The frontend (`src/WebUI` or any future client) must remain a **thin presentation layer** that collects user input, calls typed backend endpoints, and renders server-returned state.

## Core Principles

1. **Backend Owns All Business Logic & Calculations**
   - Monetary calculations (line totals, VAT, withholding/tevkifat, discounts, rounding, currency conversions, balances), stock availability/reservations, document numbering, and accounting postings **must** be computed and persisted authoritatively on the backend.
   - Never trust client-submitted totals, derived amounts, or pre-computed flags when persisting or issuing documents — always recompute from authoritative inputs on the backend.
   - Lightweight UI previews (e.g., showing an estimated subtotal while typing) are acceptable only for simple arithmetic; when rules become non-trivial (tax exemptions, withholding, multi-tier pricing, special tax bases), expose a stateless backend `POST .../calculate` or `preview` endpoint (opted out of idempotency via `.DisableIdempotency()`).

2. **Backend Drives State Transitions & Action Availability**
   - Do **not** duplicate domain state machines or permission/status checks in UI components (e.g., `if (status === 1 && !isLocked && hasPermission && ...)`).
   - Expose explicit action flags or allowed transitions on response DTOs (e.g., `canEdit`, `canIssue`, `canCancel`, `allowedActions`) so the UI enables/disables controls purely from backend state.

3. **Backend Owns Filtering, Sorting, Paging & Cross-Module Composition**
   - List screens **must** use server-side pagination, filtering, and sorting (never fetch unbounded datasets to filter/sort in browser memory).
   - Never perform client-side joins across multiple endpoints or N+1 per-row fetches; return a single complete, typed DTO per screen following [cross-module-queries.md](cross-module-queries.md).

4. **Backend Owns Reference Data, Defaults & Metadata**
   - Avoid hardcoding business lookup tables, tax/exemption codes, document options, or company defaults in frontend files.
   - Serve reference catalogs, defaults, and feature/menu availability from backend endpoints (`SystemReference`, `CompanySettings`, `/api/navigation/menu`) and document enum/field contracts in OpenAPI (`/openapi/v1.json`).

5. **Backend Owns Validation & Error Messaging**
   - Enforce all domain invariants and input rules via `FluentValidation` and domain methods on the backend, returning structured `ProblemDetails` with clear, user-displayable messages/error codes.
   - Frontend validation is strictly for immediate UX hints (required fields, basic format) and never replaces backend validation.

## Quick Review Checklist

Before merging a feature or UI screen, verify:

- Does the backend recompute all financial/stock/derived values regardless of what the client sends?
- Can a brand-new client (mobile app, third-party integration, or redesigned WebUI) execute the exact same workflow using only the HTTP API without duplicating business rules?
- Are cross-module fields, totals, and action permissions returned directly by the backend endpoint?
