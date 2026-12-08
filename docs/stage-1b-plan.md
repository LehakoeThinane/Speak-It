# Stage 1b plan: Foundation (CI hardening and deployment)

Status: **awaiting approval**. Nothing below is built yet.

Goal: make the Stage 1a app ready to deploy to Azure, without deploying it, and close the gaps that
[stage-1a-notes.md](stage-1a-notes.md) handed to 1b. No new product features.

## 1. Decisions to approve

| # | Decision | Recommendation | Why |
| --- | --- | --- | --- |
| D1 | **Container registry** | **Azure Container Registry, Basic** (~US$5/month), one registry shared by staging and prod | The web app pulls with its **managed identity** (AcrPull role), so no registry password or token exists anywhere. Images live in the same region as the app, and one built image is promoted unchanged from staging to prod. GHCR is free, but App Service would need a long-lived personal access token to pull a private image. |
| D2 | **Database network** | **Public access with firewall rules** for the App Service outbound IPs, TLS required. During a deploy, the workflow adds the runner's IP for the migration step and **always removes it afterwards** | VNet integration plus private access is free in itself (the B1 plan supports it; a private DNS zone costs ~US$0.50/month). But GitHub-hosted runners couldn't reach the database to run migrations: that needs a self-hosted runner in the VNet, or running the bundle in Azure Container Instances. That's real extra moving parts for a pre-launch app. Plan: revisit for prod before launch, recorded in an ADR. |
| D3 | **Data-protection keys** (1a's top gap) | Store the keys **in PostgreSQL** (a small `dataprotection` schema owned by the Host). In Azure, **encrypt them at rest with a Key Vault key** | No extra storage account. Sessions and email links survive restarts and redeploys, and every instance shares the keys. |
| D4 | **Telemetry to Application Insights** | The **Azure Monitor OpenTelemetry exporter**, switched on only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set (OTLP stays available) | Keeps the existing OpenTelemetry setup; local and CI runs stay unchanged. |
| D5 | **Real client IP behind Cloudflare and App Service** (1a gap) | App Service **access restrictions** allow only Cloudflare's IP ranges. A small resolver uses `CF-Connecting-IP` only when the hop App Service records (the rightmost `X-Forwarded-For` entry) is a Cloudflare address | The per-IP rate limiter then sees real users, and nobody can bypass Cloudflare or forge their IP. Cloudflare's ranges are a Bicep parameter, with today's list as the default. |
| D6 | **SKUs** | See §4. Staging costs about **US$40/month** while running | Burstable tier for staging, as the kickoff asks. Prod defaults are larger, but nothing is deployed in 1b. |

**New packages (need your approval):**

| Package | Version | Why |
| --- | --- | --- |
| Microsoft.AspNetCore.DataProtection.EntityFrameworkCore | 10.0.15 | D3: store data-protection keys in PostgreSQL |
| Azure.Extensions.AspNetCore.DataProtection.Keys | 1.6.5 | D3: encrypt the keys with a Key Vault key |
| Azure.Identity | 1.21.0 | Managed-identity sign-in to Key Vault (D3) |
| Azure.Monitor.OpenTelemetry.Exporter | 1.10.0 | D4 |

No new npm packages.

## 2. GitHub Actions (all pinned to a commit SHA, with the version in a comment)

Every pin is at least two weeks old.

| Action | Version | SHA |
| --- | --- | --- |
| actions/checkout | v7.0.1 | `3d3c42e5aac5ba805825da76410c181273ba90b1` |
| actions/setup-dotnet | v6.1.0 | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` |
| actions/cache | v6.1.0 | `55cc8345863c7cc4c66a329aec7e433d2d1c52a9` |
| pnpm/action-setup | v6.1.1 | `73e46992e05b19abd31f2f3c20e0e7370d762115` |
| actions/setup-node | v7.1.0 (7.2.0 is only 6 days old) | `949feb2413d6458794dcd2491c4babbbce0c15c1` |
| actions/upload-artifact | v7.0.2 | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` |
| github/codeql-action (init, analyze) | v4.39.4 | `1bd86f2fdb4b86187fa4059f16f31a3202acc9ea` |
| docker/setup-buildx-action | v4.4.1 | `f87e5991a6d7451dcb8d9637bfbc97413f497069` |
| docker/build-push-action | v7.4.0 | `c3c9e263c25d99ce0380d002d59b67737d91b0dc` |
| azure/login | v3.1.0 | `a641126d1b8aa4d1fa005f4f92df94a3a4c4c906` |

The base images (`node:26-alpine`, `dotnet/sdk:10.0`, `dotnet/aspnet:10.0-noble-chiseled-extra`) are pinned by
digest in the production Dockerfile, and Dependabot keeps them current.

## 3. Files

| File | Change |
| --- | --- |
| `.github/workflows/ci.yml` | Pin to SHAs. New jobs: **e2e** (compose up → wait for health → Playwright → upload report and traces on failure), **image** (build the production image, don't push; `docker run` it and check `/`, `/api`, `/health/ready` and the culture/time-zone self-check), **migration-bundles** (`dotnet ef migrations bundle` per module, uploaded as artifacts) |
| `.github/workflows/codeql.yml` | New: C# (manual build) and JavaScript/TypeScript; on PRs, pushes to `main`, and weekly |
| `.github/workflows/deploy.yml` | New: manual only (`workflow_dispatch`, input `environment` = staging or prod), OIDC sign-in, uses GitHub environments (prod requires approval). See §5 |
| `.github/dependabot.yml` | New: weekly; NuGet (`/backend`), npm (`/frontend/web`), GitHub Actions, Docker (Dockerfiles); minor and patch updates grouped per ecosystem |
| `backend/src/Host/EnglishSchool.Api/Dockerfile` | New, production: (1) Node builds Vue; (2) SDK restores via the solution file, so **no hand-written project list**, and publishes with the Vue build in `wwwroot`; (3) runtime `aspnet:10.0-noble-chiseled-extra`, non-root, `ASPNETCORE_HTTP_PORTS=8080` |
| `backend/src/Host/EnglishSchool.Api/Dockerfile.dev` | Removed. Compose uses the production Dockerfile, with the Development environment set in compose. One image definition, so dev and prod can't drift |
| `docker-compose.yml` | Use the production Dockerfile |
| `.dockerignore` | Adjusted for the solution-based restore |
| Host: `Infrastructure/StartupSelfCheck.cs` | New: at startup, checks that culture formatting (fr-FR, ja-JP, ar-EG) and `Africa/Johannesburg` time-zone conversion work, and stops with a clear error if ICU or tzdata is missing. Unit-tested |
| Host: `Infrastructure/DataProtectionSetup.cs` + `DataProtectionKeysDbContext` + migration | New (D3). Application name `EnglishSchool`; keys in schema `dataprotection`; Key Vault key encryption when `DataProtection:KeyVaultKeyUri` is set |
| Host: `Infrastructure/ClientIp.cs` | New (D5): the Cloudflare-aware client-IP resolver, enabled by `ForwardedHeaders:Mode=AppServiceCloudflare`. Integration tests: spoofed `CF-Connecting-IP` is ignored unless the hop is Cloudflare |
| Host: `Infrastructure/Telemetry.cs` | Azure Monitor exporter when the connection string is set (D4) |
| Host: `appsettings.Production.json` | New, no secrets: migrate-on-startup off, seed off, forwarded-header mode |
| `backend/tests/...` | Unit tests for the self-check and IP resolver; integration tests for data-protection key persistence (a token issued before a host restart is still valid after it) |
| `infra/main.bicep` | New, per environment: App Service plan + web app (container, system-assigned identity, health path `/health/ready`, HTTPS only, TLS 1.2+, FTP off, always-on in prod, access restrictions to Cloudflare), PostgreSQL Flexible Server + database, Key Vault (RBAC, purge protection in prod) + the DP key, Log Analytics + Application Insights, role assignments (Key Vault Secrets User and Crypto User for the web app, AcrPull on the registry). Outputs: web app URL, database host |
| `infra/shared.bicep` | New: the Container Registry (D1), deployed once |
| `infra/modules/*.bicep` | appService, postgres, keyVault, monitoring, roleAssignments |
| `infra/parameters/staging.bicepparam`, `prod.bicepparam` | New |
| `infra/README.md` | New: deploy with the Azure CLI (incl. `what-if`), first-time secret seeding, the federated credential for GitHub, **Cloudflare DNS, proxy and cache rules** (proxy the whole hostname; cache only `/assets/*`; Full (strict) TLS) |
| `docs/deploy.md` | New: every GitHub variable, secret and environment the deploy needs, and the one-time Azure setup |
| `docs/adr/0011-azure-container-registry.md`, `0012-database-network-access.md`, `0013-data-protection-keys-in-postgres.md`, `0014-client-ip-behind-cloudflare.md` | New |
| `README.md` | Branch-protection section updated with the new required checks; link to `infra/` and `docs/deploy.md` |
| `docs/stage-1b-notes.md` | New, at the end |

## 4. Azure resources (region **South Africa North**)

| Resource | Staging | Prod default | Notes |
| --- | --- | --- | --- |
| Resource group | `rg-englishschool-staging` | `rg-englishschool-prod` | Plus `rg-englishschool-shared` for the registry |
| App Service plan (Linux) | **B1** (~$13/mo) | **P0v3** (~$60/mo) | P0v3 has more memory, always-on, and deployment slots later |
| Web app for containers | 1 instance | 1 instance | System-assigned identity; health check `/health/ready`; HTTPS only; minimum TLS 1.2 |
| PostgreSQL Flexible Server 17 | **Burstable B1ms**, 32 GB, backups 7 days (~$17/mo) | **General Purpose D2ds_v5**, 64 GB, backups 35 days (~$140/mo) | Point-in-time restore is always on; no high availability in v1; geo-redundant backup off (data stays in South Africa) |
| Key Vault | Standard | Standard, purge protection | RBAC; holds the DB connection string, SMTP password, and the DP key |
| Log Analytics | 30 days, 0.5 GB/day cap | 90 days | |
| Application Insights | Workspace-based | Workspace-based | OpenTelemetry target |
| Container Registry (shared) | **Basic** (~$5/mo) | same | |

Approximate staging total: **US$40/month** while it exists. Nothing is created in 1b except by `what-if`, which
creates nothing.

## 5. Deploy workflow and its secrets

1. Sign in to Azure with **OpenID Connect** (a federated credential on an Entra app registration, one per GitHub environment). **No client secret.**
2. Build the image once, push it to ACR as `englishschool-api:<git sha>`.
3. Migrations:
   - get the connection string from Key Vault;
   - add the runner's IP to the database firewall;
   - run each module's migration bundle;
   - **always** remove the firewall rule afterwards.
4. Point the web app at the new image, wait for `/health/ready`, and smoke-test `GET /api/v1/me` → 401.
5. The `prod` GitHub environment requires approval by a reviewer, which you set in GitHub.

**GitHub secrets: none.** Everything is either public by design or read from Key Vault at run time.

| GitHub **variables** | Scope |
| --- | --- |
| `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | Repository |
| `AZURE_CLIENT_ID`, `AZURE_RESOURCE_GROUP`, `WEBAPP_NAME`, `POSTGRES_SERVER`, `KEY_VAULT_NAME`, `APP_URL` | Per environment (`staging`, `prod`) |
| `ACR_NAME` | Repository |

**Key Vault secrets** (set once by a person; documented, never in the repository):
- `ConnectionStrings--Database`;
- `Email--SmtpPassword` and the email provider's settings (Resend or Brevo; chosen later);
- the PostgreSQL admin password, generated during the first deploy and kept in Key Vault.

## 6. Order of work (each step: build, tests, commit to `dev`, PR, CI green)

1. **Production Dockerfile and startup self-check.** Compose switches to it; remove `Dockerfile.dev`. Check locally with `docker run`.
2. **Data-protection keys in PostgreSQL** (D3, local part), and a restart-survival integration test.
3. **Client-IP resolver** (D5) and the production appsettings, with tests.
4. **CI hardening:** pin SHAs; e2e, image and migration-bundle jobs; Dependabot; CodeQL; README branch-protection notes.
5. **Bicep** (shared + per environment), Key Vault encryption of DP keys and the Azure Monitor exporter wired by config; run **`az deployment group what-if`** for staging. That needs the resource group to exist; **I'll ask before creating it** (an empty group costs nothing).
6. **Deploy workflow** (manual only) and `docs/deploy.md`.
7. **ADRs 0011–0014**, `infra/README.md`, `docs/stage-1b-notes.md`, definition-of-done check.

## 7. Risks and questions

- **What-if needs a resource group.** Creating `rg-englishschool-staging` is a real (free) change in your
  subscription. I'll ask first; otherwise I document the exact commands.
- **Email provider for prod** (Resend or Brevo) is still open. 1b wires SMTP settings through Key Vault, so the
  choice can wait.
- **Prod database tier** is the biggest cost (~$140/month). It's a parameter; nothing is deployed in 1b.
- **Chiselled images have no shell**, so there's no Docker `HEALTHCHECK` with curl. App Service's health check covers
  production, and CI checks the running container from outside.
- **CodeQL on C#** builds the solution itself, which adds about 3 minutes to each PR.
