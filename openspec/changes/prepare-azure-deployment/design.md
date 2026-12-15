# Design

## Context

Hosting options, costs and environment settings are in deployment-design.md. The Dockerfile and compose `full` profile already exist from add-clinic-dashboard.

## Goals / Non-Goals

**Goals:**
- A reviewed, ready-to-run release path. Running it against Azure needs the user's explicit approval of resources and cost.

**Non-Goals:**
- Custom domain and production email domain (paid; separate approval).
- Multi-region, autoscaling, VNet integration.

## Decisions

- **Option A (Container Apps, Consumption, min 1 / max 1 replica, 0.25 vCPU / 0.5 GiB)** with option D (scale-to-zero + Container Apps Job dispatcher) kept documented. A single replica keeps Hangfire and the rate-limit state simple.
- **Database:** Flexible Server B1ms, 32 GB, PostgreSQL 17, `azure.extensions = BTREE_GIST`, public access with firewall rules for Container Apps outbound IPs, TLS required. Roles `migrator` and `app_user` created by a bootstrap SQL script in the runbook.
- **CI/CD:** GitHub OIDC → Azure federated credential (no stored cloud secrets). The release workflow: build and push the `ghcr.io` image tagged with the commit SHA → run the `efbundle` against the database → `az containerapp update` → health check → revision rollback on failure.
- **Secret scanning:** `gitleaks` (MIT) action in CI.
- **Options validation:** `services.AddOptions<T>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()` for every settings class; the error message lists keys only.

## Risks / Trade-offs

- [The Azure free account's 12-month database offer expires] → Calendar reminder in the runbook; Neon free tier as the migration path (connection string change only).
- [Log Analytics ingestion beyond the free allowance] → Info-level logs only; no request bodies; a daily cap set on the workspace.
