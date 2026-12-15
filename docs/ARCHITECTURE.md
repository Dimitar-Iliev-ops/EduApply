# EduApply architecture

## Phase 09 Ranking implementation

Admission now transactionally captures a complete approved cohort/configuration/policy under its existing owning exclusive SQL application lock and persists an immutable raw JSON/hash/UUID. Ranking's independently typed authenticated RankingSnapshotClient verifies/copies that payload into RankingDb, including full schedule/academic/preferences/capacities/formula versions/tie policy. It never uses independently changing live eligibility pages for execution. The dedicated admission.ranking.snapshot credential is separate from preview/eligibility; gateway internal routes remain denied.

Pure DeferredAcceptanceEngine uses the Phase 08 calculator for every class, one RankingPriorityComparer, a FIFO candidate queue, advanced preference indexes and per-class SortedSet holders. Seven Ranking tables retain run/candidate/class/input/score/result/log evidence. A SQL session lease per campaign protects execution and publication across replicas; completion and publication each commit transactionally. Failed/interrupted execution cannot expose partial results, and immutable snapshots/results survive source changes. The latest Completed version may publish after replay and UTC/rowVersion checks; Candidate sees only owned Published outcomes. FirstStageOnly-v1 blocks later stages and all further executions after publication. [Actual algorithm/complexity/API/stage contract](architecture/ranking-algorithm.md), [Ranking ER](diagrams/ranking-er.mmd) and ADR-019 define the delivered behavior; frontend/Chapter 2/Docker runtime remain later gates.

## Phase 08 score calculation implementation

Ranking BLL now owns a deterministic, database-independent IScoreCalculationStrategy engine, four distinct concrete strategies, exact key/implementation-version DI resolution and shared FinalOnly-v1 rounding. Admission retains formula/subject/class ownership and sends structured values over its separate typed ScoreCalculationClient. Create/update and campaign activation call the Ranking validator; there is no duplicated Admission/React formula. An additive Admission migration extends pinned strategy/policy/entrance metadata and optional components, preserving old rows and assignments. Ranking adds no persistence schema in this phase.

Admin unsaved previews, Candidate own selected-class previews and Commission saved-revision previews use one real calculator over authenticated internal HTTPS with the dedicated ranking.scores.preview scope. Public gateway routes terminate at Admission; internal Ranking paths remain inaccessible publicly. Preview read transactions finish before HTTP; configuration validation under the owning write lock calls a stateless Ranking operation that must never callback Admission. Explicit observed revisions distinguish current drafts/corrections from submitted evidence. [Score contracts, exact examples and actual class diagram](architecture/score-strategy.md) and ADR-018 define the implemented design. The Phase 09 executor must reuse the calculator over frozen snapshots; allocation/publication/score persistence remain unimplemented.

## Phase 07 commission implementation

Admission now owns ApplicationReviews linked by composite application/submission-revision FK to immutable submitted evidence. One review per submission, external reviewer ID, review state/decision/comment/timestamps and rowVersion preserve prior decisions. 20261210131238_CommissionReviews adds one table, snapshot alternate key and a persisted computed saved CandidateName; existing data/migrations remain intact. [Review contracts/use cases](COMMISSION_REVIEWS.md), ADR-017 and [Admission ER source](diagrams/admission-er.mmd) define scope, private files and current schema.

CommissionMember alone can query all activated-campaign submitted evidence (archived history readable), claim review and make owned/version-checked decisions. Administrator has no implicit override. Staff views/files use saved revisions, including retained historical objects, and never serialize unsubmitted corrections. Candidate submissions, review approval and eligibility share BLL validation/file reading/preview-input factories. Shared read and exclusive write SQL application locks keep local queue/count/history/decision batches coherent.

Ranking's separate typed client calls the authenticated, non-public admission.eligibility.read endpoint for active/matching/time-available approved revisions with actual approval evidence. Its response is explicitly live preflight data, not a Ranking snapshot. No personal/security payload or peer database access is added. A secret-preserving setup extension adds the new caller/recipient credential. Real strategies/breakdowns remain 08, frozen ranking/run/publication remain 09, role UI remains 10–13 and Docker runtime remains unverified.

## Phase 06 candidate implementation

