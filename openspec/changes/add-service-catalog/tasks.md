# Tasks

## 1. Schema

- [ ] 1.1 Add the `Service` and `PractitionerService` entities and migration (CHECK on duration, unique `(tenant_id, lower(name))` via SQL, composite FKs on the join); verify constraints exist via `pg_constraint`
- [ ] 1.2 Write the database-level test: a direct insert of a cross-clinic `practitioner_services` row fails with an FK violation

## 2. Services API

- [ ] 2.1 Write failing tests for create/update (201, invalid duration, `name-taken` case-insensitive, same name allowed in another clinic, stale version 409, practitioner-role 403); implement the endpoints
- [ ] 2.2 Write failing tests for list/detail (`includeInactive`, `practitionerIds`) and deactivate/activate; implement them
- [ ] 2.3 Add service endpoints to the isolation matrix; verify the meta-test passes

## 3. Assignments

- [ ] 3.1 Write failing tests for `PUT /api/app/practitioners/{id}/services` (replace set, cross-clinic service id 404 with no partial change, cross-clinic practitioner 404); implement it transactionally and add it to the isolation matrix
- [ ] 3.2 Extend the practitioner detail response with `serviceIds`; update the existing practitioner detail test

## 4. Frontend

- [ ] 4.1 Write component tests for the services list and form (duration picker in 5-minute steps, `name-taken` message); implement them under `features/services`
- [ ] 4.2 Write tests for the service-assignment control on the practitioner page; implement it
