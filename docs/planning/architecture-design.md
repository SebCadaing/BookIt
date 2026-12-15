# Architecture Design: Multi-Tenant Clinic Appointment SaaS

Status: **Proposed, approved direction (2026-12-14).** Companion documents: [database-design.md](database-design.md), [api-design.md](api-design.md), [testing-strategy.md](testing-strategy.md), [deployment-design.md](deployment-design.md), [implementation-roadmap.md](implementation-roadmap.md).

---

## 1. Summary

A single deployable **modular monolith**: an ASP.NET Core (.NET 10 LTS) API that also serves the built React SPA, backed by one shared PostgreSQL database. Every clinic is a **tenant**. Tenant-owned rows carry `tenant_id`, and isolation is enforced in layers: tenant context from trusted sources only, EF Core global query filters, a write-side interceptor, composite foreign keys, and tenant-scoped authorization. Double booking is prevented by a **PostgreSQL exclusion constraint**. Notifications go through a **transactional outbox table**, which a **Hangfire recurring job** dispatches by email. SMS is deferred.

```mermaid
flowchart LR
  Patient((Patient)) -->|/book/{slug}| SPA
  Staff((Owner / Staff / Practitioner)) -->|/app| SPA
  subgraph Container["Single container (ASP.NET Core)"]
    SPA[React SPA static files]
    API[REST API /api]
    HF[Hangfire server: notification dispatcher]
  end
  SPA -->|same-origin fetch, cookie auth| API
  API --> PG[(PostgreSQL)]
  HF --> PG
  HF -->|SMTP| Mail[Email provider: Mailpit in dev, Resend in prod]
  API -->|verify token| Turnstile[Cloudflare Turnstile]
```

## 2. Requirements review