Admission now owns applications/results/preferences/private-document metadata/status history/submission snapshots in addition to configuration and extended candidate profiles. API controllers call dedicated BLL interfaces; EF/storage/transactions stay in DAL. [Candidate contracts](CANDIDATE_APPLICATIONS.md), ADR-016 and the [updated Admission ER source](diagrams/admission-er.mmd) define the real schema/HTTP surface. Six new tables and a bigint registration sequence are added by 20261210124502_CandidateApplications without replacing any existing migration or source database. Composite FKs bind stages/preferences/classes to the same campaign. SQL uniqueness, rowVersion and the existing owner write lock protect atomic reorder/submission/history/audit; no peer database participates.

Identity's existing scoped lookup now supplies basic account name/email/phone fields over typed authenticated HTTPS. Admission edits only its own birth/address/application data and freezes personal values in each submitted revision. Private GUID-keyed objects use the existing Admission persistent volume, metadata/hash verification and age-delayed reconciliation. Public catalog remains private-data-free. Gateway explicitly protects /api/candidates and /api/applications plus existing versioned routes. Staff review/files are Phase 07; application submission snapshots are distinct from future Ranking input snapshots. React remains the preserved demo. See progress for actual native/SQL evidence and unverified Docker runtime gates.

## Phase 01 baseline (historical, before Phase 02)

Phase 01 verification, exact commands, endpoint/dependency/frontend inventories and limitations are in [REPOSITORY_AUDIT.md](REPOSITORY_AUDIT.md). [REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md) maps every supplied requirement to implementation, frontend, tests and documentation. Current SQL/Identity/API smoke results confirm Stage 1 works; they do not establish target workflow completion.

| Location | Observed responsibility and limitations |
| --- | --- |
| `EduApply.sln`, `Directory.Build.props`, `global.json` | Seven projects, net8.0, nullable enabled, warnings as errors; SDK pinned to 8.0.425 with latestPatch |
| `src/EduApply.Web` | MVC/Razor and standard cookie-based Identity UI, DI/startup and protected placeholder modules |
| `src/EduApply.Services` | Campaign reads through ICampaignService/CampaignService, returning view models |
| `src/EduApply.Data` | One Identity-derived AdmissionDbContext with all legacy entities, EF SQL Server configuration, InitialCreate migration and explicit development seed |
| `src/EduApply.Models` | View models/DTOs grouped in PageModels.cs |
| `src/Microservices/EduApply.Catalog.Api` | In-memory demo campaign endpoint and process health endpoint; no database |
| `src/Microservices/EduApply.Applications.Api` | Process health endpoint only |
| `src/Microservices/EduApply.Ranking.Api` | Process health endpoint only |
| `frontend/` | React/Vite TypeScript demo with fetch-based catalog and service status; direct Vite proxy to three starter APIs |

The legacy Web project references Services; Services references Data and Models. This is not yet the required per-service API/BLL/DAL layout. Multiple entities and DTOs share files. Identity uses Applicant/Committee/Administrator. Public registration does not currently provision a candidate role/profile. There is no implemented scoring strategy, allocation algorithm, YARP gateway, Compose topology, or automated xUnit/Vitest/Playwright suite. TypeScript configuration does not explicitly enable strict mode or inherit it from the root configuration.

The historical schema combines identity, admission, ranking, enrollment, and notifications in one database. It cannot be reused as a shared database for the new services. Historical setup and verification are in [Concept.md](Concept.md), [Verification.md](Verification.md), and [Microservices-starter.md](Microservices-starter.md).

## Phase 05 administration implementation (2026-12-10)

Admission now has SQL-backed campaign/stage/school/program/class/subject/formula/component/audit entities, per-domain BLL services and thin admin/public controllers. The additive AdmissionConfiguration migration retains CandidateProfiles and prior history. [Actual contracts and rules](ADMISSION_ADMINISTRATION.md), [ER source](diagrams/admission-er.mmd) and ADR-015 define relationships, lifecycle, UTC boundaries, immutable formula versions, rowVersion, transaction/audit and public visibility.

