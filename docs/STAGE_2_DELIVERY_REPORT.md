# EduApply Stage 2 delivery report

Delivery verification date is 2026-12-16 (Europe/Sofia). The submission deadline is 2026-12-18. The GitHub repository is [Dimitar-Iliev-ops/EduApply](https://github.com/Dimitar-Iliev-ops/EduApply).

## Delivered system

Identity owns accounts, canonical roles, token issuance and active sessions. Admission owns campaign and class management, versioned formula configuration, candidate profiles, applications, academic results, preferences, private files and Commission review. Ranking owns scoring, class-priority comparison, allocation, immutable execution evidence and publication. Nginx serves the Bulgarian React frontend and forwards same-origin API requests to YARP. Each business service has separate API/BLL/DAL projects. Infrastructure starts owner SQL, migration jobs and API hosts using private networks and persistent volumes.

| Database | Application tables | Applied EF migrations | Primary ownership |
| --- | ---: | ---: | --- |
| IdentityDb | 10 | 2 | Accounts, roles, profiles, refresh tokens and audit |
| AdmissionDb | 18 | 6 | Configuration, application evidence, reviews and source snapshots |
| RankingDb | 7 | 2 | Runs, frozen inputs, per-class scores, results and execution logs |

Each count excludes the EF migration history table. SQL tests checked primary keys, foreign keys, unique indexes, decimal scales, row versions and owner-only networks. Runtime principals cannot create tables or write migration history. [Database design and diagrams](chapter-2.md) · [SQL verification](qa/TEST_REPORT.md).

Four concrete strategies run through `IScoreCalculationStrategy`, keyed by strategy name and version through `ScoreStrategyResolver`. `ScoreCalculationService` calculates every preview and ranking score from structured formula definitions. Ranking uses candidate-proposing deferred acceptance with per-class ordered holders and capacity. The strict project comparator checks score, Mathematics, Bulgarian Language, class grade and immutable registration number. Execution and publication are separately authorized and transactional. [Scoring contract](architecture/score-strategy.md) · [Ranking contract](architecture/ranking-algorithm.md).

## Frontend route inventory

| Audience | Main routes |
| --- | --- |
| Public | `/`, `/campaigns`, `/campaigns/:id`, `/programs`, `/login`, `/register`, `/forgot-password`, `/reset-password`, access-denial and fallback pages |
| Candidate | Under `/candidate`: dashboard at the index or `/dashboard`, `/profile`, `/applications`, `/applications/:id`, `/applications/:id/edit` and `/results` |
| Commission | Under `/commission`: dashboard at the index, `/applications`, `/applications/:id`, `/review`, `/history` and `/profile` |
| Administrator | Under `/admin`: dashboard at the index. The resources `/campaigns`, `/stages`, `/schools`, `/programs`, `/classes`, `/subjects` and `/formulas` each have list, `/new`, `/:id` and `/:id/edit` pages. Other routes include `/applications`, `/applications/:id`, `/users`, `/users/:id`, `/commissions`, `/commissions/new`, `/rankings`, `/rankings/history`, `/rankings/results`, `/rankings/:id`, `/audit` and `/profile`. |

Route parameters, component entry points and role guards are defined in the [router](../src/frontend/src/routes/app-routes.tsx). Commission and Administrator workspaces have distinct privileges and Candidate routes show owned evidence.

## Documentation inventory

- Bulgarian [Chapter 2](chapter-2.md), [DOCX](exports/chapter-2.docx) and [PDF](exports/chapter-2.pdf) cover architecture, all database owners, three UML use-case diagrams, scoring, ranking, security, interface and tests.
- Editable Mermaid and PlantUML sources are in `docs/diagrams`. The [diagram index](diagrams/README.md) lists the system, Docker and data ownership diagrams, ER diagrams, three UML use-case sources, ranking process, Strategy class diagram and application state and submission diagrams. It links each PNG export. Section 2.8 uses fictional application screenshots.
- The Bulgarian [consultation guide](CONSULTATION_GUIDE_BG.md) includes a demonstration and an unsent supervisor message draft.
- The [README](../README.md) is the setup entry point. The [requirements index](REQUIREMENTS_TRACEABILITY.md) records all 115 original requirement IDs. The [QA report](qa/TEST_REPORT.md), [security review](qa/SECURITY_REVIEW.md) and [visual review](qa/VISUAL_REVIEW.md) preserve Phase 14 evidence.

## Startup and URLs

Run with fresh environment initialization or an existing compatible local setup.

```powershell
./tools/Initialize-Environment.ps1
./tools/Initialize-Security.ps1
docker compose config --quiet
docker compose up --build --detach
docker compose ps --all
```

| Surface | Address |
| --- | --- |
| Docker frontend | [https://localhost:8443/](https://localhost:8443/) |
| Docker gateway readiness | [http://127.0.0.1:8081/health/ready](http://127.0.0.1:8081/health/ready) |
| Development Swagger | [https://localhost:8443/swagger/index.html](https://localhost:8443/swagger/index.html) |
| Native frontend | [https://localhost:5174/](https://localhost:5174/) |
| Native HTTPS gateway | [https://localhost:7210/](https://localhost:7210/) |

For native development, dot-source `./tools/Use-AuthenticationEnvironment.ps1 -Service identity`, `admission`, `ranking` or `gateway` in the corresponding separate shell. Run `dotnet run --no-launch-profile --project <path> -- --migrate` once for each business owner, then start the services without `-- --migrate`. Start the gateway after the three services. The project paths are `src/services/Identity/EduApply.Identity.API`, `src/services/Admission/EduApply.Admission.API`, `src/services/Ranking/EduApply.Ranking.API` and `src/gateway/EduApply.Gateway`. The HTTPS dev frontend uses `$env:EDUAPPLY_FRONTEND_HTTPS='1'` and `npm --prefix src/frontend run dev`. [Development TLS, local accounts, migrations and seed](INFRASTRUCTURE.md).

For the optional Compose demo, use the same project selector for all operations. Run the Identity provisioning job after supplying Development account values privately to the current shell. On an already running stack the one-off job reuses the owner's existing database.

```powershell
$env:DevelopmentAccounts__Administrator__Email = Read-Host 'Local development administrator email'
$env:DevelopmentAccounts__Administrator__Password = Read-Host 'Local development administrator password' -MaskInput
docker compose -p eduapply-phase14 run --rm --no-deps -e DevelopmentAccounts__Administrator__Email -e DevelopmentAccounts__Administrator__Password identity-migrate
@{email=$env:DevelopmentAccounts__Administrator__Email; password=$env:DevelopmentAccounts__Administrator__Password} |
  ConvertTo-Json | Set-Content -Encoding utf8NoBOM .local/security/phase14-compose-admin.json
Remove-Item Env:DevelopmentAccounts__Administrator__Email,Env:DevelopmentAccounts__Administrator__Password
```

Create the private JSON only after the migration job succeeds. The existing security initializer manages the `.local/security` directory. Run the seed command from the [README](../README.md#optional-development-data).

## Phase 15 verification

| Executed command | Outcome |
| --- | --- |
| `dotnet build EduApply.sln -c Release -v quiet` | Exit 0, zero warnings and errors. The command included dependency restore. SDK 10.0.405. |
| `dotnet test EduApply.sln -c Release --no-build --no-restore --logger 'console;verbosity=normal'` | 156 passed and one failed initially. The test for unavailable upstreams received HTTP 200 from the running native hosts where it expected 503. SQL used isolated LocalDB test databases through `EDUAPPLY_TEST_SQL_SERVER`. |
| `dotnet test tests/EduApply.Integration.Tests -c Release --no-build --no-restore --filter FullyQualifiedName~AllHostsStartAndDistinguishLivenessFromReadiness -v quiet` | Exit 0, 1 passed. Test-process only YARP destination overrides pointed to unused loopback port 9. Combined backend result is 157 distinct checks passed, 0 skipped. |
| `npm --prefix src/frontend run typecheck`, `npm --prefix src/frontend run lint`, `npm --prefix src/frontend test`, `npm --prefix src/frontend run build` | Exit 0 for each. 24 tests across seven files and a complete Vite production build. |
| `npm --prefix src/frontend run e2e` | Exit 0. Six foundational Chromium tests passed. |
| `npm --prefix src/frontend run e2e` with `EDUAPPLY_FRONTEND_HTTPS=1` and `EDUAPPLY_FRONTEND_E2E_INTEGRATION=1` | Exit 0. A live Candidate, Commission and Administrator journey passed in 5.1 minutes. |
| `npm --prefix src/frontend run e2e -- --grep 'commission returns'` with `EDUAPPLY_FRONTEND_HTTPS=1` and `EDUAPPLY_FRONTEND_E2E_COMMISSION=1` | Exit 0. Submission, return with a mandatory comment, correction, resubmission and approval passed in 2.4 minutes. |
| `docker compose -p eduapply-phase14 config --quiet`, `docker compose -p eduapply-phase14 up -d --wait --wait-timeout 120`, `python tools/verify_phase14_sql.py` | Exit 0. Reused the isolated stack on HTTP frontend port 8470 and HTTPS port 8443. Eight services healthy and three migration jobs exited 0. SQL metadata, runtime restrictions and network checks passed. |

The opt-in seed, controlled restart with byte-identical private attachment, and expanded visual/security evidence were verified in Phase 14. They are reported separately from the fresh runs. [Phase 14 test report](qa/TEST_REPORT.md).

Word export uses a 19-page A4 layout as rendered by LibreOffice. The final PDF was opened and rendered page by page and checked for all nine numbered sections, 16 figures, four tables, page numbering and HTTPS links. Editable diagrams were rendered locally with Mermaid CLI or PlantUML, with readable source retained. `python tools/verify_documentation.py` validated 35 Markdown files and all 115 requirement IDs.

## Limitations and submission checklist

- [x] Preserve Stage 1 and use the new Stage 2 service boundaries.
- [x] Verify mandatory first-stage Candidate, Commission and Administrator workflows.
- [x] Provide Bulgarian Chapter 2, editable diagrams, exports and the consultation guide.
- [x] Record test outcomes, including the readiness rerun, and map all baseline requirements.
- [x] Exclude credentials, environment files, private candidate materials, dependency folders and database files from the delivery.
- [ ] Arrange the supervisor consultation and submit the academic package through the school's required channel.

The ranking policy is project-specific. `FirstStageOnly-v1` protects published places by refusing later-stage execution and new runs after publication. Enrollment, notifications and carry-over remain goals for future implementation. Production SMTP, certificate rotation, production backup and data retention, and any Stage 1 source-user import require separate operational work.

## Git history

The Phase 15 delivery was based on `0a2cea0`, the Phase 14 verified baseline. Relevant previous implementation commits include `72f2539` (container pins), `6a20b07` (SQL and ranking checks), `31e41e1` (live Chromium workflow) and `a8b1c29` (demo persistence). Final Phase 15 commit references appear in [implementation progress](IMPLEMENTATION_PROGRESS.md).

On 2026-12-18 the complete stabilized Stage 2 implementation at `81d5cd5` was fast-forwarded into GitHub's [main branch](https://github.com/Dimitar-Iliev-ops/EduApply/tree/main). The website was rebuilt and started from `main`, and the startup, browser and SQL checks are recorded in [implementation progress](IMPLEMENTATION_PROGRESS.md#stage-2-main-branch-delivery-and-startup-verification-2026-12-18).
