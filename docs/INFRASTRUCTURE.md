# EduApply infrastructure and startup

## Phase 09 ranking stores, migrations and SQL leases

Admission migration 20261210143725_RankingSourceSnapshots adds its immutable source table. Ranking migration 20261210143730_RankingExecution adds seven owned lifecycle/evidence tables, same-run composite FKs, immutable history guards, canonical decimal(18,4) scores and a unique filtered publication index. Existing data/migrations remain intact. Explicit EF initialization remains the only schema setup path; do not apply Down/delete snapshots/volumes for normal restart. Stage 1 storage is untouched.

Initialize-RankingSecurity.ps1 adds only Ranking's named Snapshots caller and Admission's admission.ranking.snapshot recipient hash/scope/pin. Base setup invokes it; native helpers map the correct Admission TLS origin, and Compose already loads the owner env files. No topology or exposed database port change exists. Ranking execution/publication holds a **SQL session-owned campaign lock** on its own database connection, with zero lock wait; all supported replicas must use the same RankingDb. Completion/publication each transact locally. A next lease holder marks interrupted Pending/Running rows Failed; inability to reach SQL can delay that recovery. No cross-database lock/transaction or automatic source POST retry exists. Preserve all three SQL stores and private document/key volumes in coordinated backup/retention operations.

[Ranking operations/API/stage restrictions](architecture/ranking-algorithm.md) specify safe replay and frozen history. Native restart evidence is distinct from still-unavailable Docker/Nginx/SQL-auth/network/volume runtime acceptance. FirstStageOnly-v1 protects published reserved places until an audited multi-stage occupancy workflow exists.

## Phase 08 configuration migration and scoped scoring

Admission's additive fifth migration, 20261210140031_ScoreStrategyConfiguration, adds strategy/policy versions and nullable entrance metadata/FK, permits optional components and replaces the two-key SQL allowlist with structural constraints. Existing definition contents/class assignments/submissions remain unchanged; invalid old maxima are surfaced by the engine, never silently rewritten. Create a corrected new version/new campaign for frozen assignments. Do not apply Down after using new options without a reviewed backup/forward-repair plan. No Ranking result schema is created here.

Run `./tools/Initialize-ScoringSecurity.ps1` with affected hosts stopped for an existing private setup; base security initialization invokes it too. It adds only Admission's dedicated Ranking caller and Ranking's recipient hash/scope/public TLS pin, preserving old material and ACLs. Compose already loads these owner files; no topology change or public internal route is added. Native helpers rewrite the new Ranking client to 7203. Real stateless scoring works even while Ranking SQL readiness is absent; run/publication will require its database in Phase 09. Contract/limits: [score-strategy.md](architecture/score-strategy.md). Docker engine unavailability still blocks container/Nginx/SQL-auth/network/volume runtime acceptance.

Phase 07 adds 20261210131238_CommissionReviews and a private Ranking → Admission eligibility credential. Run Initialize-Security.ps1 for fresh/current setup or Initialize-ReviewSecurity.ps1 with affected services stopped for an existing setup. The helper adds only the new scope/client/hash/pin, preserves signing/session/provisioning material and ACLs, checks idempotent matching configuration and rejects custom/partial client settings without overwriting them. Native HTTPS verification uses real review/ranking time boundaries; no production clock override exists. [COMMISSION_REVIEWS.md](COMMISSION_REVIEWS.md) defines runtime/auth/file limits. Container/runtime evidence remains separate.

Phase 06 private file implementation uses the existing Admission candidate-documents volume and Documents__RootPath. Native security helper configures .local/security/candidate-documents under its restricted parent ACL. Atomic GUID object writes, SQL metadata, hash-checked retrieval and an hourly age-delayed orphan reconciler are described in [CANDIDATE_APPLICATIONS.md](CANDIDATE_APPLICATIONS.md). The image already prepares APP_UID directory ownership; no new container runtime proof is inferred. Coordinate SQL/content backups and establish the eventual retention/scan policy before production use. Native Admission restart persistence is separately recorded in progress.

