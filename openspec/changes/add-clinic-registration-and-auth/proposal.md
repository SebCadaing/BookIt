# Proposal

## Why

Clinic owners need to sign up and get their own isolated workspace. Every later feature relies on knowing who the user is and which clinic (tenant) a request belongs to. The isolation machinery must exist before any tenant-owned data does, so every feature built afterwards inherits it.

## What Changes

- Owner registration that creates a user, a clinic (tenant) with a unique slug, and an owner membership in one transaction, then signs the owner in.
- Cookie-based sign-in, sign-out and current-user endpoints with antiforgery protection, lockout and rate limiting; Turnstile verification on registration.
- Tenant context resolution from the session claim, fail-closed query filtering, write-side tenant stamping and checks, and the composite-key convention for tenant-owned tables.
- Clinic profile and booking-settings endpoints (owner edits, members read), including time zone (default Asia/Manila).
- The two-tenant isolation test fixture, the endpoint-inventory meta-test and the architecture tests that every later change extends.
- SPA: register, login and logout pages, auth guard for `/app/*`, clinic settings page.

## Capabilities

### New Capabilities
- `identity-access`: Accounts, sign-in sessions, CSRF protection, brute-force protection, and role-based access to clinic workspaces.
- `tenancy`: How requests are bound to a clinic and how one clinic's data is kept inaccessible to every other clinic.
- `clinic-management`: The clinic profile, public slug, time zone and booking settings that owners configure.

### Modified Capabilities
<!-- none -->

## Impact

- New tables: `clinics`, Identity `users` (+ claims/logins/tokens), `memberships`.
- New endpoints: `/api/auth/*` (register, login, logout, me, antiforgery), `/api/app/clinic`.
- New infrastructure: `ITenantContext`, tenant query-filter convention, `TenantWriteGuardInterceptor`, `IHumanVerifier` (Turnstile), rate-limit policies `auth` and `app`.
- Dependencies: ASP.NET Core Identity (EF stores).