SchoolClass pins a formula version and belongs to a campaign/school/program; a composite FK enforces program/school consistency. Subjects configure exam/grade scales and optional eligibility. Activated campaign structures/capacities are frozen; no delete API or mutable historical formula edit exists. Ranking snapshots/strategies remain future work; current conservative freezing is not a fabricated snapshot implementation. No peer database access is added.

YARP exposes exact admin aliases and safe public GETs. Versioned public campaign/configuration reads are now operational SQL data, while /api/catalog/campaigns remains the unchanged labeled demo. Candidate/private-profile/audit/version-token data is excluded. Identity commission/user management remains authoritative and is not duplicated. Actual SQL HTTP/native HTTPS gateway and Swagger validation pass; Docker execution remains unverified. Earlier Phase 02–04 absence/demo-only statements describe historical phases and are superseded here.

## Phase 04 identity implementation (2026-12-10)

Identity's API/BLL/DAL now implements registration, account/session management and canonical-role initialization. Basic UserProfile lives in Identity, while CandidateAdmissionProfile remains Admission-owned. Pending registration records drive authenticated idempotent profile provisioning/recovery; no cross-database queries or distributed transaction were introduced.

Five-minute RS256 access JWTs are validated consistently at gateway/services, with live scoped HTTPS checks of account/version/session state for immediate revocation. Refresh rotation/reuse, CSRF, account/password changes and last-admin protection are real SQL-backed operations. Only Identity holds private signing credentials; recipients have its public key. [AUTHENTICATION.md](AUTHENTICATION.md) and ADR-014 are authoritative current contracts. Earlier Phase 02/03 descriptions of absent authentication and deny-all gateway behavior are historical, superseded here.

Compose now uses TLS for internal/proxy hops, HTTPS Nginx, owner-specific private material and an additional Identity key volume (five named volumes total). Native HTTPS/YARP/SQL provisioning and restart/refresh/key persistence passed; Docker/Nginx/non-root-volume/SQL-auth execution remains an unresolved deployment gate. Stage 1 data/host/migrations and React branding remain preserved; no implicit account import/cookie cutover or future admission/ranking workflow is claimed.

## Phase 03 implementation (2026-12-09)

[Infrastructure operations and evidence](INFRASTRUCTURE.md) describe Compose, credentials, migrations, routing and the environment exception. Configuration/topology, native EF migrations and local routing checks are verified. The Docker engine is unavailable: actual image builds, container isolation, SQL-auth bootstrap/permissions, mounted volume access and restart persistence remain unverified. This explicit exception was permitted by the Phase 03 request and remains a deployment gate, not a passed runtime claim.

| Owner | SQL instance / logical database | EF migration baseline |
| --- | --- | --- |
| Identity | identity-db / IdentityDb | 20261209150255_InitialBaseline, account/role/claim/login/token tables |
| Admission | admission-db / AdmissionDb | 20261209150302_InitialBaseline, profile boundary, unique subject and UTC timestamp |
| Ranking | ranking-db / RankingDb | 20261209150308_InitialBaseline, empty domain baseline/history for later run/snapshot entities |

Each DAL has its own factory, EF snapshot/history and initializer. Explicit --migrate jobs hold an exclusive SQL session application lock spanning database creation, EF migration and runtime-login provisioning; regular API startup does not migrate. Jobs use owning admin credentials and private database networks. APIs use distinct runtime logins with data roles, no schema privileges and denied history writes; actual container SQL-auth permission enforcement remains to verify. No schema initialization SQL script, shared context, source import or fabricated ranking entity is introduced. Legacy schema/migrations are untouched.

Compose defines frontend-network, services-network and three internal database networks; SQL ports are unpublished. Four persistent volumes cover SQL and private Admission files. Proxy IPs are fixed outside the dynamic service pool; forwarding trust must change with subnet changes. SQL/API health, completion-gated jobs, bounded connection retries, restart policies, 10 MiB body limits and finite proxy timeouts are configured. All five base image manifests are digest-pinned; image execution remains unverified.

Nginx serves React and same-origin API requests through YARP; native Vite also uses YARP. Public ownership is explicit under /api/v1/identity, /api/v1/admission and /api/v1/ranking; auth aliases and demo reads remain. At Phase 03, private namespaces denied every caller. Phase 04 replaces that temporary gate with JWT/live-session validation; arbitrary bearer text still grants nothing. Internal paths are never proxied. Development exposes Swagger UI/owner OpenAPI; Production excludes them. Readiness requires applied migrations and upstream readiness, not just running processes.

