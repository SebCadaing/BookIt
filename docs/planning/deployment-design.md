# Deployment Design

Status: **Proposed (2026-12-14).** No cloud resources are created until Phase 7 is approved. All prices below are **approximate list prices at the time of writing**. Verify them with the [Azure Pricing Calculator](https://azure.microsoft.com/pricing/calculator/) for the chosen region before provisioning. Recommended region: **Southeast Asia (Singapore)**, the closest Azure region to Philippine users.

## 1. Local development environment (cost: $0)

| Component | How it runs | Notes |
|---|---|---|
| PostgreSQL 17 | Docker (`postgres:17-alpine`) via `docker compose` | Volume-backed. Port 5432 |
| Mailpit | Docker (`axllent/mailpit`) | SMTP on 1025, web UI on http://localhost:8025 |
| API | `dotnet run` / `dotnet watch` (.NET 10 SDK) | Kestrel on https://localhost:5001. Dev auto-migrates. Hangfire dashboard at `/hangfire` (dev only) |
| SPA | `npm run dev` (Vite) | http://localhost:5173. Proxies `/api` and `/hangfire` to Kestrel, so it stays same-origin for cookies |
| Turnstile | Cloudflare documented **test keys** (always pass) | No account needed in dev |

Prerequisites: Docker Desktop, .NET 10 SDK (this machine currently has only the .NET 11 RC SDK, so install 10 at implementation time), Node 24 LTS, and optionally the `dotnet-ef` tool.

Configuration: `appsettings.Development.json` holds non-secrets. Secrets go in `dotnet user-secrets` (connection string, SMTP credentials, Turnstile secret). A `.env.example` documents compose variables. **No real secrets are committed.**

### 1.1 Docker compose profiles
| Profile | Services | Use |
|---|---|---|
| default | postgres, mailpit | Day-to-day dev, with API and SPA running natively |
| `full` | + app (built image) | Production-like local run on http://localhost:8080 |
| `e2e` | full + Playwright runner | CI / local E2E |

## 2. Container image strategy
Multi-stage `Dockerfile` at the repo root:
1. `node:24-alpine`: `npm ci` and `npm run build` for `web/` → `dist/`
2. `mcr.microsoft.com/dotnet/sdk:10.0`: restore, test (optional in CI), `dotnet publish -c Release`, copy SPA `dist/` into `wwwroot/`
3. `mcr.microsoft.com/dotnet/aspnet:10.0`: non-root user, `ASPNETCORE_HTTP_PORTS=8080`, healthcheck hitting `/health/live`

Notes: keep ICU/tzdata (don't enable `InvariantGlobalization`), since IANA time-zone lookups need them. The SPA fallback (`MapFallbackToFile("index.html")`) excludes `/api`, `/health` and `/hangfire`. A separate **EF migration bundle** (`efbundle`) is built in CI as an artifact or image tag for the release step.

Registry: **GitHub Container Registry** (free for public images; private storage is included in the GitHub free allowance up to its limits). This avoids Azure Container Registry (Basic is about US$5/month).

## 3. Azure hosting options

The app needs **one always-on instance**, because the Hangfire dispatcher runs in-process.

| Option | Compute | Approx. monthly cost | Pros | Cons |
|---|---|---|---|---|
| **A. Azure Container Apps (Consumption), min replicas = 1, 0.25 vCPU / 0.5 GiB** *(recommended)* | Container | Monthly free grant: 180,000 vCPU-s, 360,000 GiB-s, 2M requests. One replica running 24/7 uses about 657k vCPU-s and 1.3M GiB-s; idle-rate billing applies when quiet. **Estimate: about US$0–10/month.** | Uses the same container as local; HTTPS on `*.azurecontainerapps.io` included; free managed certs for custom domains (non-wildcard); scale-out later | Costs aren't zero once the free grant is used up; needs a Log Analytics workspace (ingestion billed beyond the free allowance, so keep logs lean) |
| B. App Service Linux **B1** | Container or code | **About US$13–18/month** | Simple, Always On, deployment slots on higher tiers only | Fixed cost from day one |
| C. App Service **F1 (Free)** | Code | $0 | Free | **Not suitable**: no Always On (the dispatcher stops when the app idles), 60 CPU-minutes/day quota, no custom domain. Usable only for a throwaway demo of the API |
| D. Container Apps, min replicas = 0, plus a **Container Apps Job** (cron, every 5 min) running the dispatcher | Container | Likely **within the free grant** | Cheapest always-correct option | Cold starts (several seconds) on first web request; needs the dispatcher entry point split out (supported by design §9.2); reminders up to 5 min late |

**Recommendation:** start with **A** for the portfolio deployment. Keep **D** documented as the cost-minimising variant if Option A's bill matters. Decide in Phase 7 after measuring actual usage.

## 4. Database hosting options
| Option | Cost | Limits / caveats |
|---|---|---|
| **Azure Database for PostgreSQL Flexible Server, Burstable B1ms** *(recommended)* | **Free for 12 months** with a new Azure free account (750 h/month B1ms, 32 GB storage, 32 GB backup). **Afterwards about US$15–20/month** (compute + 32 GB storage) | Free offer only for new Azure accounts. The meter counts provisioned storage, so keep it at 32 GB. Allow-list `BTREE_GIST` in `azure.extensions`. Public access with firewall rules, or VNet (VNet integration with Container Apps adds cost/complexity; use firewall + TLS for the MVP) |
| Neon (serverless Postgres) free tier | $0 | Storage/compute caps; compute suspends when idle (cold start); outside Azure (egress latency from Singapore is fine) |
| Supabase free tier | $0 | 500 MB; projects pause after inactivity; outside Azure |

Requirements for any provider: PostgreSQL ≥ 15, the `btree_gist` extension, TLS connections. Hangfire's schema lives in the same database.

## 5. Other services
| Need | Choice | Cost |
|---|---|---|
| Transactional email | **Resend** SMTP (free: 3,000/month, **100/day**, 1 verified domain) or **Brevo** SMTP (free daily quota) | $0, but a verified sending domain is required (see below) |
| Domain name | Optional for app hosting; **required for Resend/Brevo domain verification** | **About US$10–15/year. Paid item, needs approval.** Without a domain, production email works only to the account owner's own address (fine for a demo) |
| Bot protection | Cloudflare Turnstile | Free |
| Secrets | Container Apps secrets / App Service app settings | Included. Azure Key Vault is optional (Standard tier costs fractions of a cent per 10k operations) |
| Logs / monitoring | Container Apps → Log Analytics; Application Insights optional | Azure Monitor includes a free monthly ingestion allowance (verify current amount); keep log volume low (no request body logging) |
| Blob storage | **Not needed in the MVP** (no file uploads) | – |
| SMS | **Deferred** | Semaphore about ₱0.56/SMS; requires approval |

## 6. Environment configuration
| Setting | Dev | Prod |
|---|---|---|
| `ConnectionStrings__Default` | user-secrets | platform secret |
| `Email__Smtp__Host/Port/User/Password`, `Email__From` | Mailpit `localhost:1025`, no auth | Resend `smtp.resend.com:465`, API key as password |
| `Turnstile__SiteKey/SecretKey` | Cloudflare test keys | real keys (secret) |
| `App__PublicBaseUrl` | `http://localhost:5173` | `https://<app host>` (used for links in emails) |
| `Database__ApplyMigrationsOnStartup` | `true` | `false` |
| `Hangfire__DashboardEnabled` | `true` | `false` (or IP allow-list) |
| `ForwardedHeaders__KnownProxies/Networks` | – | ingress ranges |
| `ASPNETCORE_ENVIRONMENT` | Development | Production |

Startup validates options (`ValidateOnStart`) and fails fast on missing required settings.

## 7. Deployment process (GitHub Actions)
1. **CI** (every PR): build, test (unit + Testcontainers integration), web tests, Docker build (no push).
2. **Release** (merge to `main`, manual approval via a GitHub environment):
   1. Build and push image `ghcr.io/<owner>/clinic-booking:<sha>`, plus the migration bundle.
   2. Run the migration bundle against the target database. Credentials come from GitHub environment secrets. Authentication uses OIDC federation to Azure (no long-lived cloud keys).
   3. Deploy the new revision (`az containerapp update --image …`).
   4. Smoke check `/health/ready` and the public clinic page. On failure, shift traffic back to the previous revision (Container Apps keeps revisions).
3. **Rollback:** reactivate the previous revision. Migrations follow expand/contract, so the previous version stays compatible.

Infrastructure as code: a small **Bicep** template (free) for the Container Apps environment, the app and the PostgreSQL server, committed to `infra/` and deployed manually in Phase 7. Nothing is provisioned before approval.

## 8. Cost summary (MVP, recommended path)
| Item | First 12 months | After 12 months |
|---|---|---|
| Container Apps (A) | about US$0–10/mo | about US$0–10/mo |
| PostgreSQL B1ms | $0 (free account) | about US$15–20/mo, or switch to Neon free |
| Log Analytics | $0 within free allowance | same |
| GHCR, GitHub Actions, Turnstile, Resend free | $0 | $0 |
| Domain (optional, needed for real email) | about US$10–15/yr | same |
| **Total** | **about US$0–10/mo (+ domain)** | **about US$15–30/mo**, or about US$0–10 with external free Postgres |

Free-tier limitations to keep in mind: Azure 12-month free services expire; Resend caps at 100 emails/day; Container Apps' grant is per subscription per month; Neon/Supabase free tiers suspend or pause on inactivity.

## 9. Backup, operations and security
- PostgreSQL automated backups (Azure default 7-day retention, included). Point-in-time restore is documented in a runbook.
- TLS everywhere (platform-managed certs). HSTS is set by the app.
- Database firewall restricted to Azure services/Container Apps outbound IPs. Admin access from the developer IP only, temporary.
- Least-privilege DB roles: `app_user` (DML on the application schema) for the app; `migrator` (DDL) for the migration bundle. The `hangfire` schema is owned by `app_user`, so Hangfire.PostgreSql can install and upgrade its own tables.
