# Implementation Roadmap

Status: **Proposed (2026-12-14).** The work is split into **13 OpenSpec changes** under `openspec/changes/`. Each change is a vertical slice (database, API and UI where relevant) with its own tests, completed test-first. A change is implemented only after you approve it (`/opsx:apply <change>`), and archived when done (`/opsx:archive`), which merges its delta specs into `openspec/specs/`.

## 1. Changes and dependencies

| # | Change | Capabilities (specs) | Depends on | Brief phase |
|---|---|---|---|---|
| 1 | `setup-project-foundation` | `api-conventions` | – | 1 Foundation |
| 2 | `add-clinic-registration-and-auth` | `identity-access`, `tenancy`, `clinic-management` | 1 | 1 Foundation |
| 3 | `add-email-notification-outbox` | `notifications` | 2 | 5 (pulled forward) |
| 4 | `add-practitioner-management` | `practitioners` | 2 | 2 Clinic mgmt |
| 5 | `add-staff-invitations-and-roles` | `identity-access` (modified) | 2, 3, 4 | 1 Foundation |
| 6 | `add-service-catalog` | `services` | 4 | 2 Clinic mgmt |
| 7 | `add-working-schedules-and-exceptions` | `schedules` | 4 | 2 Clinic mgmt |
| 8 | `add-availability-calculation` | `availability` | 6, 7 | 3 Booking |
| 9 | `add-public-booking` | `booking` | 3, 8 | 3 Booking |
| 10 | `add-appointment-management` | `appointments`, `schedules` (modified) | 9 | 4 Appt mgmt |
| 11 | `add-reminders-and-patient-cancellation` | `notifications`, `booking` (modified) | 10 | 5 Notifications |
| 12 | `add-clinic-dashboard` | `dashboard` (+ Dockerfile, E2E suite, security review) | 5, 10, 11 | 4 / 6 |
| 13 | `prepare-azure-deployment` | `deployment` | 12 | 7 Deployment |

```mermaid
flowchart LR
  C1[1 foundation] --> C2[2 registration+auth]
  C2 --> C3[3 email outbox]
  C2 --> C4[4 practitioners]
  C3 --> C5[5 invitations+roles]
  C4 --> C5
  C4 --> C6[6 services]
  C4 --> C7[7 schedules]
  C6 --> C8[8 availability]
  C7 --> C8
  C8 --> C9[9 public booking]
  C3 --> C9
  C9 --> C10[10 appointment mgmt]
  C10 --> C11[11 reminders+patient cancel]
  C10 --> C12[12 dashboard + E2E]
  C5 --> C12
  C11 --> C12
  C12 --> C13[13 deployment]
```

**Why the order differs from the brief's phases:**
- The email outbox (brief Phase 5) moves up to change 3, because invitations and password reset (change 5) and booking confirmations (change 9) need dependable email.
- Practitioners (4) come before invitations (5), because a practitioner login is linked to an existing practitioner record.
- Changes 5, 6 and 7 can run in either order once 4 is done.
- Brief Phase 6 (testing and hardening) isn't a separate phase. Isolation, concurrency, auth and job tests land **inside** each change. Change 12 adds the production Dockerfile, the full E2E journey suite and a security review, because it completes the user journey.

## 2. Milestones and exit criteria

| Milestone | Changes | Exit criteria (all must hold) |
|---|---|---|
| **M1: Walking skeleton** | 1 | `docker compose up` + `dotnet run` + `npm run dev` work; `/health/ready` is green against Postgres; CI runs a Testcontainers test; ProblemDetails format in place |
| **M2: Tenants and messaging** | 2, 3 | Owner registers a clinic, logs in and out; two-tenant isolation fixture and endpoint-inventory meta-test exist and pass; the outbox delivers a test email to Mailpit through Hangfire |
| **M3: Clinic configuration and team** | 4, 5, 6, 7 | Practitioners, services and weekly hours/exceptions manageable in the UI; staff and practitioners join via emailed invitations; role matrix enforced; isolation tests cover every new endpoint |
| **M4: Bookable** | 8, 9 | Patient books via `/book/{slug}`; 20-way concurrency test passes repeatedly; confirmation email delivered; Turnstile and rate limits active |
| **M5: Operable** | 10, 11, 12 | Staff manage the day calendar, statuses and reschedules; reminders sent at T−24h exactly once; patient cancel link works; dashboard shows counts; all E2E journeys green; security review recorded |
| **M6: Deployable** | 13 | Production image and migration bundle build in CI; Bicep and release workflow reviewed; cost estimate re-verified; **deploy only after explicit approval** |