18 tests passed, including three temporary LocalDB schema creations, concurrent/replayed initializer serialization, migration/model consistency, profile uniqueness/UTC/retention, positive SQL readiness and safe cleanup. Gateway forwarding/rewrites/correlation/auth-denial/production diagnostics tests and real legacy/Web/API/Vite smoke passed. LocalDB uses Windows authentication on one server and does not establish three-container network/credential/volume behavior. No temporary test database remains.

## Phase 02 implementation (historical snapshot, 2026-12-09)

The solution now contains 19 projects: nine service layer projects, four preserved legacy projects, one gateway, one technical defaults library and four xUnit test projects. All target APIs and the legacy host target net10.0; SDK 10.0.405 and Microsoft EF/Identity packages/tool 10.0.16 are validated. Existing migrations and database were not altered.

| Current executable | Default local port | Implemented behavior |
| --- | --- | --- |
| src/services/Identity/EduApply.Identity.API | 5211 | Independent startup, health and Development OpenAPI; account/auth business workflows remain Phase 04 |
| src/services/Admission/EduApply.Admission.API | 5201 | Migrated demo catalog via thin controller → BLL mapping/pagination → DAL demo reader; compatibility health/catalog aliases |
| src/services/Ranking/EduApply.Ranking.API | 5203 | Independent startup, health and OpenAPI; scoring/ranking/publication remain Phases 08–09 |
| src/gateway/EduApply.Gateway | 5210 | YARP scaffold and internal-path exclusion; no proxy routes or healthy routing-readiness claim before Phase 03 |
| src/EduApply.Web | 7143 HTTPS | Preserved database-backed MVC campaign reads and cookie Identity, verified after runtime upgrade |
| src/frontend | 5173 | Same React demo/branding; Vite points catalog/application aliases at Admission and ranking at Ranking |

Old standalone Catalog/Applications/Ranking starter projects were removed after replacement HTTP compatibility tests passed; the demo list now has one active implementation. The legacy MVC read path still serves its different SQL-backed baseline until a verified data cutover. Legacy grouped entity and view-model types were split into individual files without changing type identities/schema. Source InitialCreate files remain byte-for-byte unchanged.

New DALs each register their own DbContext/provider/configuration/readiness. Identity has account identity tables, Admission has its candidate profile boundary, and Ranking has a context ready for later owned run/snapshot entities. No target migrations, schema creation, database import or service credentials are fabricated. Missing configured SQL yields readiness 503 while liveness/catalog/OpenAPI can start. Do not connect target services to the legacy combined database as a shortcut.

[Service contracts and conventions](SERVICE_CONTRACTS.md) specify compiled consumer-local DTOs/typed clients, timeout/auth/configuration validation, cancellation, no automatic retries, correlation, errors and pagination. Internal server operations are not mapped yet. Four test projects validate graph isolation/no cycles, Identity model ownership, catalog/pagination, HTTP errors/health, transport configuration and snapshot-command behavior. `tools/verify_phase2.py` additionally runs real hosts and the existing Stage 1 smoke tool. Full evidence/commits are in progress.

## Required target (not implemented in Phase 00)

```mermaid
flowchart LR
    F[React + TypeScript] --> G[YARP API Gateway]
    G --> I[Identity API → BLL → DAL]
    G --> A[Admission API → BLL → DAL]
    G --> R[Ranking API → BLL → DAL]
    I --> ID[(Identity SQL Server database)]
    A --> AD[(Admission SQL Server database)]
    R --> RD[(Ranking SQL Server database)]
    R -->|Authenticated typed REST: frozen inputs| A
```

The diagram shows logical boundaries, not existing deployment. Identity issues credentials used by the gateway and services; token verification is configured per recipient. Business services authenticate internal requests independently of gateway checks.

