# Phase 03 infrastructure and startup

Implemented 2026-12-09. Compose configuration and local SQL/gateway tests pass. **Docker engine execution is unavailable on the audited host**: image build/pull, actual container health, packet/credential isolation, mounted document permissions and persistence across container restart remain unverified. No containers were started successfully and no deployment is claimed. This is the explicit Docker-unavailable exception in the Phase 03 request, not evidence that container acceptance checks passed.

## Prerequisites and environment

Use Docker Desktop with a running Linux-container engine and Docker Compose (tested CLI 5.5.1). Three SQL instances are configured with 2048 MB each; allocate sufficient Docker memory/disk for those plus application/build overhead (plan at least 8 GiB, then measure). The previous host resource sample had only 2.39 GiB free RAM. Docker supplies .NET SDK 10.0.405/runtime 10.0.16 and Node 24 during image builds. Native verification additionally uses that SDK, Node 24, Python 3 and SQL Server/LocalDB; use `. ./tools/Use-LocalDotNet.ps1` to select the optional ignored SDK. Environment generation uses PowerShell 7.

From the repository root:

```powershell
./tools/Initialize-Environment.ps1
docker compose config --quiet
python tools/verify_compose.py
docker compose up --build --detach
docker compose ps --all
```

The initializer creates an ignored `.env` with six distinct random migration/runtime passwords and local settings; values are never displayed or overwritten. If `.env` already exists, preserve it and edit deliberately. `.env.example` contains documented placeholders only. Do not copy its placeholder passwords unchanged into a runnable deployment. For manually supplied values, avoid characters requiring connection-string/Compose escaping; the generator uses safe random alphanumerics. Never paste `.env` or expanded `docker compose config` output into Git/issues/chat; `--quiet` and verify_compose.py do not display expanded secrets.

Every completed development phase must commit and push its validated changes under the user's standing authorization. Private settings, documents, backups and generated dependencies remain excluded from Git and build context.

## Services and ownership

| Container | Logical database / function | Network membership / storage |
| --- | --- | --- |
| identity-db | IdentityDb | identity-db-network; identity-data |
| admission-db | AdmissionDb | admission-db-network; admission-data |
| ranking-db | RankingDb | ranking-db-network; ranking-data |
| identity-api | IdentityDb only | services-network + identity-db-network |
| admission-api | AdmissionDb only | services-network + admission-db-network; candidate-documents at /var/lib/eduapply/documents |
| ranking-api | RankingDb only | services-network + ranking-db-network |
| identity/admission/ranking-migrate | Owning schema/login initialization only; exit after completion | Only its own database network; admin credential absent from runtime API |
| api-gateway | YARP, public prefix routing and readiness aggregation | frontend-network + services-network; no database network |
| frontend | Built React app served by Nginx; same-origin API proxy | frontend-network only; no document/database volume |

There are eight long-running service definitions and three one-shot migration jobs. SQL ports are not published by default. Each SQL server sees only its owning API/job on its private network. Target APIs never use the legacy combined database. The source MVC application is retained as a separate native regression host, not included in this target stack or connected to its databases.

The frontend network uses 172.30.0.0/24 (gateway .2, Nginx .3); services-network uses 172.30.1.0/24 (gateway .2). Dynamic services are allocated from 172.30.1.128/25 so they cannot take the reserved trusted proxy address. Database/service networks are internal. If these ranges overlap your environment, change IPAM/static addresses and matching Forwarding known proxies together, then rerun configuration and routing checks. No other proxy/network is implicitly trusted.

## Available URLs after a successful startup

| URL | Behavior |
| --- | --- |
| http://localhost:8080/ | React through Nginx |
| http://localhost:8080/api/catalog/campaigns | Preserved explicitly labeled demo catalog through Nginx → YARP → Admission |
| http://localhost:8080/api/v1/admission/campaigns?page=1&pageSize=20 | Paginated versioned demo read through the same chain |
| http://localhost:8081/health/live | Gateway process liveness |
| http://localhost:8081/health/ready | Configured gateway plus all three owning API readiness checks |
| http://localhost:8080/swagger/index.html | Development gateway Swagger UI with three service documents |
| http://localhost:8080/docs/identity/openapi.json | Development Identity OpenAPI; substitute admission/ranking for the other owners |