Implemented Phase 03, updated through Phase 05 (2026-12-10). Compose configuration and local SQL/gateway tests pass. **Docker engine execution is unavailable on the audited host**: image build/pull, actual container health, packet/credential isolation, mounted document permissions and persistence across container restart remain unverified. No containers were started successfully and no deployment is claimed. This is the explicit Docker-unavailable exception in the Phase 03 request, not evidence that container acceptance checks passed.

## Phase 05 configuration schema and native verification

Admission adds 20261210083057_AdmissionConfiguration after its profile baseline: nine configuration/audit tables with retained references, checks, composite keys, rowVersion and immutable formula-family versions. Apply with the owning --migrate job; never replace the original Stage 1 migration/database. No reference data is silently seeded. Operational public endpoints return empty data until an administrator configures and activates a campaign.

After a validated build and private security setup, `python -u tools/verify_phase5.py` migrates the three owned development databases and verifies actual TLS/YARP admin APIs, public visibility, frozen class changes, formula versioning and OpenAPI. It creates or reuses a synthetic local smoke administrator with a random password kept only in the ACL-protected ignored security directory; no credentials are printed. Synthetic development configuration remains as persistence evidence. The harness stops only its own processes. Docker/Nginx/SQL-auth/container volume/network checks remain unverified. Exact contracts/limits are in [ADMISSION_ADMINISTRATION.md](ADMISSION_ADMINISTRATION.md).

## Prerequisites and environment

Use Docker Desktop with a running Linux-container engine and Docker Compose (tested CLI 5.5.1). Three SQL instances are configured with 2048 MB each; allocate sufficient Docker memory/disk for those plus application/build overhead (plan at least 8 GiB, then measure). The previous host resource sample had only 2.39 GiB free RAM. Docker supplies .NET SDK 10.0.405/runtime 10.0.16 and Node 24 during image builds. Native verification additionally uses that SDK, Node 24, Python 3 and SQL Server/LocalDB; use `. ./tools/Use-LocalDotNet.ps1` to select the optional ignored SDK. Environment generation uses PowerShell 7.

From the repository root:

```powershell
./tools/Initialize-Environment.ps1
./tools/Initialize-Security.ps1
docker compose config --quiet
python tools/verify_compose.py
docker compose up --build --detach
docker compose ps --all
```

The initializer creates an ignored `.env` with six distinct random migration/runtime passwords and local settings; values are never displayed or overwritten. If `.env` already exists, preserve it and edit deliberately. `.env.example` contains documented placeholders only. Do not copy its placeholder passwords unchanged into a runnable deployment. For manually supplied values, avoid characters requiring connection-string/Compose escaping; the generator uses safe random alphanumerics. Never paste `.env` or expanded `docker compose config` output into Git/issues/chat; `--quiet` and verify_compose.py do not display expanded secrets.

Phase 04 additionally creates ignored per-owner RSA/public-key, scoped credential and TLS configuration through Initialize-Security.ps1. Read [authentication/security operations](AUTHENTICATION.md) before changing these files. Identity alone receives its signing key; recipients hold scoped credential hashes. This helper preserves existing material, applies Windows ACLs and does not display secrets. Replace development certificates/configuration for production; the Production override includes migration jobs and disables development seeding there.

Every completed development phase must commit and push its validated changes under the user's standing authorization. Private settings, documents, backups and generated dependencies remain excluded from Git and build context.

## Services and ownership

| Container | Logical database / function | Network membership / storage |
| --- | --- | --- |
| identity-db | IdentityDb | identity-db-network; identity-data |
| admission-db | AdmissionDb | admission-db-network; admission-data |
| ranking-db | RankingDb | ranking-db-network; ranking-data |
| identity-api | IdentityDb only | services-network + identity-db-network; owner TLS mount and identity-keys |
| admission-api | AdmissionDb only | services-network + admission-db-network; candidate-documents at /var/lib/eduapply/documents |
| ranking-api | RankingDb only | services-network + ranking-db-network |
| identity/admission/ranking-migrate | Owning schema/login initialization only; exit after completion | Only its own database network; admin credential absent from runtime API |
| api-gateway | YARP, public prefix routing and readiness aggregation | frontend-network + services-network; no database network |
| frontend | Built React app served by Nginx; same-origin API proxy | frontend-network only; no document/database volume |

