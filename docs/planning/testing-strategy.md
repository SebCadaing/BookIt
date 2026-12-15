# Testing Strategy

Status: **Proposed (2026-12-14).** The project follows **Test-Driven Development**: every task in an OpenSpec change starts with a failing test that expresses one spec scenario.

## 1. Principles
- **Scenarios are tests.** Each `#### Scenario:` in an OpenSpec spec maps to at least one automated test. Test names quote the scenario (e.g. `Booking_overlapping_slot_is_rejected_with_409`).
- **Red → green → refactor** per task. A task is done only when its tests pass in CI.
- **Real PostgreSQL** for anything that touches persistence (Testcontainers). The EF in-memory provider and SQLite are **not** used: they can't enforce exclusion constraints, `FOR UPDATE SKIP LOCKED`, `xmin` or composite FKs.
- **Deterministic time:** all code reads time through `TimeProvider`. Tests use `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`).
- **No external network** in automated tests: email goes to an in-memory fake transport (integration) or to Mailpit (E2E), and Turnstile is replaced by a fake verifier.
- Each change lands its own tests and docs. There is no "write tests later" phase.

## 2. Test pyramid and tooling
| Layer | Project / tool | Scope | Target speed |
|---|---|---|---|
| Unit | `tests/ClinicBooking.Core.Tests` (xUnit v3, Shouldly) | Pure logic: availability, slot grid, time zones, status transitions, retry backoff, slug rules | < 5 s total |
| Integration | `tests/ClinicBooking.Api.Tests` (xUnit v3, `WebApplicationFactory<Program>`, Testcontainers.PostgreSql, Respawn) | HTTP → handler → EF → real Postgres; auth; tenant isolation; concurrency; dispatcher | < 2–3 min |
| Frontend unit/component | Vitest + React Testing Library + MSW + `@testing-library/user-event` | Components, forms, hooks, booking wizard | < 30 s |
| End-to-end | Playwright (Chromium in CI; others locally) against the docker compose stack incl. Mailpit | Critical user journeys | < 5 min |
| Static | `dotnet format --verify-no-changes`, .NET analyzers (warnings as errors), ESLint, `tsc --noEmit` | – | – |

All tools are free and open source (xUnit Apache-2.0, Shouldly BSD, Testcontainers MIT, Respawn Apache-2.0, Vitest/RTL/MSW/Playwright MIT/Apache-2.0).

## 3. Unit tests (Core)
| Area | Example cases |
|---|---|
| `AvailabilityCalculator` | Slots on the grid inside working hours; lunch-break gaps; `unavailable` full day and partial window; `custom_hours` replacing the day; service longer than remaining interval excluded; existing appointment blocks overlapping slots; back-to-back allowed; min lead time and horizon; inactive practitioner yields none |
| Time zones | `Asia/Manila` conversion; a DST zone (`America/New_York`) spring-forward gap skipped and fall-back ambiguity resolved to the earlier offset; local date boundaries |
| Appointment lifecycle | Every allowed transition succeeds and every other pair fails (table-driven, 5×5 matrix); completed/no-show only after start |
| Notification rules | Reminder due time; no reminder if < 24 h ahead; dedupe key format; backoff sequence; transient vs permanent classification |
| Slugs | Derivation from clinic name (diacritics, spaces), reserved words, length |

Approach: table-driven `[Theory]` tests with readable inline data. Line coverage target **≥ 90 %** for `ClinicBooking.Core` (reported in CI, not a hard gate in the MVP).

## 4. Integration tests (API + PostgreSQL)

### 4.1 Fixture design
- **One PostgreSQL container per test run** (`postgres:17-alpine`), started from an xUnit v3 assembly fixture. Migrations are applied once.
- **Respawn** resets data between tests, excluding `__EFMigrationsHistory` and the `hangfire` schema. That is much faster than recreating the container.
- `ApiFactory : WebApplicationFactory<Program>` replaces:
  - `TimeProvider` → `FakeTimeProvider` (shared, controllable)
  - `IEmailTransport` → `CapturingEmailTransport`
  - `IHumanVerifier` (Turnstile) → `FakeHumanVerifier` (accepts `"pass"`)
  - Hangfire server **disabled**: tests call `NotificationDispatcher.RunOnceAsync()` directly
  - Rate limits raised, except in the dedicated rate-limit tests
