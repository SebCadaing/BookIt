# Design

## Context

Builds on identity and tenancy (add-clinic-registration-and-auth), the outbox (add-email-notification-outbox) and practitioners (add-practitioner-management). Table shape: database-design §3.4. Endpoints: api-design §4.1 and §4.3.

## Goals / Non-Goals

**Goals:**
- Tokens that are useless if the database leaks (only hashes are stored) and never appear in server logs.

**Non-Goals:**
- Inviting additional owners or transferring ownership.
- Inviting an existing user into a second clinic (the MVP one-clinic rule).

## Decisions

- **Invitation token:** 32 random bytes from `RandomNumberGenerator`, base64url-encoded. The database stores only `SHA-256(token)`. The link `{PublicBaseUrl}/invite/accept#token=…` uses the URL fragment, so the token isn't sent in request lines. The SPA posts it in a JSON body.
- **Email payload:** the raw link is placed in `notifications.payload` for rendering and erased after sending (outbox requirement). The dedupe key is `invite:{invitationId}`.
- **Acceptance** runs in one transaction: create the user via `UserManager`, create the membership under the invitation's tenant (tenant context set from the invitation, an allow-listed resolution path), set `accepted_at`, sign in. Concurrent double-acceptance is prevented by a conditional update `accepted_at IS NULL`.
- **Password reset** uses Identity's `GeneratePasswordResetTokenAsync`, sent through the outbox (kind `password_reset`, dedupe key `pwreset:{userId}:{timestamp-bucket}`). After a reset, `UpdateSecurityStampAsync` ends existing sessions at the next 1-minute validation.
- **Account emails and tenants:** a password-reset notification is stored under the user's clinic tenant (every user has exactly one membership in the MVP), which keeps `tenant_id NOT NULL` on notifications.
- **Last-owner rule:** checked in the handler under the membership row lock (`SELECT … FOR UPDATE` on the clinic's active owner memberships) to avoid two concurrent demotions.

## Risks / Trade-offs

- [The one-clinic rule blocks consultants who work at two clinics] → Accepted for the MVP. The schema supports lifting it later.
- [Invitation emails count against the free email cap] → Volumes are low.