Five persistent named volumes now include identity-keys for encrypted antiforgery/reset keys; it is mounted only in Identity. Per-owner TLS material is mounted read-only. Nginx verifies gateway HTTPS; gateway verifies owner TLS; business REST and session checks use scoped authenticated HTTPS. Docker execution/mount permissions remain unverified.

There are eight long-running service definitions and three one-shot migration jobs. SQL ports are not published by default. Each SQL server sees only its owning API/job on its private network. Target APIs never use the legacy combined database. The source MVC application is retained as a separate native regression host, not included in this target stack or connected to its databases.

The frontend network uses 172.30.0.0/24 (gateway .2, Nginx .3); services-network uses 172.30.1.0/24 (gateway .2). Dynamic services are allocated from 172.30.1.128/25 so they cannot take the reserved trusted proxy address. Database/service networks are internal. If these ranges overlap your environment, change IPAM/static addresses and matching Forwarding known proxies together, then rerun configuration and routing checks. No other proxy/network is implicitly trusted.

## Available URLs after a successful startup

| URL | Behavior |
| --- | --- |
| https://localhost:8443/ | React through Nginx |
| https://localhost:8443/api/catalog/campaigns | Preserved explicitly labeled demo catalog through Nginx → YARP → Admission |
| https://localhost:8443/api/v1/admission/campaigns?page=1&pageSize=20 | Phase 05 SQL-backed active campaign/date page; empty until configuration is activated |
| http://localhost:8081/health/live | Gateway process liveness |
| http://localhost:8081/health/ready | Configured gateway plus all three owning API readiness checks |
| https://localhost:8443/swagger/index.html | Development gateway Swagger UI with three service documents |
| https://localhost:8443/docs/identity/openapi.json | Development Identity OpenAPI; substitute admission/ranking for the other owners |

The frontend HTTP port 8080 redirects to local HTTPS 8443, except its health endpoint. Generated certificates are self-signed; deliberate browser trust of the specific public certificate is a development step. Gateway 8081 HTTP remains for diagnostics/public demo reads; sensitive routes reject HTTP.

Host publications bind to 127.0.0.1. Change FRONTEND_PORT/GATEWAY_PORT and GATEWAY_ALLOWED_HOSTS in local configuration if necessary. The user's browser uses same-origin `/api/...` relative URLs; internal names such as admission-api are used only inside Nginx/YARP, never as browser API addresses. Native Vite proxies `/api`, `/docs` and `/swagger` to localhost:5210, also through YARP.

Public auth routes and administrator account endpoints now operate through Identity; [AUTHENTICATION.md](AUTHENTICATION.md) lists request/response/security contracts. Gateway protected routes validate RS256 issuer/audience/signature/expiry and live account/session status; owner APIs/BLL enforce their own role/scope permissions. Public catalog reads and compatibility health aliases remain. Other candidate/commission/administrative admission/ranking workflows remain future phases.

`/internal/*` is never proxied publicly; Nginx/YARP reject it. Direct Admission profile provisioning and Identity lookup/session-status endpoints additionally require their specific internal credentials/scopes, even inside Docker networks. No broad unrestricted API or internal catch-all exists.

## EF migrations and database credentials

Baselines are generated EF Core migrations in each owning DAL, not manual SQL schema scripts:

| Owner | Initial migration | Baseline scope |
| --- | --- | --- |
| Identity | 20261209150255_InitialBaseline | Existing Identity user/role/claim/login/token tables; explicit lengths and Restrict delete behavior |
| Admission | 20261209150302_InitialBaseline | CandidateAdmissionProfile; unique IdentitySubjectId, bounded names, UTC CreatedUtc |
| Ranking | 20261209150308_InitialBaseline | Empty owned domain baseline and EF history; no invented score/run data before Phases 08–09 |

Phase 04 adds `20261210064558_IdentityAuthentication` after Identity InitialBaseline: account state/version, basic profiles, hashed refresh families, authentication audit and unique normalized emails. Inspect duplicate email/role/profile conflicts before importing any nonempty source. Owner --migrate now also initializes canonical Identity roles and optional Development-only env accounts. No public admin bootstrap or implicit legacy import exists.