| Owner | Authoritative data and behavior |
| --- | --- |
| Identity | ASP.NET Core Identity accounts/roles, credentials, refresh-token records, technical service credentials as required, basic account identity information, administrator-managed commission accounts |
| Admission | Candidate admission profiles, campaigns, stages, schools, programs, classes, capacities, subject definitions, versioned formula configuration, application personal-data snapshots, exam results, document metadata/private storage access, ordered preferences, reviews and immutable registration numbers |
| Ranking | Strategy implementations, class-specific score computation, ranking input snapshots, run metadata, allocations/unmatched outcomes, publication records, historical results |
| YARP gateway | Public routing, forwarding of authorized requests, correlation and ingress policies; no business database, ranking algorithm, or duplicated business logic |
| React frontend | Bulgarian role-specific workflows; authenticated API client and accessible presentation; no authoritative scoring, role, period, or ownership decisions |

Phase 02 explicitly assigns candidate admission profiles to Admission, superseding ADR-003's earlier Identity-owned profile design. Identity owns account identity; Admission's CandidateAdmissionProfile stores IdentitySubjectId by value, with no cross-database FK. Registration will use recoverable authenticated provisioning before success/account activation (ADR-012 and SERVICE_CONTRACTS.md); it is not implemented in Phase 02.

Formula configuration belongs to Admission; scoring strategy code and execution belong to Ranking BLL. Phase 08 uses authenticated Ranking validation/catalog endpoints and independent consumer DTOs to accept only registered strategy versions and validated parameters without cross-service persistence references. Phase 09 must revalidate every frozen snapshot and preserve formula/strategy/policy versions for reproducibility.

Enrollment/notifications exist only as legacy models/placeholders. Phase 01 preserves these academic goals under ADR-011: Admission owns enrollment and admission notices, Identity owns account notices, and Ranking owns result/publication events. Actual optional workflow delivery remains gated on explicit stage/scope decisions before Phase 09. No fourth business service/database or messaging is introduced.

## Project layout and dependency rules

Current service paths (legacy MVC projects also remain in the solution):

```text
src/services/Identity/EduApply.Identity.API
src/services/Identity/EduApply.Identity.BLL
src/services/Identity/EduApply.Identity.DAL
src/services/Admission/EduApply.Admission.API
src/services/Admission/EduApply.Admission.BLL
src/services/Admission/EduApply.Admission.DAL
src/services/Ranking/EduApply.Ranking.API
src/services/Ranking/EduApply.Ranking.BLL
src/services/Ranking/EduApply.Ranking.DAL
src/gateway/EduApply.Gateway
src/frontend/
tests/
```

- Each business service has three physically separate .NET projects. API references BLL; BLL references DAL; DAL never references BLL/API. No circular or cross-service project references. Register DAL dependencies through BLL registration extensions so API does not require a direct DAL project reference.
- API handles HTTP contracts, authentication/authorization boundary, mapping, and transport validation. BLL enforces workflows, ownership, permissions, periods, scoring and ranking rules. DAL contains EF entities, DbContext, entity configurations, migrations, and persistence operations. Do not perform EF queries in endpoints/controllers.
- BLL input/output models are persistence-free, with API-specific requests/responses mapped at the boundary. All entity/DTO/request/response/interface/implementation types have their own appropriately named files, including extracted legacy grouped types when migrated.
- Use DI and async I/O with CancellationToken. Use narrow purposeful interfaces and typed models, not speculative frameworks or generic repositories. Business operations use local transactions and concurrency controls.

## REST and consistency

Internal endpoints require validated service credentials with constrained audience/scopes; a trusted network alone is insufficient. Use typed HttpClient implementations, configured URLs/timeouts, cancellation, correlation IDs, and bounded failure handling. Do not blindly retry mutating operations. Return ProblemDetails without secrets or stack traces, and document contracts in OpenAPI. Do not accept client-supplied identity/role claims as authority.

Ranking obtains an internally authenticated, versioned Admission snapshot containing only approved eligible applications and the corresponding ordered preferences, capacities, academic components, and formula definitions. Admission must produce a consistent snapshot; Ranking must never assemble changing pages into a supposedly fixed input set. Ranking persists the snapshot and its version/hash before computation. Freeze and version semantics, request idempotency, and concurrent-edit checks are designed/tested in Phases 06–09.

Use subject and domain IDs by value across services, never shared EF entities or database navigation properties. New cross-service operations require explicit retry/idempotency and partial-failure semantics, not an assumed distributed transaction. No Kafka or other messaging without an identified and explicitly approved requirement.