**MVP definition of done:** M1–M5 complete, all spec scenarios mapped to passing tests, `openspec validate --all --strict` clean, and every change archived.

## 3. Working agreement per change
1. Re-read the change's `proposal.md`, delta specs and `design.md`, then confirm with you before applying.
2. For each task in `tasks.md`: write a failing test for the scenario → implement the minimum → refactor → tick the box.
3. Keep `docs/planning/*.md` in sync when a design decision changes (as part of the same change).
4. Open a PR per change (or a small series), with CI green, then archive the change.

## 4. Traceability: brief requirements → changes

| Brief requirement | Change(s) |
|---|---|
| 3.1 Owner registration creates a tenant; secure auth; users tied to a tenant; RBAC; no cross-workspace access | 2, 5 |
| 3.2 Clinic info/settings; public booking page; workspace and dashboard; tenant resolution | 2, 9, 12 |
| 3.3 Practitioners managed by owner/staff; belong to clinic; professional details | 4 |
| 3.3 Working schedules; per-day hours; unavailable dates and exceptions | 7 |
| 3.4 Services: name, description, duration; per clinic; linked to practitioners; create/update/deactivate | 6 |
| 3.5 Public booking: browse services, select practitioner, view slots, contact info | 8, 9 |
| 3.5 Validate availability before confirming; prevent duplicates and overlaps; confirmation | 9 |
| 3.5 No exposure of private or other clinics' data | 9 (+ isolation suite from 2) |
| 3.6 Daily calendar; display patient/practitioner/service/time; status updates; 5 statuses | 10 |
| 3.7 Confirmation notifications | 9 (enqueue), 3 (delivery) |
| 3.7 Reminders about 24 h before; no duplicates | 11 |
| 3.7 Asynchronous delivery; retries | 3 |
| 3.7 Email + SMS | Email: 3, 9, 11. **SMS deferred** (§5) |
| 3.8 Dashboard: daily overview, calendar, status summaries, practitioner schedules, actions | 10, 12 |
| 5.1/5.2 Tenant isolation, IDOR, background-job isolation, DB safeguards | 2 (framework + suite), every change adds coverage; 3 (jobs) |
| 5.3 DB-enforced booking concurrency, durations and overlaps | 9 (constraint), 10 (reschedule) |
| 5.4 UTC storage, Asia/Manila default, local display, correct reminder timing | 2 (clinic zone), 7, 8, 11 |
| 5.5 Job reliability: confirmed-only reminders, dedupe, cancel/reschedule handling, retries, restarts | 3, 11 |
| 6 Security, validation, pagination, indexing | 1 (conventions), each change |
| 4.6 Testing: xUnit, integration, Testcontainers | 1 (harness), every change |
| 4.7 Docker and Azure | 1 (compose), 12 (Dockerfile), 13 (Azure) |

## 5. Deferred and stretch items (not in MVP)
| Item | Notes | Approval needed |
|---|---|---|
| **SMS notifications** (Semaphore or comparable) | Add an `sms` channel implementation; the schema already supports `channel='sms'`; patient phone is already collected | **Yes, paid credits (about ₱0.56/SMS)** |
| Subdomain tenant aliases | `{slug}.domain` → same slug resolution | Yes, domain purchase |
| PostgreSQL Row-Level Security | Hardening layer (ADR-004) | No |
| Owner email verification | Deferred risk A13 | No |
| "Any available practitioner" booking | Availability across practitioners | No |
| Patient self-reschedule | Currently cancel + rebook | No |
| Subscription plans (brief 7.1) | No paid billing provider without approval | Yes if paid provider |
| Waitlist (7.2), no-show analytics (7.3), patient records & consent management (7.4) | Status history table already supports analytics | No |
| Data retention / anonymization job | RA 10173 alignment | No |