The demo catalog is still an explicitly labeled in-memory read; it was not silently converted to fake persisted admissions. New catalog/workflow/formula/run entities arrive through domain-specific migrations in later phases. No scores exist in the baseline, so decimal precision is applied when actual score fields are introduced. The legacy InitialCreate and its source database remain unchanged; no implicit import or seed is performed.

Normal API startup does not migrate. Compose starts each owner's SQL health check, then its migration job (`--migrate`), then its API, gateway, and frontend. Each migration job uses only its owning admin connection, takes an exclusive SQL session application lock in master covering database creation/migrations/login setup, and applies EF MigrateAsync. Identity then performs idempotent data-only role initialization. EF's own migration lock/history also remains active. Startup connection retries are bounded to five attempts with two-second delays; SQL connection retry settings are bounded too. HTTP writes are not retried automatically.

After schema migration, the job creates a distinct owning SQL login/user if missing, grants runtime data-reader/data-writer roles and denies writes to EF migration history. Principal creation is parameterized/quoted administrative C# bootstrap, not a replacement SQL schema initialization script. Runtime APIs have no SA/migration connection or schema permission. Existing passwords are not overwritten automatically; an incorrect supplied credential fails the job and blocks API startup. Credential rotation needs an explicit managed operation.

Readiness requires a configured reachable owning database **and no pending migrations**. Missing configuration/schema or a failed migration is not healthy. Gateway readiness checks its configured upstreams, not just its process. Container health probes invoke the application's bounded `--health-check` mode; no curl dependency is required in .NET images. Jobs disable inherited runtime health checks and do not restart endlessly. APIs/SQL/gateway/frontend use unless-stopped restart policies.

After a future schema change, rebuild and rerun the owning job before restarting the API:

```powershell
docker compose build identity-api identity-migrate
docker compose run --rm identity-migrate
docker compose up --detach identity-api
```

Substitute admission/ranking as appropriate. Do not scale multiple migration jobs as a routine deployment strategy. The native SQL concurrency test verified two simultaneous owner initializers serialize, apply all current owned migrations, and preserve a row on replay. LocalDB verification used Windows authentication; container SQL-auth login provisioning/permissions still need actual Docker verification.

Design-time commands (from the root with the required SDK):

```powershell
dotnet ef migrations list --no-connect --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API
dotnet ef migrations has-pending-model-changes --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API
```

Use the corresponding Identity/Ranking project paths for other owners. Factories default to the owner's logical database name for nonconnecting generation; set EDUAPPLY_IDENTITY_CONNECTION / EDUAPPLY_ADMISSION_CONNECTION / EDUAPPLY_RANKING_CONNECTION privately for deliberate design-time connection operations. Never point them at the legacy combined database for a target migration. Compose uses its explicit runtime and Migration configuration instead of factory defaults.

## Diagnostics, SSMS and safe shutdown

```powershell
docker compose ps --all
docker compose logs --tail 100 identity-migrate admission-migrate ranking-migrate
docker compose logs --tail 100 api-gateway identity-api admission-api ranking-api
docker compose logs --tail 100 frontend
docker compose stop
# Remove containers/networks while retaining named volumes:
docker compose down
```

Do not use `down --volumes`/`down -v`, delete named volumes, or recreate a database as routine troubleshooting. Normal restart/down/up should retain all four volumes; this must still be verified on a working Docker engine. Keep candidate files private and never mount their volume into Nginx. Admission's image prepares that directory for its non-root application UID; actual mounted write permissions are unverified until containers run.

Optional local SSMS access:

```powershell
docker compose -f docker-compose.yml -f docker-compose.ssms.yml up --build --detach
```

Connect to localhost,14331 / 14332 / 14333 for Identity / Admission / Ranking. Use the relevant local generated credential without publishing it; runtime usernames are eduapply_identity / eduapply_admission / eduapply_ranking. Never enable this override on a public interface. If the override was used, include the same -f arguments for subsequent Compose operations.

Development exposes Swagger/OpenAPI. The production override sets Production, removes documentation through environment-specific app configuration and requires an appropriate SQL production edition setting:

```powershell
docker compose -f docker-compose.yml -f docker-compose.production.yml config --quiet
```