Host publications bind to 127.0.0.1. Change FRONTEND_PORT/GATEWAY_PORT and GATEWAY_ALLOWED_HOSTS in local configuration if necessary. The user's browser uses same-origin `/api/...` relative URLs; internal names such as admission-api are used only inside Nginx/YARP, never as browser API addresses. Native Vite proxies `/api`, `/docs` and `/swagger` to localhost:5210, also through YARP.

Public routes include POST auth actions under `/api/v1/identity/{login,register,refresh,logout}` and equivalent `/api/auth/...` aliases, safe GET catalog reads, and compatibility process health. These auth operations are reserved routes; their server workflows remain Phase 04 and currently return 404. Candidate `/api/v1/admission/me/...`, commission `/api/v1/admission/reviews/...`, Admission administration, Identity account/commission management and Ranking operations use explicit owner prefixes. Protected catch-all routes currently return 401 even when an arbitrary bearer header is supplied. Phase 04 must replace this fail-closed boundary with verified JWT/role/ownership integration in both gateway and services.

`/internal/*` is never proxied publicly; Nginx and YARP reject it. No broad unrestricted API or internal catch-all exists. Internal authenticated REST producer endpoints remain later work.

## EF migrations and database credentials

Baselines are generated EF Core migrations in each owning DAL, not manual SQL schema scripts:

| Owner | Initial migration | Baseline scope |
| --- | --- | --- |
| Identity | 20261209150255_InitialBaseline | Existing Identity user/role/claim/login/token tables; explicit lengths and Restrict delete behavior |
| Admission | 20261209150302_InitialBaseline | CandidateAdmissionProfile; unique IdentitySubjectId, bounded names, UTC CreatedUtc |
| Ranking | 20261209150308_InitialBaseline | Empty owned domain baseline and EF history; no invented score/run data before Phases 08–09 |

The demo catalog is still an explicitly labeled in-memory read; it was not silently converted to fake persisted admissions. New catalog/workflow/formula/run entities arrive through domain-specific migrations in later phases. No scores exist in the baseline, so decimal precision is applied when actual score fields are introduced. The legacy InitialCreate and its source database remain unchanged; no implicit import or seed is performed.

Normal API startup does not migrate. Compose starts each owner's SQL health check, then its migration job (`--migrate`), then its API, gateway, and frontend. Each migration job uses only its owning admin connection, takes an exclusive SQL session application lock in master covering database creation/migrations/login setup, and applies EF MigrateAsync. EF's own migration lock/history also remains active. Startup connection retries are bounded to five attempts with two-second delays; SQL connection retry settings are bounded too. HTTP writes are not retried automatically.

After schema migration, the job creates a distinct owning SQL login/user if missing, grants runtime data-reader/data-writer roles and denies writes to EF migration history. Principal creation is parameterized/quoted administrative C# bootstrap, not a replacement SQL schema initialization script. Runtime APIs have no SA/migration connection or schema permission. Existing passwords are not overwritten automatically; an incorrect supplied credential fails the job and blocks API startup. Credential rotation needs an explicit managed operation.

Readiness requires a configured reachable owning database **and no pending migrations**. Missing configuration/schema or a failed migration is not healthy. Gateway readiness checks its configured upstreams, not just its process. Container health probes invoke the application's bounded `--health-check` mode; no curl dependency is required in .NET images. Jobs disable inherited runtime health checks and do not restart endlessly. APIs/SQL/gateway/frontend use unless-stopped restart policies.

After a future schema change, rebuild and rerun the owning job before restarting the API:

```powershell
docker compose build identity-api identity-migrate
docker compose run --rm identity-migrate
docker compose up --detach identity-api
```

Substitute admission/ranking as appropriate. Do not scale multiple migration jobs as a routine deployment strategy. The native SQL concurrency test verified two simultaneous owner initializers serialize, apply one migration, and preserve a row on replay. LocalDB verification used Windows authentication; container SQL-auth login provisioning/permissions still need actual Docker verification.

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
