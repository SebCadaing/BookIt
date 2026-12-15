# Tasks

## 1. Domain rules (Core)

- [ ] 1.1 Write failing unit tests for `SlugRules` (derivation, diacritics, reserved words, length, pattern), then implement them
- [ ] 1.2 Write failing unit tests for `ClinicSettings` validation (allowed slot intervals, ranges, IANA zone check), then implement them

## 2. Schema and tenancy infrastructure

- [ ] 2.1 Add `Clinic`, `User` (Identity), `Membership` entities, the `ITenantOwned` marker, and a migration with the constraints from database-design §3.1–3.3; verify `has-pending-model-changes` is clean
- [ ] 2.2 Write failing integration tests: tenant-owned reads with no tenant return nothing; a save without a tenant throws; a changed `TenantId` throws. Implement `ITenantContext`, the query-filter convention and `TenantWriteGuardInterceptor`
- [ ] 2.3 Add architecture tests (query filter on every `ITenantOwned`, `IgnoreQueryFilters` allow-list, no `TenantId` on request DTOs); verify they pass and fail on a deliberate violation

## 3. Registration and sessions

- [ ] 3.1 Write failing tests for registration scenarios (success with cookie, `email-taken`, `slug-taken`, reserved slug, weak password, human verification failure); implement `IHumanVerifier` (Turnstile + fake) and `POST /api/auth/register`
- [ ] 3.2 Write failing tests for sign-in, invalid credentials, sign-out, `GET /api/auth/me`, and 401-not-redirect; configure Identity cookies and implement the endpoints
- [ ] 3.3 Write failing tests for lockout (5 failures, 15-minute expiry via `FakeTimeProvider`); configure lockout options
- [ ] 3.4 Write failing tests for antiforgery (missing header rejected, valid header accepted); implement `GET /api/auth/antiforgery` and the validation filter
- [ ] 3.5 Write a failing test for the `auth` rate-limit policy (429 + `Retry-After`); configure the rate limiter with forwarded-headers support

## 4. Clinic settings

- [ ] 4.1 Write failing tests for `GET/PUT /api/app/clinic` (owner update, stale version 409, invalid zone, invalid interval, staff 403, defaults after registration); implement endpoints with `xmin` concurrency
- [ ] 4.2 Write failing tests for tenant-claim handling: the tenant id in query or header is ignored; a tampered cookie gets 401; a deactivated membership loses access after the stamp interval. Implement the tenant-resolution endpoint filter

## 5. Isolation framework

- [ ] 5.1 Build `TwoTenantFixture` (clinics A and B, owners and staff, with seeded settings) and the isolation matrix table; add clinic endpoints to it and verify cross-tenant cases pass
- [ ] 5.2 Implement the endpoint-inventory meta-test with an exemption list (`/api/auth/*` justified); verify it fails when a dummy unlisted endpoint is added
- [ ] 5.3 Write a database-level test that inserts a cross-tenant `memberships.practitioner_id` reference once practitioners exist. For now, assert the composite alternate key exists on `clinics`/`memberships` via `pg_constraint`, with a TODO linked to add-practitioner-management

## 6. Frontend

- [ ] 6.1 Write component tests for the register form (validation messages, Turnstile widget placeholder, server `slug-taken` error shown); implement the register page and API hooks
- [ ] 6.2 Write tests for login/logout and the `/app` auth guard (redirects to `/login`, restores the intended route); implement them with TanStack Query `me` query and antiforgery header injection in the API client
- [ ] 6.3 Write tests for the clinic settings form (owner editable, staff read-only, conflict message on 409); implement the settings page
- [ ] 6.4 Update `docs/planning/api-design.md` if any contract detail changed during implementation; verify the generated OpenAPI types match
