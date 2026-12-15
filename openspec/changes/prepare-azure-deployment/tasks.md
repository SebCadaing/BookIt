# Tasks

## 1. Production runtime behaviour

- [ ] 1.1 Write failing tests: Production startup fails on a missing SMTP, database, Turnstile or base-URL setting, with key names only in the error; implement `ValidateOnStart` options for every settings class
- [ ] 1.2 Write failing tests: Production doesn't migrate on startup and `/health/ready` is 503 with pending migrations; `/hangfire` and `/openapi` return 404 in Production; implement the environment switches
- [ ] 1.3 Write failing tests for forwarded headers (trusted proxy IP used for rate-limit partitioning, untrusted header ignored); configure `ForwardedHeadersOptions` from settings
- [ ] 1.4 Harden the Dockerfile (non-root user, healthcheck, ICU kept); verify with `docker run` that the container user isn't root and the health check passes

## 2. Release tooling

- [ ] 2.1 Build the EF migration bundle in CI as an artifact; verify it applies to a fresh Postgres container in a CI step
- [ ] 2.2 Add the `gitleaks` secret scan to CI; verify it fails on a deliberate fake secret in a throwaway branch
- [ ] 2.3 Write `infra/main.bicep` (Container Apps environment and app, PostgreSQL Flexible Server B1ms with the `azure.extensions` parameter, Log Analytics with a daily cap); verify with `az bicep build` (local, no deployment)
- [ ] 2.4 Write `.github/workflows/release.yml` (manual approval environment, OIDC login, push to GHCR, run migrations, deploy, health check, rollback on failure); verify the YAML lints and that the deployment steps are gated behind the environment approval

## 3. Documentation and approval

- [ ] 3.1 Write `docs/runbook.md` (database role bootstrap SQL, first deploy, rollback, restore from backup, free-offer expiry reminder); verify each command against the Bicep outputs
- [ ] 3.2 Re-verify current prices with the Azure Pricing Calculator for Southeast Asia and update deployment-design §3, §4 and §8
- [ ] 3.3 Present the final resource list and cost estimate to the user and obtain explicit approval before any Azure provisioning; record the decision in deployment-design.md

## Workflow follow-up

- After approval: run the first deployment following the runbook and record the outcome.
