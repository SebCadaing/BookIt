# Proposal

## Why

The MVP should run in a production-like environment for the portfolio. The release process has to be repeatable, safe for the database, free of committed secrets, and clear about cost. **No Azure resource is created until the user explicitly approves the final plan and cost estimate.**

## What Changes

- Production runtime behaviour: fail-fast configuration validation, no automatic migrations, Hangfire dashboard off, forwarded-headers handling behind the platform ingress, non-root container.
- Migration bundle built in CI and run as an explicit release step.
- Image published to GitHub Container Registry; a release workflow with a manual approval gate and OIDC federation to Azure.
- Bicep templates for Azure Container Apps (Consumption, 1 replica), Azure Database for PostgreSQL Flexible Server B1ms with `btree_gist` allowed, and Log Analytics. Reviewed, not deployed until approved.
- A deployment runbook and a re-verified cost estimate.

## Capabilities

### New Capabilities
- `deployment`: How the application behaves and is operated as a production deployment: configuration, schema migration, health, ingress and secrets.

### Modified Capabilities
<!-- none -->

## Impact

- New: `infra/` (Bicep), `.github/workflows/release.yml`, `docs/runbook.md`.
- Updated: `deployment-design.md` with verified prices and the final option choice.
- **Costs** (pending approval): about US$0–10/month for Container Apps plus a database that's free for 12 months on a new Azure account (then about US$15–20/month); an optional domain for about US$10–15/year.
