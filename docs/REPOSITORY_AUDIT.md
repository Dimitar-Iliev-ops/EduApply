# EduApply repository audit — Phase 01

Phase 09 delta (2026-12-10): real immutable Admission source snapshots and RankingDb runs/candidate/class/score/result/log persistence, applicant-proposing deferred acceptance, shared deterministic comparator, SQL execution leases, replay-validated atomic publication, actual statistics/history and owned published outcomes now exist. [ranking-algorithm.md](architecture/ranking-algorithm.md) and progress supersede the corresponding historical gaps. FirstStageOnly-v1 explicitly blocks later stages/reruns after publication; no enrollment/carry-over delivery is claimed. Stage 1/frontend/dependencies remain unchanged; role React/Chapter 2 and Docker runtime remain later work.

Phase 08 delta (2026-12-10): four pure Ranking BLL strategies, DI resolver/calculator, authoritative configuration validation and real Admin/Candidate/Commission previews now exist, with an additive Admission migration and separate scoped typed HTTPS client. Exact classes, formulas, numeric/optional semantics and API boundaries are in [score-strategy.md](architecture/score-strategy.md). The current SQL-enabled suite passes 111 tests; progress records fresh commands and real native verification. Existing Stage 1/frontend/dependencies remain unchanged. Historical original gaps below are superseded only for implemented scoring; ranking execution/persisted results/publication, role UI and final Chapter 2 remain missing.

Phase 07 delta (2026-12-10): ApplicationReviews/migration, CommissionMember-only global submitted-campaign scope, frozen-submission details/files, exclusive claimed decisions, real return/correction/resubmission/approval integration, scoped SQL queue/dashboard and authenticated approved eligibility now exist. [COMMISSION_REVIEWS.md](COMMISSION_REVIEWS.md), ADR-017 and progress supersede the corresponding original review gaps. Eligibility is live preflight, not a ranking snapshot/algorithm. Existing Stage 1 and frontend remain preserved.

Phase 06 delta (2026-12-10): real Admission candidate profile/application/results/preferences/private-document/history/submission APIs and additive six-table migration now exist. [CANDIDATE_APPLICATIONS.md](CANDIDATE_APPLICATIONS.md), ADR-016 and progress supersede the original candidate gap statuses. Candidate backend SQL/HTTP/files/concurrency checks are separate from upcoming staff review, scoring/ranking, React and final Chapter 2; Stage 1 remains preserved.

Phase 05 delta (2026-12-10): real Admission-owned configuration entities/migration, administrator CRUD/lifecycle, versioned formula definitions, time-window validation, public SQL catalog and audit/concurrency now exist. [ADMISSION_ADMINISTRATION.md](ADMISSION_ADMINISTRATION.md) and [progress](IMPLEMENTATION_PROGRESS.md) supersede corresponding original gap statuses. Candidate/review/scoring/ranking/UI workflows remain later work; original Stage 1 is preserved.

Current implementation delta, 2026-12-10: Phase 04 now implements SQL-backed Identity/auth/admin accounts, Admission profile provisioning/recovery, cross-service JWT/live-session checks and scoped HTTPS. Native Kestrel/YARP/SQL restart persistence is verified. Original Phase 01 findings below remain historical; [AUTHENTICATION.md](AUTHENTICATION.md), [progress](IMPLEMENTATION_PROGRESS.md) and current traceability describe delivered scope. No Stage 1 account import/cookie cutover occurred. Docker/Nginx/SQL-auth/volume and SMTP execution remain unverified.


Audit date: 2026-12-09, Europe/Sofia. Starting revision: `54e7afb`, branch `microservices-starter`, clean working tree. Scope: inspection, verification and planning, not architecture implementation. Stage 1 remains successfully completed. No separate teacher rubric was supplied; the requirement source is the user-provided Phase 00/01 instructions and the preserved academic documentation.

## Executive assessment

EduApply is a working Stage 1 MVC/Identity/SQL Server skeleton plus a working public React/API demonstration. It is not yet a multi-service admission platform. Reuse its campaign read path, model constraints, explicit EF initialization, secure cookie defaults, working role gates, Bulgarian academic research and recognizable green/teal identity. Application/review/scoring/ranking workflows must be implemented, not merely connected to existing endpoints: those endpoints do not exist yet.

