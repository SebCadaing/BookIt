# Spec Delta

## Purpose

Defines how the application behaves when deployed to production: configuration, database migrations, ingress handling, secrets and release safety.

## ADDED Requirements

### Requirement: Fail-fast configuration
In production, the application SHALL refuse to start when a required setting is missing or invalid (database connection, email transport, Turnstile keys, public base URL). It SHALL log which setting is missing without logging secret values.

#### Scenario: Missing email settings
- **WHEN** the application starts in Production without SMTP settings
- **THEN** startup fails with an error naming the missing setting and no secret values

### Requirement: Explicit schema migration
In production, the application SHALL NOT change the database schema on startup. Schema migrations SHALL be applied by a separate release step before the new version receives traffic. The readiness probe SHALL report not-ready while migrations are pending.

#### Scenario: Pending migrations
- **WHEN** a new version starts against a database missing its latest migration
- **THEN** the schema is not modified and `/health/ready` returns 503

### Requirement: Correct client information behind ingress
Behind the hosting platform's ingress, the application SHALL use the original client IP and scheme only when forwarded headers come from configured trusted proxies. Rate limits and secure-cookie handling SHALL rely on those values.

#### Scenario: Trusted proxy
- **WHEN** a request arrives through the configured ingress with an `X-Forwarded-For` header
- **THEN** rate limiting partitions by the forwarded client IP

#### Scenario: Untrusted forwarded header
- **WHEN** a request from an untrusted source sends an `X-Forwarded-For` header
- **THEN** the header is ignored

### Requirement: Production hardening defaults
In production, the background job dashboard and the OpenAPI document SHALL NOT be publicly reachable, and the container SHALL run as a non-root user.

#### Scenario: Job dashboard hidden
- **WHEN** an anonymous request is made to `/hangfire` in Production
- **THEN** the response is 404

### Requirement: Secrets stay out of source control
Secrets SHALL come only from the environment or platform secret stores, and the repository SHALL contain none. CI SHALL fail if a likely secret is committed.

#### Scenario: Secret committed by mistake
- **WHEN** a commit adds a file containing a connection string with a password
- **THEN** the CI secret scan fails the build

### Requirement: Approved, reversible releases
Releases to Azure SHALL require a manual approval step. Each release SHALL keep the previous version available for rollback.

#### Scenario: Rollback
- **WHEN** a release fails its post-deployment health check
- **THEN** traffic is returned to the previous version and the failure is reported
