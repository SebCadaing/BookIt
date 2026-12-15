# Spec Delta

## Purpose

Binds every request to exactly one clinic from a trusted source, and guarantees one clinic can never read, change or reference another clinic's data.

## ADDED Requirements

### Requirement: Tenant is resolved only from trusted sources
For authenticated clinic endpoints, the tenant SHALL come only from the signed-in user's active membership. Any tenant identifier a client supplies in the path, query, headers or body SHALL be ignored.

#### Scenario: Client-supplied tenant id is ignored
- **WHEN** an owner of clinic A calls `GET /api/app/clinic?tenantId={clinic B id}` with a header `X-Tenant-Id: {clinic B id}`
- **THEN** the response describes clinic A only

#### Scenario: Tampered session cookie
- **WHEN** a request presents a modified or forged session cookie
- **THEN** the response is 401 and no tenant data is returned

### Requirement: Fail-closed tenant scoping
When no tenant is resolved, tenant-owned data SHALL be neither readable nor writable. Reads SHALL return nothing and writes SHALL be rejected without being persisted.

#### Scenario: Write without tenant context
- **WHEN** application code attempts to save a tenant-owned record while no tenant is resolved
- **THEN** the save fails and no row is written

### Requirement: Cross-tenant identifiers behave as non-existent
Any request referencing another clinic's record, in the path or the body, SHALL produce the same 404 response as a non-existent identifier, and SHALL NOT change any data.

#### Scenario: Reading another clinic's record by id
- **WHEN** a member of clinic A requests a tenant-owned resource whose id belongs to clinic B
- **THEN** the response is 404 with code `not-found` and contains no clinic B data

#### Scenario: Modifying another clinic's record by id
- **WHEN** a member of clinic A sends an update or deactivation for a resource of clinic B
- **THEN** the response is 404 and clinic B's data is unchanged

### Requirement: Database rejects cross-tenant references
The database SHALL reject any tenant-owned row that references a parent row belonging to a different clinic, independently of application checks.

#### Scenario: Direct cross-tenant reference insert
- **WHEN** a row for clinic A is inserted directly into the database referencing a parent record of clinic B
- **THEN** the database raises a foreign-key violation and the row is not stored

### Requirement: Tenant ownership is immutable
A tenant-owned record's clinic SHALL never change after creation.

#### Scenario: Attempt to move a record between clinics
- **WHEN** application code changes the clinic of an existing tenant-owned record and saves
- **THEN** the save fails and the record keeps its original clinic

### Requirement: Isolation coverage is enforced for every endpoint
The automated test suite SHALL fail when any `/api/app/` or `/api/public/` endpoint lacks a cross-tenant test entry or an explicitly justified exemption.

#### Scenario: New endpoint without isolation test
- **WHEN** a developer adds an endpoint under `/api/app/` without adding it to the isolation matrix
- **THEN** the endpoint-inventory test fails and names the endpoint
