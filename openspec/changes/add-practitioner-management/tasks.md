# Tasks

## 1. Schema

- [ ] 1.1 Add the `Practitioner` entity (tenant-owned, alternate key `(tenant_id, id)`, `xmin` version) and a migration that also adds the composite FK `memberships(tenant_id, practitioner_id)`; verify the constraint exists via `pg_constraint`
- [ ] 1.2 Write the database-level test deferred from add-clinic-registration-and-auth task 5.3: a direct insert of a membership referencing another clinic's practitioner raises an FK violation

## 2. API

- [ ] 2.1 Write failing tests for create/update (201, validation 400, stale version 409, practitioner-role 403); implement `POST` and `PUT /api/app/practitioners`
- [ ] 2.2 Write failing tests for list (pagination, `includeInactive`) and detail; implement the `GET` endpoints with the pagination helper
- [ ] 2.3 Write failing tests for deactivate/activate, including `futureAppointmentCount` (0 for now; extended in add-appointment-management); implement the endpoints
- [ ] 2.4 Add all practitioner endpoints to the two-tenant isolation matrix (read, update, deactivate with foreign ids → 404, clinic B unchanged); verify the endpoint-inventory meta-test passes

## 3. Frontend

- [ ] 3.1 Write component tests for the practitioner list (active filter, pagination) and form (validation, conflict message); implement the pages under `features/practitioners`
- [ ] 3.2 Write a test that practitioner-role users see the list read-only (no create or edit actions); implement role-aware rendering