## Database and infrastructure standards

- Exactly three independent SQL Server databases with distinct service credentials, DbContexts, EF migrations, and persistent storage. The baseline LocalDB remains a development legacy option, not the target infrastructure.
- Compose target: one SQL Server container per business service and a private database network per service/SQL pair. Only that service and its migration job join the corresponding database network; gateway/frontend and peer services do not. Services may communicate on an application network; SQL containers do not join it. No public SQL port by default. This is the chosen isolation topology (ADR-007).
- Environment variables configure services; secrets are supplied locally/deployment-side and never committed. Non-secret configuration examples use placeholders. Exclude .env variants, database data/backups, private uploads, generated outputs and dependency directories before creating them.
- Health checks distinguish process liveness from dependency readiness. Readiness verifies the owning database; it must not claim the entire workflow is healthy merely because a process responds. Compose startup ordering does not replace bounded retry/recovery handling.
- Apply EF Core migrations through a controlled migration step with least-privilege runtime credentials; do not rely on manual schema initialization scripts. Validate empty-database creation and upgrade paths. Never erase/recreate a user's database as a routine migration.
- Documents use private persistent storage owned by Admission, outside Git and public web roots, with authorized upload/download endpoints. Store safe generated keys and metadata, not trusted user paths. Final limits/type policy/retention require documented decisions before upload implementation.

## Cross-cutting security and data

JWT signature, issuer, audience and lifetime validation, refresh-token rotation/revocation/reuse handling, role checks and resource ownership are enforced server-side. ADR-014 chooses Secure HttpOnly refresh cookies and memory-only access tokens; see AUTHENTICATION.md. Protect cookie-based mutations against CSRF when applicable, restrict CORS, and enforce HTTPS for deployed communication. Service credentials must not become browser credentials.

Use decimal throughout score computation, explicit EF precision, validated declarative formulas, UTC timestamps, and Europe/Sofia user-facing dates. Audit review, configuration, ranking and publication changes without logging credentials or document contents. Preserve historical snapshots even if source configuration changes. Phase 08 fixes numeric semantics in FinalOnly-v1; stage carry-over, publication visibility, retention operations and actual ranking persistence remain tracked in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md).

## Phase 01 entity and operation ownership map

All target entities below are planned unless identified as legacy. These are service-owned tables, not a shared schema. An external ID is a value validated through an authenticated contract or immutable snapshot, never a cross-database FK.

| Legacy entity / target addition | Target owner/database | Operations and cross-service references |
| --- | --- | --- |
| ApplicationUser and standard users/roles/claims/logins/tokens/user-role tables | Identity | Registration, login, role membership, account/commission management; preserve subject IDs and credentials |
| Applicant → CandidateAdmissionProfile | Admission | Own profile/FullName, unique immutable IdentitySubjectId by value; provision through idempotent REST; no Identity entity navigation |
| RefreshToken (new) | Identity | Hash/rotate/revoke/reuse detection; never import legacy cookies as refresh tokens |
| Campaign | Admission | Public reads and administrator CRUD; Ranking copies campaign ID/config into snapshots |
| AdmissionStage | Admission | Periods and stage configuration; Ranking snapshots stage/version/eligibility |
| School / Program (new) | Admission | Administrator CRUD and public catalog; class relationships are local FKs |
| SchoolClass | Admission | Class, program/campaign, capacity, formula assignment; Ranking copies ID/capacity/configuration |
| ExamSubject (new) | Admission | Subject/scales/required components; replace free text with mapped subjects, retaining original data for audit |
| ScoreFormula → versioned FormulaDefinition/FormulaVersion | Admission | Store allowlisted key and declarative schema parameters; Ranking alone implements score calculation |
| Application | Admission | Own draft/submit/correct/status, subject/profile IDs, immutable registration number; no Identity entity navigation |
| Preference | Admission | Add/remove/atomic contiguous reorder; application/class FKs remain local; Ranking copies order |
| ExamResult / grade components (new detail) | Admission | Candidate entry and commission verification; Ranking uses frozen academic components |
| ApplicationDocument / DocumentVersion (new) | Admission | Metadata/private files, validated upload/download/replacement/review; no file content sent to Ranking |
| ReviewDecision/AuditEntry (new) | Admission | Immutable review history and concurrency; reviewer Identity subject ID by value |
| RankingResult → allocation/result; RankingRun/InputSnapshot/Publication (new) | Ranking | Strategy scores, execution, unmatched outcomes, history and publication; source IDs/config are immutable copied values |
| Enrollment | Admission | Preserve records/status; any future confirm/withdraw/expire uses Ranking published-result reference by value and explicit stage rules |
| Notification | Owner by domain | Preserve old rows in an archived/imported Admission notice stream with recipient subject ID; future account notices in Identity, admission notices in Admission; result information from Ranking; no duplicate notification orchestration |
| Service-local audit records | Respective owner | Record actor/time/version within the owning transaction; no central shared database |