Base image manifest digests were resolved from MCR/Docker Hub and pinned on 2026-12-09; this proves registry metadata availability, not image build/runtime/platform verification. Production needs deployment-managed unique secrets, current patch review, external HTTPS termination and configured allowed hosts/proxy trust. If TLS terminates before Nginx, configure that trusted ingress or terminate TLS in Nginx so forwarded scheme remains HTTPS; development HTTP defaults do not trust arbitrary client-provided scheme headers. Developer SQL edition is for development only. This is infrastructure preparation, not a production-security/authentication acceptance claim. Request bodies are limited to 10 MiB in Nginx/Kestrel; Nginx uses 5-second connect/35-second read/send limits and YARP a 30-second activity timeout. Forwarded-for/proto is processed only from known proxies (one hop); correlation IDs propagate. No body/token/document contents are logged intentionally.

## Troubleshooting and outstanding runtime checklist

- Missing dockerDesktopLinuxEngine pipe: start/repair the Linux Docker engine and verify `docker info`; Compose syntax success does not resolve this environment blocker.
- SQL unhealthy: check available Docker memory/disk, image architecture, SQL logs, EULA/edition and privately configured password policy. Do not print credentials or reset a persisted volume/password automatically.
- Migration job fails: inspect its exit code/type log, credential/owner mapping and SQL compatibility. Jobs log failure type rather than secrets; the API waits for successful completion. Do not bypass the job to claim readiness.
- Gateway 503: verify API readiness and migration jobs. Gateway 401 on a reserved business route is the intentional Phase 04 authentication gate; an arbitrary bearer token will not unlock it.
- Port/subnet overlap: update local ports or all matching IPAM/trust settings together. Revalidate base and SSMS/production overrides.
- Run `python tools/verify_compose.py` for secret-safe topology checks. The executable local regression tool is `python tools/verify_phase2.py`; it now exercises the frontend through YARP as well as original Stage 1 behavior.

On a working Linux engine, still run image builds/startup; inspect all eight long-running health states and three job exit codes; verify own-SQL credentials and peer/gateway SQL denial; check real Swagger/catalog routing and forwarded headers/body limits; write a synthetic candidate file/profile, perform normal database/API container restarts and confirm the same row/file survives; verify runtime credentials cannot alter schema/history and non-root private-volume access works. Remove only the synthetic fixtures you created. Record results before claiming container isolation/persistence or production readiness. No such checks are marked passed in this phase's current evidence.

## Native Phase 04 authentication verification

Run `./tools/Initialize-Security.ps1`, select the SDK, build, then `python -u tools/verify_phase4.py`. The harness applies IdentityDb/AdmissionDb/RankingDb migrations through owner jobs, starts real HTTPS services/gateway, verifies Candidate provisioning/login/permissions, restarts Identity and verifies persistent encrypted keys/session refresh/logout. Synthetic accounts remain in those development databases as persistence evidence. Stage 1 is untouched. Native HTTPS ports are Identity 7211, Admission 7201, Ranking 7203, gateway 7210. The native environment helper loads only the selected owner's private settings; full instructions are in AUTHENTICATION.md.

Native TLS/LocalDB success does not establish Nginx/containers/non-root bind permissions/SQL-auth/network isolation or container restart persistence. The Docker engine remains unavailable. Default password-reset delivery is disabled; real SMTP is unconfigured and unverified. Do not claim production readiness from a configuration-only Production override.

## Phase 14 container verification

Phase 14 replaces the historical engine-unavailable finding above for the isolated development project `eduapply-phase14`. Docker Desktop started eight healthy long-running containers and exited all three EF migration jobs successfully. The Phase 14 image pins were resolved to available manifests. .NET SDK 10.0.405 and runtime 10.0.16 were preserved. The frontend needed a local `FRONTEND_PORT=8470` because port 8080 was occupied. HTTPS stayed at `https://localhost:8443` and gateway readiness at `http://127.0.0.1:8081/health/ready`.

Use `python tools/verify_phase14_sql.py` for runtime owner-network, migration, effective permissions and SQL metadata checks. The controlled restart preserved the demo Candidate login, application version and registration, published result and attachment bytes across the eight long-running services. Production ingress, backups, SMTP, certificate rotation and edition configuration remain deployment-specific. See the [Phase 14 test report](qa/TEST_REPORT.md).
