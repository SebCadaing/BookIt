# Tasks

## 1. Schema and token utilities

- [ ] 1.1 Write failing unit tests for `SecureToken` (32-byte base64url generation, SHA-256 hash, constant-time compare), then implement it in Core
- [ ] 1.2 Add the `Invitation` entity and migration (database-design §3.4, partial unique open-invitation index, composite practitioner FK); verify `pg_constraint` contents in a test

## 2. Invitations

- [ ] 2.1 Write failing tests for `POST /api/app/invitations` (staff invite queues an email, practitioner invite validation, cross-tenant practitioner 404, `practitioner-already-linked`, `invitation-exists`, `already-member`, `user-belongs-to-another-clinic`, staff 403); implement the endpoint and `invitation` email kind
- [ ] 2.2 Write failing tests for list and revoke; implement `GET` and `DELETE /api/app/invitations`
- [ ] 2.3 Write failing tests for preview and accept (staff, practitioner link in `me`, expired, revoked, reused, concurrent double-accept); implement the public invitation endpoints
- [ ] 2.4 Add invitation endpoints to the isolation matrix (foreign invitation id → 404); verify the meta-test passes

## 3. Members

- [ ] 3.1 Write failing tests for listing members and deactivate/reactivate (owner only, cross-tenant 404, last-owner 409, deactivated user gets 401 after 1 minute via `FakeTimeProvider`); implement `/api/app/members`
- [ ] 3.2 Write the role-matrix test helper (endpoint × role expectations from architecture-design §6.1) covering all endpoints so far; verify it passes

## 4. Password reset

- [ ] 4.1 Write failing tests for forgot (identical 202 for known and unknown email; email queued only for known), reset (success, token reuse rejected, old password rejected) and session invalidation; implement the endpoints and the `password_reset` email kind

## 5. Frontend

- [ ] 5.1 Write tests for the members page and invite form (role choice, practitioner picker shows only unlinked practitioners, error messages); implement them
- [ ] 5.2 Write tests for the accept-invitation page (reads the token from the URL fragment, preview shown, invalid token message, success redirects into `/app`); implement it
- [ ] 5.3 Write tests for the forgot/reset password pages; implement them