Restores, builds, TypeScript checks, migration consistency, actual SQL reads, Stage 1 HTTPS/Identity smoke checks and API/Vite proxy checks passed. No xUnit/Vitest/Playwright suites exist. Docker is installed but its daemon is unavailable, and Compose configuration is absent. Runtime upgrade metadata is verified; an upgraded application is not claimed to have been built or deployed. [REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md) classifies every supplied requirement.

## Solution, references and dependencies

| Project | Direct project/package references | Actual responsibility | Disposition |
| --- | --- | --- | --- |
| EduApply.Web | Services; Identity.UI and EF.Design 8.0.31 | MVC/Razor, cookie Identity, DI/initialization and role-gated placeholders | Keep as legacy regression host until replacements pass |
| EduApply.Services | Data, Models | ICampaignService/CampaignService asynchronous list/details queries | Port behavior into Admission BLL; persistence execution into DAL |
| EduApply.Data | Identity.EntityFrameworkCore, EF.SqlServer 8.0.31 | Combined Identity/domain context, entities/configuration, migration and seed | Preserve original; extract owned models into new service DALs |
| EduApply.Models | None | Six records in PageModels.cs | Reuse contract intent; split each type into a separate file |
| EduApply.Catalog.Api | None | Minimal API demo catalog/health | Fold public catalog into Admission; preserve compatibility until frontend switches |
| EduApply.Applications.Api | None | Health only | Replace with Admission API once verified |
| EduApply.Ranking.Api | None | Health only | Reuse name/health concept; introduce its BLL/DAL without claiming algorithm reuse |

`Directory.Build.props` sets net8.0, nullable, implicit usings and warnings as errors for all seven projects. `global.json` selects SDK 8.0.425/latestPatch. `.config/dotnet-tools.json` pins dotnet-ef 8.0.31. Web has no direct Data ProjectReference but accesses its types transitively for startup/Identity. No circular references were found; the graph is not the mandated per-service API → BLL → DAL graph. Controllers perform no EF queries; CampaignService performs them today. There is no generic repository, shared HTTP client layer, OpenAPI setup, JWT setup or gateway.

| Frontend dependency | Manifest | Lockfile resolution |
| --- | --- | --- |
| react / react-dom | ^19.3.1 | 19.3.1 / 19.3.1 |
| typescript | ~6.0.0 | 6.0.3 |
| vite | ^8.3.6 | 8.3.8 |
| @vitejs/plugin-react | ^6.1.2 | 6.3.0 |
| @types/node | ^24.19.2 | 24.19.2 |
| @types/react / @types/react-dom | ^19.3.0 | 19.3.0 / 19.3.0 |

Package manager: npm, existing package-lock.json. Only dev/build/preview scripts exist. Required routing, design-system, query, form, validation, drag/drop, chart and test dependencies are absent. TypeScript has unused-code/fallthrough checks but no explicit strict setting; React StrictMode is enabled and is a different feature. Configured checks and an additional `--strict` diagnostic passed without changing configuration. Installed Node v24.20.0 meets the resolved Vite/plugin engine requirement (^20.19.0 or >=22.12.0). No lockfile changed during npm ci.

## Controllers and endpoint inventory

| Current path / method | Authorization | Behavior verified or inspected |
| --- | --- | --- |
| GET `/`, `/Home/Index` | Public | Campaign list via database; `/` HTTP 200 verified |
| GET `/Campaigns/Details/{id}` | Public | Campaign/classes/formula labels/stage dates via database; ID 1 HTTP 200 and unknown ID HTTP 404 verified |
| GET `/Applications`, `/Preferences`, `/Enrollment` | Applicant | Placeholder views; anonymous redirect and appropriate role access verified |
| GET `/Documents` | Committee or Administrator | Placeholder review view; access rules verified |
| GET `/Ranking` | Applicant, Committee or Administrator | Placeholder result view; access rules verified |
| GET `/Administration` | Administrator | Placeholder administration view; role denials verified |
| GET `/Home/Error` | Public | Error view; source inspected, not independently requested |
| Identity UI `/Identity/Account/Register`, `/Login`, POST `/Logout` | Standard Identity UI | Registration page renders; login/role access/cookie flags verified; logout without antiforgery returns 400 |
| GET `/api/catalog/health` (5201) | Public | Process health, HTTP 200; no SQL dependency |
| GET `/api/catalog/campaigns` (5201) | Public | One in-memory IsDemo campaign, two programs, HTTP 200 |
| GET `/api/applications/health` (5202) | Public | Process health only, HTTP 200 |
| GET `/api/ranking/health` (5203) | Public | Process health only, HTTP 200 |

