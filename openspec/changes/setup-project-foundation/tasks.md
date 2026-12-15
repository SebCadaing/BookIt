# Tasks

## 1. Repository and backend skeleton

- [x] 1.1 Add `global.json` (SDK 10.0.x), `Directory.Build.props` (nullable, warnings as errors, analyzers), `Directory.Packages.props`, `.editorconfig`, `.gitignore`; verify `dotnet build` succeeds on an empty solution
- [x] 1.2 Create `ClinicBooking.Core`, `ClinicBooking.Api`, `ClinicBooking.Core.Tests`, `ClinicBooking.Api.Tests` projects with references per architecture-design §3.1; verify `dotnet test` runs (zero tests, exit 0)
- [x] 1.3 Add banned-API analyzer forbidding `DateTime.Now/UtcNow` and `DateTimeOffset.Now/UtcNow`; register `TimeProvider.System`; verify a deliberate violation fails the build, then remove it

## 2. Local environment

- [x] 2.1 Add `docker-compose.yml` (postgres:17-alpine with volume, axllent/mailpit) and `.env.example`; verify `docker compose up -d` gives a reachable Postgres on 5432 and the Mailpit UI on 8025
- [x] 2.2 Add `README.md` "Getting started" (prerequisites, compose, user-secrets, run commands); verify by following it on a clean clone

## 3. Persistence and test harness

- [ ] 3.1 Write a failing integration test: `ApiFactory` starts against a Testcontainers PostgreSQL and `GET /health/live` returns 200
- [ ] 3.2 Wire `AppDbContext` (Npgsql, snake_case naming), Data Protection keys table, initial migration, dev-only auto-migrate flag; make 3.1 pass
- [ ] 3.3 Add Respawn reset between tests (excluding `__EFMigrationsHistory`) and `FakeTimeProvider` injection in `ApiFactory`; verify with a test that writes a row in test A and sees an empty table in test B
- [ ] 3.4 Write failing tests for `/health/ready` (200 when migrated; 503 when the connection string points to a stopped container), then implement the health checks

## 4. API conventions

- [ ] 4.1 Write failing tests for the problem-details scenarios (validation 400 with `errors`, unhandled 500 without internals, unknown `/api/*` 404 as problem JSON); implement `AddProblemDetails`, the exception handler and the `Problems` catalogue
- [ ] 4.2 Write a failing test asserting security headers on an API response; implement the headers middleware (HSTS only outside Development)
- [ ] 4.3 Write a failing test that `/book/some-slug` returns `index.html` while `/api/nope` returns problem JSON; implement static files and the SPA fallback that excludes `/api`, `/health`, `/hangfire`, `/openapi`
- [ ] 4.4 Add the OpenAPI document; write a test asserting `/openapi/v1.json` lists the health endpoints in Development
- [ ] 4.5 Add the request logging middleware and the PII masking helper; write a unit test that the masker redacts email, phone and name properties

## 5. Frontend skeleton

- [ ] 5.1 Scaffold `web/` (Vite React TS strict, ESLint, Prettier, Vitest + RTL + MSW, Mantine, React Router, TanStack Query) with the folder layout from architecture-design §3.3; verify `npm run lint`, `npm run typecheck` and `npm test` pass with one smoke test
- [ ] 5.2 Configure the Vite dev proxy for `/api`; add the typed API client wrapper and the `npm run gen:api` script using `openapi-typescript`; verify generated types compile
- [ ] 5.3 Add route shells for `/book/:slug`, `/app/*`, `/login`, `/register` with lazy loading; write a test that each route renders its placeholder

## 6. Continuous integration

- [ ] 6.1 Add `.github/workflows/ci.yml` (format check, build, Core tests, API tests with Testcontainers, web lint/typecheck/test, `dotnet ef migrations has-pending-model-changes`); verify the workflow passes on a branch push