Ranking's copies are historical input evidence, not competing authoritative master data. Candidate dashboard data is composed by the frontend from authorized owner endpoints, not by joining databases. The same rule applies to any admin aggregate. Strategies must not be reimplemented in Admission or TypeScript.

## Planned API and communication map

Paths below are proposed contract families, not existing endpoints or final request schemas. Document them in OpenAPI when implemented. No browser route exposes `/internal/*` through the public gateway.

| Caller → owner | Proposed API family | Contract/policy and phase |
| --- | --- | --- |
| Browser via gateway → Identity | `/api/identity/register`, `/login`, `/refresh`, `/logout`, `/me`, `/me/profile` | Public registration/login; protected profile/session; recoverable Candidate provisioning; 04/10 |
| Browser via gateway → Identity | `/api/identity/commission-members` | Administrator-only account management; Admission never writes Identity tables; 04–05/13 |
| Browser via gateway → Admission | `/api/admission/campaigns`, `/schools`, `/programs`, `/classes` | Public safe catalog reads; authenticated administrator mutations; explicit endpoint policies; 05/10/13 |
| Browser via gateway → Admission | `/api/admission/admin/stages`, `/exam-subjects`, `/formulas` | Administrator configuration/version/schema validation; actual route grouping finalized in OpenAPI; 05/08/13 |
| Browser via gateway → Admission | `/api/admission/me/applications` with exam/document/preference/submit subresources | Candidate ownership, concurrency, periods and validation; 06/11 |
| Browser via gateway → Admission | `/api/admission/reviews` and decision/document subresources | CommissionMember review authorization and immutable decisions; 07/12 |
| Browser via gateway → Ranking | `/api/ranking/runs`, run detail and `/publication` | Administrator-only run/inspect/publish; never combine run with publish; 09/13 |
| Browser via gateway → Ranking | `/api/ranking/me/results` | Candidate ownership and published-only history; 09/11 |
| Ranking typed Admission client → Admission | `/internal/ranking-inputs` create/get by immutable snapshot ID | Scoped technical credential; consistent approved-only data, class configuration/capacity, component/formula versions/hash; retry-safe request ID; 06–09 |
| Admission typed Identity client → Identity, only when needed | `/internal/v1/identities/{subjectId}` | Minimal existence/status/profile contract; not a per-query user-table substitute; 04/06 |
| Admission typed Ranking client → Ranking, only for retained enrollment extension | `/internal/published-results/{resultId}` | Scoped lookup of published eligible result/version; stage contract must prevent reservation races; decide before implementation; 09 |
| Any technical client → Identity | Token/credential issuance contract | Service-scoped credentials distinct from business roles/browser tokens; no runtime DB dependency; 04 |

Current `/api/catalog/*` and `/api/applications/health` remain compatible during transition through temporary routing adapters documented in Phase 02/03. Do not expose demo IDs such as `demo-2027` as numeric database IDs. Retire direct proxies/starters only after the new catalog payload and gateway are verified; explicit IsDemo labeling remains until real data is used.

## Safe extraction and data preservation sequence

