# Proposal

## Why

Nothing exists yet. Every later change needs a buildable solution, a local PostgreSQL and mail environment, a test harness with real PostgreSQL, and shared API conventions (errors, health, security headers). Setting these up once keeps later feature changes small and consistent.

## What Changes

- Create the .NET 10 solution (`ClinicBooking.Core`, `ClinicBooking.Api`, two test projects) and the Vite + React + TypeScript `web/` app with the agreed folder structure (architecture-design §3).
- Add `docker compose` with PostgreSQL 17 and Mailpit; Vite dev proxy to the API.
- Add EF Core + Npgsql persistence wiring with snake_case naming and an initial empty migration; Data Protection key storage in PostgreSQL.
- Add the integration test harness: Testcontainers PostgreSQL assembly fixture, Respawn reset, `ApiFactory`, `FakeTimeProvider`.
- Establish API conventions: RFC 9457 ProblemDetails for all errors, health endpoints, security headers, structured logging without PII, OpenAPI document, SPA fallback.
- Add a GitHub Actions CI workflow (build, format check, tests, web lint/typecheck/test).

## Capabilities

### New Capabilities
- `api-conventions`: Cross-cutting HTTP behaviour every endpoint shares: error response format, health probes, security headers, and the OpenAPI contract.

### Modified Capabilities
<!-- none -->

## Impact

- New repository structure: `src/`, `tests/`, `web/`, `docker-compose.yml`, `.github/workflows/ci.yml`, `.editorconfig`, `Directory.Build.props`.
- Dependencies (all free/OSS): EF Core, Npgsql, EFCore.NamingConventions, xUnit v3, Shouldly, Testcontainers.PostgreSql, Respawn, Microsoft.Extensions.TimeProvider.Testing; React, Vite, TanStack Query, React Router, Mantine, Vitest, RTL, MSW, Playwright.
- Requires the .NET 10 SDK and Docker Desktop on the developer machine.
