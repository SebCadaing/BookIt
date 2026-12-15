# Clinic Booking

Multi-tenant appointment booking for clinics: a .NET 10 API with a React + TypeScript SPA, backed by PostgreSQL.

Planning documents live in `docs/planning/`. Feature specs and task lists live in `openspec/`.

> **Status:** project foundation in progress (`openspec/changes/setup-project-foundation`). The `web/` app is added in task group 5, so the `npm` steps below start working then.

## Prerequisites

| Tool | Version | Notes |
|---|---|---|
| .NET SDK | 10.0.x | `global.json` pins it. A newer SDK (for example an 11 RC) can stay installed. |
| Node.js | 24 LTS | For `web/`. |
| Docker | Docker Desktop, or Docker Engine | Runs PostgreSQL and Mailpit, and the integration tests (Testcontainers). Docker must be running. |
| git | any recent | |

### Windows

Work inside WSL2 (Ubuntu) and keep the repository on the Linux filesystem, for example `~/clinic-booking`. Two reasons:

- Windows Smart App Control blocks unsigned assemblies that you build locally, so `dotnet test` and `dotnet run` fail on the Windows side.
- Linux file I/O is much faster than `/mnt/c`, and it matches CI.

Enable Docker Desktop's WSL integration for your distro (Settings, Resources, WSL integration). On a fresh Ubuntu without `sudo`, install .NET and Node under your home directory and install `libicu` as root, because .NET needs it to start.

## Getting started

```bash
# 1. Start PostgreSQL and Mailpit
cp .env.example .env        # optional: the defaults already work
docker compose up -d

# 2. Store the connection string as a user secret (never commit secrets)
cd src/ClinicBooking.Api
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=clinic_booking;Username=clinic;Password=clinic_dev_password"
cd ../..

# 3. Build and test
dotnet build
dotnet test

# 4. Run the API
dotnet run --project src/ClinicBooking.Api

# 5. Run the SPA (after task group 5)
cd web && npm install && npm run dev
```

Use the password from your `.env` if you changed it.

## Local services

| Service | Address | Purpose |
|---|---|---|
| PostgreSQL 17 | `localhost:5432` | Application database (volume `clinic-booking_postgres-data`) |
| Mailpit SMTP | `localhost:1025` | Catches outgoing email, no authentication |
| Mailpit UI | http://localhost:8025 | Read the emails the app sends |

All ports bind to `127.0.0.1` only. Stop the stack with `docker compose down`. Add `-v` to also delete the database volume.

## Tests

- `dotnet test` runs unit tests (`ClinicBooking.Core.Tests`) and integration tests (`ClinicBooking.Api.Tests`).
- Integration tests start their own PostgreSQL through Testcontainers, so they need Docker but not `docker compose up`.
- `dotnet test` exits with code 8 while a project has zero tests. This is expected only until the first test exists.

## Database migrations

EF Core migrations live in `src/ClinicBooking.Api/Infrastructure/Persistence/Migrations`. The `dotnet-ef` tool is pinned in `dotnet-tools.json`.

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/ClinicBooking.Api --output-dir Infrastructure/Persistence/Migrations
dotnet ef migrations has-pending-model-changes --project src/ClinicBooking.Api   # also run in CI
```

In the Development environment the API applies migrations at startup (`Database:AutoMigrate` in `appsettings.Development.json`). Other environments never auto-migrate.

## Health endpoints

`GET /health/live` reports that the process is running. `GET /health/ready` returns 200 only when the database is reachable and fully migrated, and 503 otherwise. Neither needs authentication or exposes configuration.

## Troubleshooting

- **`An Application Control policy has blocked this file`:** you are running on the Windows side with Smart App Control enabled. Use WSL2 as described above.
- **Integration tests fail to start a container:** make sure Docker is running and, in WSL, that Docker Desktop's WSL integration is enabled for your distro.
- **Port 5432, 1025 or 8025 already in use:** set `POSTGRES_PORT`, `MAILPIT_SMTP_PORT` or `MAILPIT_UI_PORT` in `.env`.