- Helpers: `TestClient` wraps `HttpClient` with a cookie container and automatic antiforgery header; `Seed` builders (`ClinicBuilder`, `PractitionerBuilder`, …) write directly via `DbContext` with an explicit tenant context.
- Collections that share the database run sequentially (`[Collection("db")]`). Parallelism happens inside individual tests where a test needs it (the concurrency tests).
- Docker is required locally and is available on GitHub-hosted Ubuntu runners.

### 4.2 Per-feature integration coverage
Every endpoint in [api-design.md](api-design.md) gets: the happy path, validation failure, unauthenticated (401), wrong role (403), cross-tenant (404), and each business-error code it can return.

## 5. Tenant isolation suite (mandatory)
Fixture **`TwoTenantFixture`** seeds Clinic **A** and Clinic **B**, each with: owner, staff, practitioner user, 2 practitioners, 2 services, working hours, an exception, appointments in several statuses, an invitation, and notifications.

| Brief requirement | Test(s) |
|---|---|
| A cannot retrieve B's records | For every `GET /api/app/**/{id}` endpoint: A's session + B's ID → 404, and the body contains none of B's data. List endpoints for A never contain B's IDs. |
| A cannot modify B's records | Every `PUT/PATCH/POST …/{id}/…` with B's IDs → 404; **database snapshot of B unchanged** (row-hash comparison before/after). |
| A cannot delete/deactivate B's records | Every `DELETE` / deactivate with B's IDs → 404; B's rows unchanged. |
| ID guessing doesn't bypass authorization | Reference B's IDs **inside bodies**: assign B's service to A's practitioner, staff-book A's appointment with B's practitioner, invite as B's practitioner → 404, nothing written. |
| DB-level guard | Insert directly through a raw `DbContext` with tenant A context and B's `practitioner_id` → composite FK violation (proves the guard works without the app layer). |
| Public endpoints don't leak | `GET /api/public/clinics/a-slug/practitioners?serviceId={B service}` → 404; `availability` with B's practitioner under A's slug → 404; `POST appointments` under A's slug with B's IDs → 404; public payloads never include `email/phone/licenseNumber` of practitioners or any patient data (JSON schema assertion). |
| Tenant claim can't be spoofed | Requests with `tenantId` in query/body/header are ignored (the field isn't bound); a tampered cookie → 401. |
| Background jobs don't cross tenants | Notifications for A and B are due at the same time → dispatcher renders A's email with only A's clinic and appointment data and B's with only B's. A forged outbox row (tenant A, appointment of B) → row `failed`, no email sent. |
| Practitioner scope | Practitioner user of A can't read another A practitioner's appointment (404) or the B data above. |
| Deactivated member | After deactivation, the next request (after the 1-minute stamp validation, simulated with `FakeTimeProvider`) → 401. |

**Endpoint inventory meta-test:** enumerates `EndpointDataSource` and fails if any `/api/app/**` or `/api/public/**` route isn't listed in the isolation test matrix or an explicit, commented exemption list (e.g. `/api/auth/me`). New endpoints can't skip isolation coverage.

**Architecture tests:** fail if any `ITenantOwned` entity lacks a query filter, if `IgnoreQueryFilters` is used outside the allow-list, or if a request DTO has a property named `TenantId`.

## 6. Appointment concurrency tests
Run against real PostgreSQL with parallel HTTP clients (`Task.WhenAll`, barrier for a simultaneous start):
| Scenario | Expected |
|---|---|
| 20 concurrent bookings for the exact same slot/practitioner | exactly **1** × 201, 19 × 409 `slot-unavailable`; 1 active row in DB |
| Partially overlapping requests (09:00–09:30 and 09:15–09:45) | one succeeds, one 409 |
| Back-to-back (09:00–09:30, 09:30–10:00) | both succeed |
| Same time, different practitioners | both succeed |
| Cancelled appointment frees the slot | rebooking succeeds |
| Reschedule into an occupied slot | 409; original unchanged |
| Two staff change the same appointment's status with the same `version` | one 200, one 409 `concurrency-conflict` |
| Same `Idempotency-Key` sent twice concurrently | exactly one appointment; both responses 201 with the same `appointmentId` (the loser of the unique-index race reloads and returns the original) |