MVC conventional routing also permits equivalent controller/action URLs; these are not additional business operations. Identity UI comes from the package, not scaffolded project account page models. There are no application/document/preference CRUD APIs, review actions, ranking commands, publication endpoints or admin CRUD. No request/response validation or ownership tests can be credited for absent write operations. MVC outputs use view models rather than exposing EF entities; Catalog uses internal records in Program.cs, and health responses are anonymous objects.

## Data model, configuration and security

`AdmissionDbContext : IdentityDbContext<ApplicationUser>` includes twelve domain DbSets and the seven standard Identity tables. `AdmissionEntities.cs` groups all entities, Roles and three enums. `AdmissionConfiguration.cs` groups ten entity configurations. The source migration creates 19 tables and 26 indexes. `InitialCreate` (20261103133256) plus its designer and model snapshot are the only migration set; the migration is applied in the inspected database and model consistency passes.

Useful existing constraints: one campaign per SchoolYear, unique stage number/class name per campaign, one Applicant per user, one Application per applicant/campaign, distinct preference priority/class per application, distinct exam subject per application, composite campaign FKs for preference/ranking, application rowversion, positive capacity/priority, 0–100 exam points, valid stage ordering, nonnegative coefficients with positive sum and decimal precision. Delete behavior is Restrict throughout. These constraints do not implement deadlines, contiguous preference ordering, ownership, approval transitions, capacity allocation or immutable snapshots. No School, Program or ExamSubject entity exists; a class name is currently used where the React demo calls a program a name/capacity pair.

Stored Application status is a string; Document/Enrollment enums use default numeric conversion. Preserve explicit enum meanings during import. Existing precision is exam(5,2), weights(6,2), ranking score(10,2); this is not yet an approved end-to-end rounding policy. Stage dates are named UTC but MVC details display UTC directly, not Europe/Sofia. Registration numbers, grade components, formula versions, review history, document versions, RankingRun and publication records are missing.

Database settings are supplied outside Git through Web User Secrets or environment variables. Normal startup does not migrate or seed. `--initialize-database` is explicit and Development-only; seed is opt-in, transactional and avoids resetting existing passwords. Production initialization is refused. No schema-changing initialization or seed was invoked by this audit.

Read-only inspection of **this machine's** EduApplyStage1 (LocalDB 17.0.4025.3) found:

| Data group | Counts |
| --- | --- |
| Identity | 3 users, 3 roles, 3 user-role memberships |
| Catalog/profile | 1 applicant, 1 campaign, 1 stage, 2 classes, 1 formula |
| Workflows | 0 applications, preferences, exam results, documents, ranking results, enrollments and notifications |
| Migration history | 20261103133256_InitialCreate, EF version 8.0.31 |

Roles are Administrator, Applicant and Committee. Do not generalize these counts to another deployment or use them to justify deleting any database. Only counts, role names and migration metadata were inspected; no personal records or secret values were printed. SQL connection auto-started the existing stopped LocalDB instance; it was not reconfigured or stopped afterward.

Identity uses unique emails, password length 12, 5-attempt/10-minute lockout, HttpOnly/Secure/SameSite=Lax cookies, 30-minute sliding expiry and global MVC antiforgery. RequireConfirmedAccount is false; no email sender exists. Public registration has no project override assigning Candidate/Applicant or creating Applicant. Only development seeding supplies the legacy candidate profile/roles. No JWT, refresh tokens, service authentication, ownership business logic or API ProblemDetails policy exists. Web's AllowedHosts is localhost/127.0.0.1; starter APIs use `*` and local HTTP. These defaults are not deployed security acceptance.

Ignore rules cover .env, node_modules, bin/obj, local logs and frontend dist. A non-writing `git check-ignore` probe found **.env.local and candidate-documents/a.pdf are not ignored**. No such sensitive files were created or found tracked. Phase 03 must add explicit environment-variant/private-upload/backup exclusions before creating them. No .gitignore change is needed for this documentation-only audit.

## Frontend inventory and visual debt

React has one page, no React Router, and two components: App and local ServiceStatus. `api.ts` has Campaign/ServiceName and getJson<T>; its generic cast does not validate network data. Vite proxies `/api/catalog`, `/api/applications`, `/api/ranking` to ports 5201–5203. Each proxy and the expected payload were exercised. `App.tsx` provides catalog loading/unavailable/retry/empty states, process-status text and explicitly labeled future modules. Preserve these truthful states and timeout/cancellation behavior when moving to TanStack Query and runtime schemas.