1. **Freeze the baseline contract, not production data yet:** retain original projects, InitialCreate/designer/snapshot, seed/setup tool and Stage 1 smoke tool. Capture source revision/schema/counts. Phase 01 found only demo rows locally; inspect each actual deployment again before migration. No database was deleted, copied or upgraded by this audit.
2. **Phase 02 additive scaffolding:** create nine new service projects with the required graph and split model files; keep legacy Web runnable. Port campaign DTO/query behavior and constraints into Admission, create Identity-owned account models, Admission-owned profiles and Ranking-owned snapshot models as needed. No new service may connect to the legacy combined database as its runtime store. Align SDK/runtime/package versions per ADR-008 and run the existing baseline regressions before removing anything.
3. **Phase 03 independent schema creation:** new names/connections and separate service EF migrations create three empty target databases. The original migration remains for source reproducibility and is never repurposed as three unrelated target histories. Rehearse on isolated disposable targets; runtime accounts do not migrate schemas. Create safe ignore/private storage rules before files/secrets exist.
4. **Before data movement, backup and rehearse:** identify source/target owners and deployment; take an encrypted source backup and prove restore on the matching/newer SQL version. Keep source read-only during a defined final export/cutover window. The inspected source is SQL Server 17.x; selected container baseline is SQL Server 2022 (16.x), so **do not attempt physical backup restore to that older engine**. Use an explicit logical export/import with compatibility tests. Source backup is for recovery on its compatible engine.
5. **Offline owner-specific import, not shared runtime access:** a temporary maintenance export reads source data into protected versioned files; each owner's importer validates and writes only its target using its own EF context/transactions. These tools are not business services and receive no permanent peer-DB credentials. Preserve Identity subject IDs, password hashes, security/concurrency stamps, external logins/claims and role memberships. Preserve profile/domain IDs where practical, otherwise keep a durable checked mapping manifest. No secrets/PII/export files in Git or logs. No manual SQL schema initializer replaces EF migrations.
6. **Role/profile reconciliation in Phase 04:** map Applicant→Candidate and Committee→CommissionMember, merging compatible preexisting canonical roles safely. Preserve Administrator. Reconcile every existing user, including users who registered without a profile/role; do not convert commission/admin-only users into candidates accidentally. Reject duplicate/orphan/conflicting records for explicit repair. Existing users must pass password-hash compatibility/login tests; do not reset passwords or assume existing cookies become JWTs. Require a clear re-login cutover and retain the legacy host for rollback.
7. **Import domain/history without inventing evidence:** Admission imports catalog/applications/preferences/results/documents/reviews/enrollment/notices and profile IDs; Ranking imports legacy result rows only as explicitly labeled legacy history with source IDs. Do not fabricate unavailable input snapshots or publication dates for old rows; preserve unknown status and prevent accidental publication. Copy and checksum private document files if any exist; no local workflow rows were present during this audit. Preserve enum meanings, decimals and UTC intent; regenerate target rowversion concurrency tokens. Import does not run demo seed over user data.
8. **Reconcile and cut over:** compare per-table counts, keys/relationships, role/profile links, decimal/date values and file checksums; verify import restart/idempotency and error reports. Run login/role and catalog regressions plus new ownership/transaction tests. Switch gateway/frontend configuration only after the required replacement flow passes. Prevent split writes to old/new stores. Archive import manifest and source backup privately; retain old projects/database/migrations until retention/removal is separately authorized.
9. **Rollback:** before new writes, revert routing/configuration to the intact source if gates fail. After accepting target writes, never point users back to stale source data: pause writes, preserve target backups and reconcile/reverse-import through a separately validated plan. No destructive reset, default database recreation or dual-write shortcut.

Phase 02 readiness is for additive architecture work only. Image availability/metadata does not prove an upgraded build or running containers. Docker daemon/resource remediation is required before Phase 03 runtime acceptance; remaining business policies gate their dependent workflows. See the audit and plan for exact evidence and risks.


## Phase 11 browser integration

The Candidate portal extends the Phase 10 React app through the existing same-origin gateway. Identity owns account/CSRF/recovery; Admission owns profiles, application revisions, private files, review feedback and real Strategy previews; Ranking owns only the Candidate's published outcomes. React never reads owner databases or computes official scores. Explicit wizard saves update the root rowVersion and invalidate dependent queries. Authenticated blob previews are short-lived and revoked. No backend project, database ownership or API contract migration is part of Phase 11. [Candidate portal](CANDIDATE_PORTAL.md) records routes, current-versus-frozen evidence and historical label limits; ADR-021 records the persistence decisions.
