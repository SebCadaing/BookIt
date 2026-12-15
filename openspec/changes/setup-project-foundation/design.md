# Design

## Context

The repository is empty apart from planning docs. The decisions are fixed in `docs/planning/architecture-design.md` (§3 layout, §3.2 building blocks) and `testing-strategy.md` §4.1 (fixture). This change makes them concrete without any feature logic.

## Goals / Non-Goals

**Goals:**
- A newcomer can clone, run `docker compose up -d`, `dotnet run`, `npm run dev` and reach a working app shell.
- CI proves a Testcontainers-backed integration test runs.

**Non-Goals:**
- Authentication, tenant model, any business tables (add-clinic-registration-and-auth onward).
- Production Dockerfile (add-clinic-dashboard) and Azure assets (prepare-azure-deployment).

## Decisions

- **Minimal APIs with route groups** rather than controllers: less ceremony, endpoint filters fit antiforgery and tenant resolution. Alternative, controllers: more familiar but heavier for this size.
- **ProblemDetails via `AddProblemDetails` + a single exception handler** that maps known domain exceptions (added by later changes) to codes. A central `Problems` catalogue holds the `type`/`code` constants listed in api-design §6.
- **Testcontainers assembly fixture + Respawn.** One container per run keeps the suite fast. Respawn excludes `__EFMigrationsHistory` (and later the `hangfire` schema).
- **`TimeProvider` registered as a singleton** (`TimeProvider.System`) from day one, so no code ever calls `DateTime.UtcNow`. An analyzer rule (banned API list via `Microsoft.CodeAnalysis.BannedApiAnalyzers`) forbids `DateTime.Now/UtcNow` and `DateTimeOffset.Now/UtcNow`.
- **Central package management** (`Directory.Packages.props`) and `TreatWarningsAsErrors` for consistent dependencies and quality.
- **Frontend tooling**: Vite + React + TS strict, ESLint (flat config), Prettier, Vitest + RTL + MSW, Mantine provider, React Router, TanStack Query client. `openapi-typescript` script generates `web/src/api/schema.d.ts` from the API's OpenAPI document.
- **Logging**: built-in `ILogger` with JSON console formatter. Request logging middleware records method, route template, status and duration only.

## Risks / Trade-offs

- [The .NET 10 SDK isn't installed yet; only an 11 RC is present] → A `global.json` pins SDK 10.0.x with `rollForward: latestFeature`. Install the SDK before starting.
- [Docker Desktop must be running for integration tests] → Documented in the README. Tests fail fast with a clear message if Docker is unavailable.