Preserve EduApply text branding, Bulgarian page language, green/teal accents (#1c624f/#276c58), neutral background (#f4f7f6), clean panels, system typography and visible focus. MVC has matching teal/navy cues. Redesign information hierarchy, role shells, real tables/forms and dashboards as functional pages, not decorative mockups. There are no candidate, commission or administrator React pages yet.

Static accessibility review: semantic landmarks/headings, nav label, live regions, visible focus, native retry button and text status cues are useful. No skip link or reduced-motion convention exists; no form/dialog/table pattern exists to establish accessibility. MVC navigation shows applicant module links to other signed-in roles even though endpoints deny access. Identity UI is not localized into Bulgarian. Campaign UTC dates conflict with the required display timezone. Generic HTTP errors lack Bulgarian ProblemDetails feedback. The demo has a <=42rem single-column breakpoint and wrapping nav/lists; actual browser/zoom/screen-reader/360–1440px behavior was **not visually verified**. These are inspection findings and test gaps, not fabricated visual failures or an accessibility certification.

### Target route and page inventory (planned, none implemented here)

Every route uses Bulgarian presentation and explicit server permissions. Relative IDs below are opaque authorized identifiers, not permission grants. List/create/edit routes may share reusable pages but must support each listed action.

| Role | Target route(s) | Purpose / authoritative APIs | Phase |
| --- | --- | --- | --- |
| Public | `/`, `/campaigns`, `/campaigns/:campaignId` | Campaigns, schools/programs/classes, formulas and periods; Admission public reads | 10 |
| Public/account | `/login`, `/register`, `/access-denied`, `*` | Login, Candidate registration, permission/not-found states; Identity | 10 |
| Candidate | `/candidate`, `/candidate/profile` | Real status dashboard and account-linked profile; Identity plus Admission summaries | 11 |
| Candidate | `/candidate/applications`, `/candidate/applications/new` | Own applications/campaign selection, create draft; Admission | 11 |
| Candidate | `/candidate/applications/:applicationId` | Status, completion, review comments and history; Admission | 11 |
| Candidate | `/candidate/applications/:applicationId/data`, `/exams`, `/documents`, `/preferences`, `/submit` appended to the application base | Personal data, results, uploads, keyboard/dnd reorder, review/confirmation and submit/resubmit; Admission | 11 |
| Candidate | `/candidate/results`, `/candidate/results/:stageId` | Own published outcomes and historical published runs; Ranking | 11 |
| CommissionMember | `/commission`, `/commission/applications` | Real review counts, submitted queue/filter/pagination; Admission | 12 |
| CommissionMember | `/commission/applications/:applicationId`, `/commission/applications/:applicationId/documents/:documentId` | Review data/document versions, history, approve or return dialog with reason; Admission | 12 |
| Administrator | `/admin` | Real API-backed campaign/review/ranking statistics; each owner | 13 |
| Administrator | `/admin/campaigns`, `/admin/campaigns/new`, `/admin/campaigns/:campaignId/edit` | Campaign CRUD; Admission | 13 |
| Administrator | `/admin/campaigns/:campaignId/stages`, `/new`, `/:stageId/edit` appended to that stages base | Stage/period CRUD; Admission | 13 |
| Administrator | `/admin/schools`, `/new`, `/:schoolId/edit` appended to schools base | School CRUD; Admission | 13 |
| Administrator | `/admin/programs`, `/new`, `/:programId/edit` appended to programs base | Program CRUD; Admission | 13 |
| Administrator | `/admin/classes`, `/new`, `/:classId/edit` appended to classes base | Classes, capacity and formula assignment; Admission | 13 |
| Administrator | `/admin/exam-subjects`, `/new`, `/:subjectId/edit` appended to exam-subjects base | Subject CRUD/ranges; Admission | 13 |
| Administrator | `/admin/formulas`, `/new`, `/:formulaId/edit` appended to formulas base | Declarative strategy/parameter/version editor; Admission supported schema | 13 |
| Administrator | `/admin/commission-members`, `/new`, `/:userId/edit` appended to commission-members base | Provision/update/disable commission accounts; Identity | 13 |
| Administrator | `/admin/rankings`, `/admin/rankings/:runId`, `/admin/rankings/:runId/publication` | Execute, inspect snapshot/results/failure/history, separately confirm publication; Ranking | 13 |
| Candidate, conditional legacy extension | `/candidate/enrollments`, `/candidate/notifications` | Retained academic goals; not current Stage 2 delivered behavior; see ADR-011 | Decide before Phase 09 |

Logout is an action, not an inert page. Returned-application editing reuses application sections and resubmit; missing/expired windows need explicit states. Private document viewers call authorized binary endpoints and never expose storage paths. Admin delete/disable actions use accessible confirmations from the relevant page. No optional password-reset/email-verification page should imply delivery without an actual sender and security contract.

Missing shared pieces: role navigation/shell, route guards, API client/error parser, query hooks, auth/session handling, design tokens, labeled field/error summary, date/decimal formatting, accessible table/pagination/filters, modal/confirmation, toast, status badge, skeleton/empty/error panel, private upload/viewer, application stepper, preference reorder controls, formula editor and ranking history. Real API counters/chart alternatives must replace invented data; Recharts is conditional on a useful chart.

## Baseline verification ledger

All results below were newly obtained on 2026-12-09. Commands ran from the repository root unless noted. Child exit codes were captured explicitly where PowerShell continued after a failed command.

### Backend and migration checks

| Exact command | Result |
| --- | --- |
| `dotnet restore EduApply.sln` | Exit 0; all projects up to date |
| `dotnet tool restore` | Exit 0; dotnet-ef 8.0.31 restored |
| `dotnet build EduApply.sln --no-restore` | Exit 0; seven projects, 0 warnings, 0 errors |
| `dotnet test EduApply.sln --no-build --no-restore --verbosity normal` | Exit 0; VSTest target/build only; **no test projects or executed tests** |
| `dotnet list EduApply.sln package --include-transitive --vulnerable` | Exit 0; no vulnerable packages reported by configured sources; does not establish runtime support/security certification |
| `dotnet ef migrations list --no-build --no-connect --project src/EduApply.Data --startup-project src/EduApply.Web` | Exit 0; InitialCreate found; expected warning that applied status cannot be known without connection |
| `dotnet ef migrations has-pending-model-changes --no-build --project src/EduApply.Data --startup-project src/EduApply.Web` | Exit 0; no pending model changes |
| `dotnet ef migrations list --no-build --project src/EduApply.Data --startup-project src/EduApply.Web` | Exit 0 against existing LocalDB; InitialCreate applied |
| `SqlLocalDB info MSSQLLocalDB` | Exit 0; version 17.0.4025.3, initially stopped |
| `sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -l 5 -W -Q "SET NOCOUNT ON; SELECT name,state_desc FROM sys.databases WHERE name LIKE N'EduApply%';"` | Exit 0; EduApplyStage1 ONLINE |

EF checks used a process-local `ConnectionStrings__DefaultConnection` for Windows-authenticated LocalDB/EduApplyStage1, not a printed secret. Read-only SQL counts used `sqlcmd -S '(localdb)\MSSQLLocalDB' -d EduApplyStage1 -E -b -l 5 -W -Q <query>` with COUNT_BIG over the table groups listed above plus MigrationId/ProductVersion, role names and SERVERPROPERTY('ProductVersion'). No migrations were applied by the audit.

### Frontend checks

| Exact command | Result |
| --- | --- |
| `npm --prefix frontend ci` | Exit 0; 25 packages added, 26 audited, 0 reported vulnerabilities |
| `npm --prefix frontend run build` | Exit 0; TypeScript build and Vite 8.3.8 production bundle, 17 modules |
| `node frontend/node_modules/typescript/bin/tsc -b frontend/tsconfig.json --pretty false` | Exit 0; configured TypeScript check |
| `node frontend/node_modules/typescript/bin/tsc -p frontend/tsconfig.app.json --strict --pretty false` | Exit 0; additional strict diagnostic; configurations unchanged |
| `npm --prefix frontend run` | Exit 0; only dev/build/preview; no frontend test suite/script to execute |

### Runtime and existing smoke tests

An inline Python subprocess harness launched only audit-owned hidden processes: compiled Web/Catalog/Applications/Ranking DLLs through `dotnet <absolute DLL path> --urls <origin>` from their project directories, and `node <repo>/frontend/node_modules/vite/bin/vite.js --host 127.0.0.1` from frontend. Origins: https://localhost:7143 and http://127.0.0.1:5201/5202/5203; Vite 5173. ASPNETCORE_ENVIRONMENT/DOTNET_ENVIRONMENT were Development; the Web connection was explicitly the existing Windows-authenticated LocalDB. Local HTTPS certificate validation was bypassed only for localhost by the existing smoke tool/harness. No certificate trust setting changed.

| Command/check | Result |
| --- | --- |
| GET Web `/`, all three direct API health endpoints and Vite `/` | HTTP 200 |
| GET Vite `/api/catalog/health`, `/api/applications/health`, `/api/ranking/health` | HTTP 200 and expected status payload |
| GET Vite `/api/catalog/campaigns` | HTTP 200; one IsDemo campaign/two programs |
| `python tools/verify_stage1.py` with Web running | Exit 0; every existing check passed: campaign reads/404, anonymous redirects, registration page, all three logins and role allow/deny paths, secure cookie flags and logout antiforgery |

The existing test consumes its local fixture credentials without printing them. No public registration, initialization, seed or application write was executed. Identity sign-in may update framework authentication bookkeeping. All five audit processes were stopped in a finally block. Ignored logs are under `.local/phase01-audit/`; they are not delivery artifacts or committed evidence containing credentials.

### Docker and environment checks

| Command/check | Result / classification |
| --- | --- |
| `docker compose version` | Exit 0; v5.5.1 |
| `docker compose config --quiet` | Exit 1: no configuration file provided; **missing repository implementation** |
| `docker info --format '{{.ServerVersion}}'` | Exit 1: dockerDesktopLinuxEngine pipe unavailable; **environment blocker** |
| `dotnet --info`, `node --version`, `npm --version` | Windows x64; SDKs 8.0.425/10.0.401; selected 8.0.425; runtimes 8.0.31/10.0.12; Node 24.20.0/npm 11.19.0 |
| Read-only CIM/PSDrive resource check | 15.81 GiB physical RAM; 2.39 GiB free and 32.01 GiB free on C: at sampling; not guaranteed available for Docker |

Container build/start, SQL-in-container migrations, volume persistence and network isolation were not run. Three SQL containers plus services need a measured resource budget; current free memory is a serious Phase 03 execution risk. Enabling Docker and freeing/allocating resources are prerequisites, not application defects.

## Academic material and Git

Introduction.md and Research.md contain Bulgarian introduction/Chapter 1 and declared final goals. Concept.md describes the legacy schema/layers; Stage-1-checklist.md/Verification.md preserve completed Stage 1 evidence; Microservices-starter.md describes the newer demo. They are valuable historical artifacts, not Chapter 2. A completed **Глава 2. Проектиране и технологии**, three database ER diagrams, three role UML use-case diagrams, actual strategy examples and actual ranking evidence are missing. Introduction explicitly includes enrollment and notifications: retain those goals as tracked extensions rather than silently deleting them (ADR-011).

History inspected: c25e9bd initial commit; ff2e7b4 research/concept; cb47c32 layered Identity/schema skeleton; b62ba2d verification/setup; d56a9d4 merged Stage 1 PR #1; d895092 React/API starters; 6960bdf/54e7afb Phase 00 instructions/completion. Initial Phase 01 status was clean. No tracked build outputs, databases, secrets or candidate documents were found. No historical commit was reset or rewritten.

## Migration and Phase 02 readiness

The authoritative entity/operation/internal API map and preservation sequence are in [ARCHITECTURE.md](ARCHITECTURE.md). Version selection and legacy scope are recorded in ADR-008/010/011. Phase 02 can start on explicit instruction using the safe scaffold/extract/regression sequence. It must not depend on Docker for its first compile-only layering steps, but Phase 03 runtime acceptance remains blocked until Docker/resources are available.

Remaining business decisions have owners and gates in the decision register: submission/correction boundaries (Phases 05–06), upload policy and registration numbering (06), scoring schema/precision/grade handling (08), comparator approval and stage/capacity/publication policy (09). They do not prevent documentation completion; they prevent accepting dependent operational behavior. There are nine calendar days between the audit date and the submission date; delivery confidence is low for fourteen substantial remaining phases, with no business workflow/test suite already available. Use the incremental gates in the plan; do not lower acceptance criteria or promise a full delivery date without evidence.


## Phase 11 current frontend delta

This audit's Stage 1 observations remain historical. The current React frontend now integrates public campaign/program information, account recovery and a complete own-Candidate profile/application/preferences/documents/submission/review/results journey through existing owner APIs. No Stage 1 migration, backend service or database contract is changed in this phase. See [Candidate portal](CANDIDATE_PORTAL.md) for all routes and display limits, and [progress](IMPLEMENTATION_PROGRESS.md) for actual checks and unresolved acceptance. Commission and Administrator workflow screens remain later phases.