Repeat the 20-way test 10 times in CI (`[Theory]` with a repeat count) to catch flakiness.

## 7. Background job and notification tests
- Dispatcher tests call `RunOnceAsync` with `FakeTimeProvider` and `CapturingEmailTransport`:
  - due rows are sent once; not-yet-due rows aren't
  - transient failure → `attempts` incremented, `next_attempt_at` follows the backoff; permanent failure → `failed`
  - lease expiry: a row stuck in `processing` past `locked_until` is reclaimed
  - **two dispatchers in parallel** (two scopes) never send the same row twice (`SKIP LOCKED`)
  - reschedule → old reminder `cancelled`, new reminder created; cancel → reminder `cancelled`; stale guard prevents sending for changed appointments
  - duplicate enqueue (same dedupe key) → one row
- Restart persistence: rows survive a new `ApiFactory` instance (simulated restart) and are sent afterwards.
- One smoke test runs the real Hangfire server against the container, checks that the recurring job is registered, and checks that a due notification is sent within the polling window.

## 8. Authentication and authorization tests
- Register → session cookie set → `GET /me` returns owner + clinic.
- Login failure, lockout after 5 attempts, logout invalidates the session.
- Antiforgery: unsafe `/api/app` call without `X-XSRF-TOKEN` → 400/403.
- Role matrix: a table-driven test over (endpoint × role) per [architecture-design.md](architecture-design.md) §6.1.
- Invitation accept flow; expired, revoked and reused tokens rejected.
- Password reset tokens single-use; forgot-password doesn't reveal existence.

## 9. Migration tests
- `dotnet ef migrations has-pending-model-changes` in CI.
- Fresh DB: all migrations apply. Latest migration Up → Down → Up succeeds.
- The schema contains `ex_appointments_no_overlap` and the composite FKs (queried from `pg_constraint`).

## 10. Frontend tests
- **Component/integration (Vitest + RTL + MSW):** booking wizard (service → practitioner → slot → details → confirmation), slot list rendering in the clinic zone regardless of browser zone (tests run with `TZ=UTC` and `TZ=America/New_York`), form validation messages, 409 handling ("slot just taken, pick another"), auth guard redirects, calendar day view placement, status-change actions disabled for invalid transitions, practitioner role hides management actions.
- MSW handlers are typed against the generated OpenAPI types, so contract drift fails type checking.
- Accessibility: `@testing-library/jest-dom` role queries by default; an axe check (`vitest-axe`) on key pages.

## 11. End-to-end tests (Playwright)
Run against `docker compose --profile e2e up` (app image + Postgres + Mailpit). Mailpit's REST API is used to read emails.
1. **Owner onboarding:** register clinic → add service → add practitioner → set working hours → open public page.
2. **Patient booking (auto-confirm):** book a slot → confirmation page → confirmation email in Mailpit with correct local time → slot no longer offered.
3. **Pending flow:** clinic with auto-confirm off → booking pending → staff confirms in calendar → confirmation email.
4. **Patient cancellation:** open cancel link from email → cancel → slot available again → staff sees cancelled.
5. **Staff invitation:** owner invites staff → accept via email link → staff logs in and sees the calendar but not settings.
6. **Two-tenant smoke:** a user of clinic A navigating to a B appointment URL sees "not found".
Turnstile in E2E uses Cloudflare's documented always-pass test keys.

## 12. CI pipeline (GitHub Actions)
`build-test` job on every PR: restore → format check → build (warnings as errors) → Core tests → API tests (Testcontainers) → web lint/typecheck/test → coverage report artifact. The `e2e` job runs on main and on PRs labelled `e2e`. Required checks: `build-test`. GitHub Actions is free for public repositories; private repos get 2,000 minutes/month on the Free plan.

## 13. Optional: API smoke collection
The Postman CLI is available on the developer machine. An optional Postman collection can be generated from the OpenAPI document for manual or post-deploy smoke tests. It is **not** a substitute for the xUnit integration suite and isn't required for the MVP.