### 2.1 Corrections to the brief
| Brief item | Finding | Decision |
|---|---|---|
| Email via Resend **or SendGrid** | SendGrid retired its permanent free plan in May 2025; new accounts get a one-time 60-day trial ([Twilio changelog](https://www.twilio.com/en-us/changelog/changes-coming-to-sendgrid-s-free-plans)). | **Resend** free tier (3,000/month, 100/day, needs a verified domain). Brevo is the free fallback. **Mailpit** in local dev. |
| SMS via Semaphore | Semaphore charges about ₱0.56/SMS (ex. VAT); no free tier or test mode found ([semaphore.co](https://www.semaphore.co)). | **SMS deferred out of the MVP.** The schema and sender abstraction leave room for it (`channel` column). Adding it needs approval for paid credits. |
| Subdomain tenant resolution | Needs a purchased domain, wildcard DNS and a wildcard TLS cert. Azure App Service managed certs do not issue wildcards. Awkward on `localhost`. | **Path slug** (`/book/{slug}`) for public pages; **auth claim** for the dashboard. Subdomains can be added later as an alias that resolves to the slug. |
| Hangfire for reminders | Per-appointment delayed jobs are hard to dedupe, cancel or reschedule, and the job store becomes a second source of truth. | **Outbox table** is the source of truth; Hangfire only runs the recurring dispatcher. |
| Azure free tiers | No permanently free always-on compute suits an in-process background worker. App Service F1 has no Always On and a daily CPU quota. Azure PostgreSQL Flexible B1ms is free for **12 months only**. | Hosting decided in Phase 7. The app stays a portable container. See [deployment-design.md](deployment-design.md). |
| Libraries commonly paired with this stack | MediatR, AutoMapper and FluentAssertions (v8+) moved to commercial licences in 2025. FullCalendar's premium resource views are paid. | Not used. Plain handler classes, manual mapping, xUnit assertions + Shouldly, and a custom day-view calendar. |

### 2.2 Ambiguities resolved with defaults (open for sign-off)
| # | Topic | Default |
|---|---|---|
| A1 | Patient identity | No patient accounts. Contact details (name, email, phone, optional note) are stored as a **snapshot on the appointment**. A per-clinic Patient entity is part of the stretch goal "Patient records". |
| A2 | Privacy (RA 10173) | Collect the minimum fields. Explicit consent checkbox; the consent timestamp is stored. Retention: purging patient fields of appointments older than N months is a documented post-MVP task. No patient data in logs. |
| A3 | Slot rules | Clinic settings: slot interval 15 min, minimum lead time 120 min, booking horizon 60 days. No buffers between appointments in the MVP. |
| A4 | Practitioner choice | The patient picks a practitioner. "Any available" is deferred. |
| A5 | Initial status | Clinic setting `auto_confirm_bookings` (default **true**). Pending and Confirmed both hold the slot. |
| A6 | Lifecycle | Pending → Confirmed / Cancelled. Confirmed → Completed / Cancelled / NoShow. Completed, Cancelled and NoShow are terminal. Completed and NoShow are allowed only once the start time has passed. Staff may reschedule Pending or Confirmed appointments. |
| A7 | Patient self-service | The patient can **cancel** through a single-use link up to `patient_cancel_cutoff_minutes` (default 120) before the start. Patient rescheduling = cancel and rebook. |
| A8 | Users and clinics | A user belongs to **one** clinic in the MVP. The schema uses `memberships` so multi-clinic users stay possible later. |
| A9 | Deletion | Practitioners and services are **deactivated**, never hard-deleted once referenced. |
| A10 | Schedule edits | Changing working hours never cancels existing appointments. The API reports conflicting future appointments so staff can act. |
| A11 | Reminders | One email reminder at start − 24 h, for **Confirmed** appointments only. If an appointment is booked less than 24 h ahead, it gets no reminder (the confirmation is enough). |
| A12 | Owner analytics (MVP) | Daily status counts on the dashboard. No-show analytics is a stretch goal. |
| A13 | Owner email verification | Deferred. The risk (fake sign-ups) is accepted for the MVP and mitigated by rate limits and Turnstile on registration. |
| A14 | Staff-created bookings | Staff can create appointments for phone or walk-in patients (`source = staff`). These skip Turnstile and lead-time rules but still go through the overlap constraint. |

## 3. Architectural style

**Modular monolith, one deployable, feature-folder organization.**

Why not microservices: one team, one database, an MVP scope, and a hard rule against unnecessary infrastructure cost. Service boundaries would add network failure modes without benefit.

Why not full Clean Architecture (4+ projects, repositories over EF, CQRS mediator): EF Core's `DbContext` already provides unit of work and repository behaviour. Extra layers here mostly add mapping code. The only valuable seam is **pure domain logic**, which has to stay unit-testable without a database.

### 3.1 Backend solution layout
```
ClinicBooking.sln
src/
  ClinicBooking.Core/            # no ASP.NET/EF dependencies
    Scheduling/                  # AvailabilityCalculator, time-zone helpers, slot grid
    Appointments/                # AppointmentStatus, transition rules
    Notifications/               # reminder due-time rules, retry backoff policy
    Common/                      # Result types, slug rules
  ClinicBooking.Api/
    Program.cs
    Infrastructure/              # DbContext, tenant context, interceptors, Hangfire, email transport
    Features/
      Identity/  Clinics/  Members/  Practitioners/  Services/
      Schedules/ Availability/ Booking/ Appointments/ Notifications/ Dashboard/
        <Feature>Endpoints.cs    # Minimal API route group
        <UseCase>Handler.cs      # plain class, injected, one per use case
        Contracts.cs             # request/response records
    ClientApp/ -> built output copied to wwwroot at publish
tests/
  ClinicBooking.Core.Tests/      # xUnit unit tests
  ClinicBooking.Api.Tests/       # WebApplicationFactory + Testcontainers PostgreSQL
web/                             # React + TS + Vite SPA (separate npm project)
```
Rules: features don't reach into another feature's handlers. Shared needs go through `Infrastructure` or small interfaces (for example, `Booking` uses `Core.Scheduling` and `INotificationScheduler`). Endpoints stay thin: bind → authorize → call handler → map result.

### 3.2 Key backend building blocks
| Concern | Choice | Notes |
|---|---|---|
| Web API | ASP.NET Core Minimal APIs, route groups | OpenAPI document from the built-in `Microsoft.AspNetCore.OpenApi`. |
| Validation | .NET 10 built-in Minimal API validation (DataAnnotations) + handler-level business rules | No FluentValidation needed. |
| Errors | RFC 9457 ProblemDetails with stable `type` codes | See api-design §6. |
| ORM | EF Core 10 + Npgsql | Snake_case naming convention (`EFCore.NamingConventions`, Apache-2.0). |
| Time | `TimeProvider` (built in) for testable "now"; BCL `TimeZoneInfo` with IANA IDs | NodaTime isn't needed for one fixed-offset default zone. The rules are still DST-safe (§8). |
| Auth | ASP.NET Core Identity, cookie scheme | §6. |
| Jobs | Hangfire + Hangfire.PostgreSql (LGPL / MIT) | §9. |
| Email | MailKit SMTP transport (MIT) | The same transport talks to Mailpit (dev) and Resend/Brevo SMTP (prod). |
| Rate limiting | Built-in `Microsoft.AspNetCore.RateLimiting` | Per-IP partitioned policies. |
| IDs | UUID v7 (`Guid.CreateVersion7()`) | Time-ordered, good index locality, not guessable as sequential integers. |

### 3.3 Frontend organization
One Vite + React + TypeScript app with two lazily loaded areas:

| Area | Route | Auth | Purpose |
|---|---|---|---|
| Public booking | `/book/:slug`, `/book/cancel` | none | Service → practitioner → slot → details → confirmation; patient cancellation |
| Clinic app | `/app/*` | cookie session | Dashboard, calendar, appointments, practitioners, services, schedules, members, settings |
| Auth | `/register`, `/login`, `/invite/accept`, `/reset-password` | none | Account flows |

```
web/src/
  app/            # router, providers, layout shells, auth guard
  features/       # booking/, appointments/, practitioners/, services/, schedules/, members/, dashboard/, auth/
     <feature>/api.ts  components/  pages/  *.test.tsx
  shared/         # ui primitives, form helpers, date/time-zone formatting, api client
  api/            # generated OpenAPI types (openapi-typescript) + typed fetch wrapper
```
Libraries (all MIT): React Router, TanStack Query, React Hook Form + Zod, Mantine (UI + date inputs), `openapi-typescript`. The calendar is a custom day view (practitioner columns × time grid). This avoids paid calendar licences and keeps the bundle small. The public booking chunk doesn't load the dashboard code.

Why one app instead of two: shared design system, API client and types; one build; route-based code splitting already separates the bundles. If the public page later needs SEO or SSR, it can be split out on its own.

## 4. Multi-tenancy

### 4.1 Model: shared database, shared schema, `tenant_id` column
| Model | Isolation | Cost / ops | Fit |
|---|---|---|---|
| **Shared schema + tenant_id** (chosen) | Logical; needs discipline | One DB, one migration path, cheapest | Many small clinics, MVP |
| Schema per tenant | Stronger | Migrations × N, connection/search_path handling | Mid-size tenants |
| Database per tenant | Strongest | Highest cost, per-tenant provisioning | Regulated or enterprise tenants |

The chosen model fits small clinics and a free-tier budget. Its weak point, accidental cross-tenant access, gets the layered defences below.

### 4.2 Tenant resolution
| Request type | Source of tenant | Trust |
|---|---|---|
| Clinic app (`/api/app/**`) | `tenant_id` claim in the authenticated cookie principal, issued at sign-in from the user's active membership | Server-issued, signed by Data Protection |
| Public (`/api/public/clinics/{slug}/**`) | Slug → active clinic lookup | Public identifier, read-only scope |
| Patient cancellation (`/api/public/cancellations`) | Derived from the token's appointment | Token hash lookup |
| Background jobs | `tenant_id` stored on the outbox row | Server-written |

A `tenant_id` in a request body, query string or header is **never** accepted. Request DTOs do not have the field.

Stale-claim handling: deactivating a membership or changing a role updates the user's **security stamp**. The cookie validation interval is set to 1 minute, so a revoked user loses access within a minute. Authorization handlers also check that the membership is active against a per-request cached lookup.

### 4.3 Isolation layers (defence in depth)
1. **`ITenantContext` (scoped):** resolved once per request by middleware or endpoint filter. It is fail-closed: with no tenant resolved, tenant-scoped queries match nothing and tenant-scoped writes throw.
2. **EF Core global query filters** on every `ITenantOwned` entity (`e.TenantId == tenantContext.TenantId`).
3. **Write interceptor** (`SaveChangesInterceptor`): stamps `TenantId` on added entities and rejects any added or modified entity whose `TenantId` differs from the context's. `TenantId` cannot be modified.
4. **Composite foreign keys** `(tenant_id, x_id) → parent(tenant_id, id)`. The **database** refuses an appointment for clinic A that references clinic B's practitioner, even if application code has a bug.
5. **Load-then-authorize by (tenant, id)**: handlers fetch resources through the filtered context. A foreign ID yields **404** (not 403), so no existence information leaks.
6. **Role policies** (`Owner`, `Staff`, `Practitioner` + resource rules such as "practitioner sees only own appointments").
7. **Single audited filter bypass:** `IgnoreQueryFilters()` is allowed only in the notification dispatcher's claim query and the slug/token lookups, each covered by tests. An architecture test fails the build if `IgnoreQueryFilters` appears elsewhere.
8. **Tests:** a two-tenant isolation suite plus an endpoint-inventory meta-test (testing-strategy §5).

**PostgreSQL Row-Level Security (RLS)** is deliberately **deferred** (ADR-004). It would be a strong database-level guard. With connection pooling, though, it needs per-transaction `set_config('app.tenant_id', …, true)`, careful handling for migrations and the dispatcher, and adds debugging complexity. Layers 3–4 already give database-level protection against the most damaging bug class: cross-tenant references and writes.

## 5. Data and scheduling model (summary)
Full detail in [database-design.md](database-design.md).
- Every instant is `timestamptz`, stored in UTC (`appointments.starts_at/ends_at`, `notifications.due_at`).
- Recurring working hours are **local wall-clock** values (`day_of_week`, `time`), interpreted in the clinic's IANA `time_zone` (default `Asia/Manila`).
- Schedule exceptions use local `date` (+ optional local `time` window).
- `ends_at = starts_at + service.duration` is computed server-side at booking and stored. The duration is snapshotted, so later edits to a service don't move existing appointments.

## 6. Authentication and authorization

**Decision: ASP.NET Core Identity with an HttpOnly cookie, SPA served from the same origin (ADR-006).**

- Cookie: `__Host-cb.auth`, `HttpOnly`, `Secure`, `SameSite=Lax`, sliding 8 h expiry (14 days with "remember me"). API endpoints return 401/403 instead of redirecting.
- CSRF: `SameSite=Lax` plus ASP.NET Core antiforgery. The SPA reads an `XSRF-TOKEN` cookie and sends `X-XSRF-TOKEN` on unsafe methods; an endpoint filter validates it for `/api/app/**` and authenticated `/api/auth/**` calls.
- Identity options: password min length 10, lockout after 5 failed attempts for 15 minutes, unique email.
- Data Protection keys are persisted to PostgreSQL, so cookies survive restarts and multiple replicas.
- Sign-in adds claims: `sub`, `tenant_id`, `role`, `practitioner_id` (if any), `membership_id`.
- Local development: the Vite dev server proxies `/api` to Kestrel, which keeps it same-origin and avoids CORS.

Alternatives considered: JWT bearer (needs token storage in JS, refresh rotation and revocation lists; more code for a browser-only client) and an external IdP (Keycloak means more infrastructure; Entra External ID adds cloud coupling and setup). JWT can be added later for a mobile client without changing the user model.

### 6.1 Role matrix (MVP)
| Capability | Owner | Staff | Practitioner |
|---|---|---|---|
| Clinic profile and settings | ✔ | read | read |
| Invite / deactivate members | ✔ | – | – |
| Manage practitioners, services, schedules | ✔ | ✔ | own schedule: read |
| View calendar / appointments | all | all | **own only** |
| Create / reschedule / change status | ✔ | ✔ | – |
| Dashboard | ✔ | ✔ | own-day view |

## 7. Appointment booking and concurrency

**Database enforcement (ADR-005):**
```sql
CREATE EXTENSION IF NOT EXISTS btree_gist;
ALTER TABLE appointments ADD CONSTRAINT ex_appointments_no_overlap
  EXCLUDE USING gist (
    practitioner_id WITH =,
    tstzrange(starts_at, ends_at, '[)') WITH &&
  ) WHERE (status IN ('pending', 'confirmed'));
```
- Handles **durations and partial overlaps**, not just equal start times. The half-open range `[)` lets back-to-back appointments touch.
- Cancelled, completed and no-show rows drop out of the constraint, which frees the slot.
- Works under the default **Read Committed** isolation. No serializable retries or advisory locks needed. A violation raises SQLSTATE `23P01`, which maps to **409 `slot-unavailable`**.
- `btree_gist` is supported on Azure Database for PostgreSQL Flexible Server (it has to be allow-listed via the `azure.extensions` server parameter).

**Application flow for `POST /api/public/clinics/{slug}/appointments`:**
1. Rate-limit and verify the Turnstile token.
2. Idempotency: if `(tenant_id, idempotency_key)` exists with the same payload hash, return the original 201. A different payload returns 422.
3. Load service and practitioner (active, linked, same tenant).
4. Check business rules through `AvailabilityCalculator.IsSlotBookable(...)`: within working hours, not in an exception, on the slot grid, within lead time and horizon.
5. Insert the appointment with status by clinic setting, a hashed cancel token, and the notification outbox rows **in one transaction**.
6. On `23P01` → 409. The exclusion constraint has the final say, so the step 4 check needs no locking.

Other concurrency points: status changes and reschedules use **optimistic concurrency** on PostgreSQL `xmin` (conflict → 409 `concurrency-conflict`; the client refetches). Rescheduling is an `UPDATE` of `starts_at/ends_at` and is guarded by the same exclusion constraint.

## 8. Time zone handling
- The clinic's `time_zone` is an IANA ID validated against `TimeZoneInfo.FindSystemTimeZoneById` (.NET resolves IANA IDs on Windows and Linux through ICU). Container images must include ICU/tzdata (aspnet images do; avoid `InvariantGlobalization`).
- Availability is computed per **local date**: local working intervals → minus local exceptions → converted to UTC → slots generated on the local clock grid → filtered against UTC appointments and "now".
- DST safety (relevant only if a clinic picks a DST zone): skip local times that don't exist; for ambiguous local times, take the earlier offset. Unit tests cover `America/New_York` transitions even though `Asia/Manila` has no DST.
- The API returns instants as ISO-8601 UTC (`Z`) **plus** the clinic `timeZone`. The SPA formats in the clinic zone (not the browser's), because patients book clinic-local times.
- Reminder `due_at = starts_at − 24h` is UTC arithmetic. "24 hours before" is an absolute duration, so it stays correct across DST.

## 9. Background jobs and notifications

### 9.1 Outbox design (ADR-007)
```mermaid
sequenceDiagram
  participant H as Handler (booking/status change)
  participant DB as PostgreSQL
  participant D as Dispatcher (Hangfire recurring, every minute)
  participant M as SMTP provider
  H->>DB: BEGIN; write appointment; upsert notifications rows; COMMIT
  loop every minute
    D->>DB: claim due rows (FOR UPDATE SKIP LOCKED, lease 5 min)
    D->>D: per row: new DI scope, set tenant context = row.tenant_id
    D->>DB: load appointment (tenant-filtered), guard still relevant
    D->>M: send email
    D->>DB: mark sent / schedule retry / fail / cancel-as-stale
  end
```
- `notifications` rows are written **in the same transaction** as the business change. That guarantees no lost notifications and no notification for a rolled-back booking.
- **Dedupe:** unique `dedupe_key`, for example `appt:{id}:reminder:{startsAtUnix}` or `appt:{id}:confirmed`. Inserts use `ON CONFLICT DO NOTHING`. A reschedule cancels the old pending reminder and inserts one keyed to the new start time, so a patient never gets two reminders for the same start time and does get one for the new time.
- **Stale guard at send time:** a reminder is sent only if the appointment is still `confirmed` and `starts_at` matches. Otherwise the row is marked `cancelled`.
- **Retries:** transient failures (SMTP 4xx, network, timeout) back off at 1 m, 5 m, 15 m, 1 h, then 4 h. After 5 attempts the row is `failed`. Permanent failures (SMTP 5xx such as invalid mailbox) fail immediately. Failures are visible on the clinic's appointment detail view.
- **Crash safety:** claimed rows get `status=processing, locked_until=now+5m`. If the process dies, the lease expires and the row is reclaimed. Delivery is **at least once**. Duplicates are possible only in the narrow crash-after-send window, which is acceptable for reminders.
- **Multi-instance safety:** `SKIP LOCKED` claiming plus Hangfire `DisableConcurrentExecution` on the recurring job.
- **Tenant isolation in jobs:** the dispatcher's claim query is the only cross-tenant read. All further loading runs in a per-row scope whose tenant context comes from the row. A tenant mismatch fails the row loudly.

### 9.2 Why Hangfire is still used
It provides persistent recurring scheduling across restarts, a distributed lock, a dashboard (development only, or behind an allow-list in production), and a familiar portfolio talking point, at the cost of one library and its own `hangfire` schema. **Alternative kept open:** the dispatcher is a plain class (`NotificationDispatcher.RunOnceAsync`), so it could run in a `BackgroundService` or an Azure Container Apps scheduled job without code changes.

### 9.3 Email delivery
- `INotificationChannel` keyed by channel (`email` in the MVP). `EmailChannel` renders a template and sends through `IEmailTransport` (MailKit SMTP).
- Templates: plain C# render functions producing HTML (all values HTML-encoded) plus a text body. Content: clinic name and address, service, practitioner, local date/time with zone, status, cancel link.
- Providers: **Mailpit** (dev, Docker, $0). **Resend SMTP** in production (free 3,000/month, 100/day; needs a verified domain, and a domain costs about US$10–15/year, a **paid item to approve**). **Brevo** SMTP as an alternative free tier. Changing provider is a configuration change.
- SMS: deferred. Adding it means implementing `SmsChannel` and inserting rows with `channel='sms'`. No schema change.

## 10. Security checklist (MVP)
- Tenant isolation layers (§4.3). IDOR prevention through 404 on foreign IDs; UUIDv7 IDs (unguessable enough that guessing is not the protection, only an obstacle).
- Public endpoints expose a **public projection** only: clinic display info, active services, practitioner display name/title, free slots. Never patient data, other appointments, staff emails or internal IDs of other tenants.
- Abuse: per-IP rate limits on public and auth endpoints; Cloudflare Turnstile (free) on booking and registration; cap of 3 upcoming active bookings per patient email per clinic.
- Cancel and invite tokens: 32 random bytes, base64url, stored as SHA-256 hashes, single use, with expiry. The cancel link carries the token in the URL **fragment**, so it doesn't land in server logs.
- Input validation on every DTO; output encoding in email templates; React escaping by default.
- Security headers (CSP, HSTS, X-Content-Type-Options, Referrer-Policy) set by middleware.
- Logging: structured, with no PII (patient name, email and phone are masked).
- Secrets: user-secrets locally; environment variables / platform secrets in Azure. Nothing in the repo.

## 11. Deployment architecture (summary)
One container image (multi-stage: Node builds the SPA → `dotnet publish` → `aspnet:10.0` runtime with the SPA in `wwwroot`), a managed PostgreSQL, and an SMTP provider. Migrations run as an explicit release step (EF migration bundle), not on app start in production. Options and costs: [deployment-design.md](deployment-design.md).

## 12. Architecture Decision Records

| ADR | Decision | Alternatives | Rationale / trade-off |
|---|---|---|---|
| 001 | Modular monolith, single deployable | Microservices; Clean Architecture multi-project | Least moving parts. Core project isolates testable logic. Can be split later along feature folders. |
| 002 | Shared DB + shared schema + `tenant_id` | Schema/DB per tenant | Cheapest, simplest ops; isolation through layered guards. |
| 003 | Tenant from auth claim (app) and URL slug (public) | Subdomains; header | Free, works on localhost and any host. Subdomains can be added later as an alias. |
| 004 | Query filters + write interceptor + composite FKs; **RLS deferred** | RLS now | Database-level guarantee against cross-tenant references at low complexity; RLS is the documented next hardening step. |
| 005 | Exclusion constraint (`btree_gist`, `tstzrange`) | Unique start time; serializable transactions; advisory locks; app-only checks | Only option that is correct for durations and overlaps, race-proof and cheap. |
| 006 | Identity + same-origin HttpOnly cookies | JWT; external IdP | Smallest secure surface for a browser SPA. |
| 007 | Outbox table + Hangfire recurring dispatcher | Per-appointment Hangfire delayed jobs; BackgroundService only | Dedupe, reschedule and cancel become row updates; transactional with business writes. |
| 008 | Email only in the MVP via SMTP (Mailpit/Resend/Brevo); SMS deferred | SendGrid; Semaphore | Free; provider-agnostic; SMS costs money. |
| 009 | Avoid MediatR, AutoMapper, FluentAssertions v8+, FullCalendar premium | – | Licensing cost and risk; little value at this size. |
| 010 | .NET 10 LTS | .NET 11 STS | Support until Nov 2028; broadest library compatibility. |
| 011 | UUIDv7 primary keys | bigint identity | Non-sequential public IDs, good index locality, app-generated. |
| 012 | Single React app with lazy route areas | Two apps | Shared code/design; route splitting covers bundle size. |

## 13. Risks
| Risk | Mitigation |
|---|---|
| A developer forgets the tenant filter on a new entity | `ITenantOwned` marker + model-building convention applies filters automatically; a test fails if any `ITenantOwned` entity lacks a filter; endpoint-inventory isolation meta-test. |
| Hangfire.PostgreSql has no official .NET 10 statement | Verified to be in active use with net10 packages. If incompatible, fall back to a `BackgroundService` running the same dispatcher class (§9.2). |
| Free-tier email daily cap (100/day on Resend) | Enough for the MVP or demo. Notification `failed` status surfaces caps; Brevo is the alternative. |
| Azure free PostgreSQL expires after 12 months | Documented cost; Neon/Supabase free tiers as fallback; portable connection string. |
| Spam bookings tie up slots | Turnstile, rate limits, per-email cap, clinic can cancel; Pending mode available per clinic. |
