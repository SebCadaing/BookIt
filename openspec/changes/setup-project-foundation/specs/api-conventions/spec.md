# Spec Delta

## Purpose

Defines the HTTP behaviour every API endpoint shares: error format, health probes, security headers and the published API contract.

## ADDED Requirements

### Requirement: Errors use RFC 9457 problem details
Every non-success API response SHALL use the `application/problem+json` format with `type`, `title`, `status`, `code` and `traceId`. Validation failures SHALL also include an `errors` object keyed by field path.

#### Scenario: Validation failure
- **WHEN** a client sends a request body with an invalid field to any API endpoint
- **THEN** the response status is 400 with `code` `validation-failed` and `errors` naming the invalid field

#### Scenario: Unhandled server error hides internals
- **WHEN** an unexpected exception occurs while handling a request
- **THEN** the response status is 500 with `code` `internal-error` and a `traceId`, and no stack trace, SQL or exception message appears in the body

#### Scenario: Unknown API route
- **WHEN** a client requests a path under `/api/` that does not exist
- **THEN** the response status is 404 in problem-details format rather than the SPA HTML page

### Requirement: Health probes
The system SHALL expose `/health/live`, reporting that the process is running, and `/health/ready`, reporting that the database is reachable and fully migrated. Neither probe requires authentication or returns configuration details.

#### Scenario: Ready with database available
- **WHEN** the database is reachable and has no pending migrations
- **THEN** `GET /health/ready` returns 200

#### Scenario: Not ready without database
- **WHEN** the database is unreachable
- **THEN** `GET /health/ready` returns 503 while `GET /health/live` still returns 200

### Requirement: Security headers
Every response SHALL include `X-Content-Type-Options: nosniff`, a restrictive `Referrer-Policy`, and a `Content-Security-Policy`. Responses served over HTTPS outside development SHALL include `Strict-Transport-Security`.

#### Scenario: Headers on API response
- **WHEN** any API endpoint responds
- **THEN** the response contains the `X-Content-Type-Options`, `Referrer-Policy` and `Content-Security-Policy` headers

### Requirement: Published API contract
The system SHALL publish an OpenAPI document describing every API endpoint, and the document SHALL be reproducible in CI so client types can be generated from it.

#### Scenario: OpenAPI available in development
- **WHEN** the application runs in the Development environment
- **THEN** `GET /openapi/v1.json` returns a valid OpenAPI document listing the health endpoints

### Requirement: Single-page app fallback
Requests for non-API, non-health paths SHALL return the SPA entry document so client-side routes such as `/book/{slug}` and `/app/calendar` load directly.

#### Scenario: Deep link to a client route
- **WHEN** a browser requests `/book/smile-dental`
- **THEN** the response is the SPA `index.html` with status 200

### Requirement: No personal data in logs
Request logging SHALL NOT record request or response bodies, and SHALL mask patient names, emails and phone numbers wherever they appear in structured log properties.

#### Scenario: Booking request logged
- **WHEN** a request containing patient contact details is processed
- **THEN** the emitted log entries contain the route, status and duration but not the patient's name, email or phone
