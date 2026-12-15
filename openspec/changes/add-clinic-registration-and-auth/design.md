# Design

## Context

Builds on setup-project-foundation's skeleton. The tenancy model, auth choice and isolation layers are fixed in architecture-design §4 and §6. The table shapes are in database-design §3.1–3.3.

## Goals / Non-Goals

**Goals:**
- Isolation is enforced by infrastructure, so features cannot forget it.
- One reusable two-tenant fixture that later changes extend with their own endpoints.

**Non-Goals:**
- Invitations, staff and practitioner accounts, password reset (add-staff-invitations-and-roles).
- Owner email verification (deferred, risk A13).

## Decisions

- **`ITenantOwned` marker + model convention.** `OnModelCreating` loops over entity types implementing `ITenantOwned` and applies `HasQueryFilter(e => e.TenantId == _tenant.TenantId)`, where the context captures `ITenantContext`. A null tenant compares false, so the filter is fail-closed. Alternative, per-entity configuration: easy to forget.
- **`TenantWriteGuardInterceptor`** (`SaveChangesInterceptor`): Added entities get `TenantId` stamped when empty and rejected when it differs from the context's; a modified `TenantId` throws `TenantViolationException`. Raw SQL is avoided except in reviewed places.
- **Composite-key convention.** Tenant-owned principals get alternate key `(TenantId, Id)`. Dependents configure FKs with `HasForeignKey(d => new { d.TenantId, d.PractitionerId }).HasPrincipalKey(p => new { p.TenantId, p.Id })`. This change creates `memberships`; its practitioner FK is added by add-practitioner-management with the `practitioners` table.
- **Tenant resolution** happens in an endpoint filter on the `/api/app` group: it reads the `tenant_id` claim, then checks that the membership is active through a cached per-request lookup. `SecurityStampValidatorOptions.ValidationInterval = 1 min`, and deactivation updates the stamp.
- **Identity configuration:** `AddIdentityCore<User>` + `AddSignInManager` + EF stores. Cookie `__Host-cb.auth`, `Events.OnRedirectToLogin/AccessDenied` → 401/403. Password min length 10; lockout 5 attempts / 15 min. Data Protection keys come from setup-project-foundation.
- **Antiforgery:** `AddAntiforgery(o => o.HeaderName = "X-XSRF-TOKEN")`. `GET /api/auth/antiforgery` issues a JS-readable `XSRF-TOKEN` cookie. An endpoint filter validates the header on unsafe methods for `/api/app` and authenticated `/api/auth` routes.
- **Human verification:** `IHumanVerifier` with `TurnstileVerifier` (HTTP POST to Cloudflare siteverify) and `FakeHumanVerifier` for tests.
- **Registration transaction:** a single `SaveChanges` within an explicit transaction creates the user (via `UserManager` on the same DbContext), the clinic and the membership. The membership is written with the tenant context temporarily set to the new clinic id through a scoped `ITenantContext.SetForNewTenant`, which is allowed only in this handler and covered by an architecture-test allow-list.
- **Slug rules** live in `Core.Common.SlugRules` (pure, unit-tested). Uniqueness is enforced by a unique index; the handler retries a derived slug with a numeric suffix up to 5 times.
- **Architecture tests:** reflection checks that every `ITenantOwned` has a query filter, that `IgnoreQueryFilters` appears only in allow-listed types, and that no request DTO has a `TenantId` property.

## Risks / Trade-offs

- [Claims go stale after a role change] → 1-minute security-stamp validation plus a per-request membership check.
- [Registration can be used for spam workspaces] → Turnstile, `auth` rate limit; email verification later.
- [`IgnoreQueryFilters` misuse] → architecture test allow-list.
