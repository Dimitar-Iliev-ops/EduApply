# EduApply Stage 2 requirements traceability

Source: user-supplied Phase 00 and Phase 01 requirements, plus preserved academic goals. No additional teacher marking sheet was available; this matrix does not invent one. Baseline: Phase 01 audit of 2026-12-09, with current Phase 02–04 updates noted in the relevant rows; evidence and exact command outcomes are in [REPOSITORY_AUDIT.md](REPOSITORY_AUDIT.md). Planned functionality is not credited as implemented.

Status vocabulary: **Implemented and verified** (current scoped evidence), **Implemented but unverified** (code exists without the relevant runtime evidence), **Partially implemented** (some required pieces exist), **Missing** (no implementation), **Requires refactoring** (existing implementation must change structurally or behaviorally). A test plan in this table is future work unless the evidence column says otherwise. A verified narrow rule does not imply the complete platform is verified.

Document keys: REQ = [PROJECT_REQUIREMENTS.md](PROJECT_REQUIREMENTS.md); ARCH = [ARCHITECTURE.md](ARCHITECTURE.md); BR = [BUSINESS_RULES.md](BUSINESS_RULES.md); UI = [FRONTEND_GUIDELINES.md](FRONTEND_GUIDELINES.md); PLAN = [DEVELOPMENT_PLAN.md](DEVELOPMENT_PLAN.md); PROGRESS = [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md); ADR = [ARCHITECTURE_DECISIONS.md](ARCHITECTURE_DECISIONS.md); TEST = [TESTING_GUIDELINES.md](TESTING_GUIDELINES.md); AUDIT = [REPOSITORY_AUDIT.md](REPOSITORY_AUDIT.md). Phase numbers refer to PLAN. A dash means no dedicated frontend/backend change, not an omitted requirement.

## Architecture and backend technology

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| A01 | Identity Service | Implemented and verified for Phase 04: SQL-backed account/auth/admin APIs with HTTP and native HTTPS evidence; source cutover remains explicit | Maintain Identity account/session boundary; future source-user import requires backup/reconciliation | Identity client | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| A02 | Admission Service | Partially implemented: independent layers and migrated demo catalog verified; workflows missing | Continue owned Admission domain/workflows | Unified Admission client | Catalog compatibility and workflow tests; ARCH; 02–07 |
| A03 | Ranking Service | Partially implemented: independent API/BLL/DAL, health and typed Admission client verified | Scoring/run/publication implementation remains 08–09 | Run/result client | Algorithm/run tests; BR/ARCH; 02,08–09 |
| A04 | YARP gateway | Implemented and verified natively: JWT/live-session validation, explicit aliases, HTTPS and internal denial; containers unverified | Maintain scoped session checks and owner authorization | Same-origin HTTPS gateway client | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| A05 | API → BLL → DAL; three separate projects per business service; no cycles | Implemented and verified: nine layer projects, exact references and cycle checks pass | Maintain strict per-service reference graph | — | Reference graph/build checks; ARCH/ADR-002; 02 |
| A06 | Three independent SQL Server databases and ownership; no peer DB access | Partially implemented: three owner baselines/local SQL migration tests and isolated Compose definitions; actual container credentials/network unverified | Complete Docker runtime isolation/privilege gate | Owner-specific API contracts | Native SQL and topology passed; container gate pending; INFRASTRUCTURE; 03 |
| A07 | Authenticated internal REST and typed HttpClient | Partially implemented: scoped authenticated HTTPS provisioning/lookup/session producers and typed clients verified; ranking producers later | Maintain narrow credentials; implement remaining domain producers in 06–09 | No direct internal calls | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| A08 | No Kafka/messaging without justified approval | Implemented and verified: none referenced in source/dependencies | Retain REST; record any approved exception | — | Dependency inspection/ADR gate; AGENTS/ADR-004; all |
| T01 | C# and ASP.NET Core Web API | Partially implemented: .NET MVC plus running minimal API starters | Retain language; complete real APIs | Typed consumer | Current build/runtime baseline; OpenAPI/API tests; ARCH; 02–09 |
| T02 | EF Core Code First | Implemented and verified: InitialCreate applied, no model drift | Preserve source; new owned migration sets | — | Current EF checks; empty/upgrade DB tests; AUDIT/ARCH; 03 |
| T03 | Microsoft SQL Server | Implemented and verified: LocalDB reads/schema/Identity work | Three isolated SQL Server containers | — | Current read-only SQL inventory; container tests; ARCH; 03 |
| T04 | ASP.NET Core Identity | Implemented and verified in new Identity: hashing, lockout, canonical roles, reset providers; legacy host retained | Preserve source hashes and reconcile actual users before explicit cutover | Bulgarian account UI in 10 | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| T05 | JWT authentication and refresh tokens | Implemented and verified: RS256/live-session validation, hashed refresh rotation/reuse/revocation, CSRF and native restart persistence | Maintain ADR-014 protocol; deployment/key rotation gates remain | Memory-only access, HttpOnly cookie and single-flight refresh in 10 | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| T06 | Role-based authorization | Partially implemented: canonical role policies/API and BLL admin checks verified; future resource workflows later | Maintain Candidate/CommissionMember/Administrator policies and future ownership | Matching navigation/guards in 10–13 | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| T07 | Dependency injection | Implemented and verified: context/Identity/campaign service run | Register BLL/DAL/strategies/typed clients | — | Startup/resolution tests; ARCH; 02–09 |
| T08 | Async/await | Partially implemented: async EF campaign reads/seed | Async DB/network operations with cancellation throughout | Async query/mutation state | I/O/failure review/tests; ARCH; 02–14 |
| T09 | Swagger/OpenAPI | Implemented and verified locally: Development UI/owner OpenAPI and Production exclusion; container exposure unverified | Extend actual business contracts later | Development gateway Swagger UI | Routing/document/schema tests; INFRASTRUCTURE; 03–09 |
| T10 | xUnit | Implemented and verified: four projects, 28 passing tests including actual SQL-backed authentication HTTP tests | Expand domain/container suites with later work | — | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| T11 | Compatible supported versions; preserve .NET unless necessary upgrade | Implemented and verified for current code: net10.0, SDK 10.0.405, Microsoft packages/tool 10.0.16; build/model/smoke pass | Maintain supported aligned patches; containers verified in 03 | Retain working lockfile, check peers for additions | Metadata verified; upgrade build/regression pending; ADR-008; 02–03,10 |

## Frontend technology

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| F01 | React | Implemented and verified: React demo serves/builds | Preserve public catalog contract until transition | Extend existing React app | Current build/HTTP; future browser flows; UI; 10–13 |
| F02 | TypeScript strict mode | Requires refactoring: absent setting; strict diagnostic passes | Typed contracts | Enable strict in app/tooling config | Config and strict CI checks; UI; 10 |
| F03 | Vite | Implemented and verified: build and proxies work | Replace direct service proxies with gateway | Preserve Vite toolchain | Build/dev proxy checks; UI; 03,10 |
| F04 | React Router | Missing: hash links only | Route-compatible APIs | Public and role layouts/routes from AUDIT | Route/refresh/denial/not-found tests; UI; 10–13 |
| F05 | Tailwind CSS | Missing: handwritten CSS | — | Extract branding tokens/utilities | Build/responsive/contrast review; UI; 10 |
| F06 | shadcn/ui | Missing | — | Adapt accessible controls/dialogs/tables | Keyboard/form/dialog tests; UI; 10 |
| F07 | Lucide React | Missing | — | Consistent labeled icons | Accessible-name checks; UI; 10 |
| F08 | TanStack Query | Missing: fetch/useEffect | Real query/mutation endpoints | Query cache/invalidation/states | Loading/failure/mutation tests; UI; 10–13 |
| F09 | React Hook Form | Missing | Validated request contracts | Accessible typed forms | Interaction/backend error tests; UI; 10–13 |
| F10 | Zod | Missing: getJson casts response types | Backend authoritative validation | Client/input/response schemas as needed | Invalid payload/form tests; UI; 10–13 |
| F11 | dnd-kit | Missing | Atomic preference reorder | Drag/keyboard/button reorder | Persistence/keyboard/concurrency tests; UI/BR; 11 |
| F12 | Recharts where appropriate | Missing; no useful chart implemented | Authorized real aggregates | Add only meaningful charts plus text alternative | API/data/a11y checks; UI; 13 |
| F13 | Vitest | Missing; no test script | — | Component/logic test runner | Executed suite evidence; TEST; 10–14 |
| F14 | React Testing Library | Missing | — | User-interaction component tests | Form/navigation/state assertions; TEST; 10–14 |
| F15 | Playwright | Missing | Synthetic integrated test setup | Real role/browser/responsive journeys | Executed E2E matrix; TEST; 10–14 |

## Infrastructure

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| I01 | Docker and Docker Compose | Partially implemented: multistage images/digest pinning/Compose and overrides validate; daemon blocks actual execution | Execute build/health/persistence release gate when engine is available | Nginx hosting and same-origin proxy configuration | Config/topology passed; startup failed environmentally; INFRASTRUCTURE; 03 |
| I02 | Environment variables | Implemented and verified as configuration: placeholders, secret-safe local generator and per-owner settings; runtime injection unverified | Preserve separate admin/runtime credentials and production settings | Relative API URLs only | Config/credential-separation checks; INFRASTRUCTURE; 03 |
| I03 | Persistent volumes | Partially implemented: three SQL volumes plus private Admission volume declared; container restart/file permissions unverified | Verify restart retention and private mount | Authorized file API only | Local row retention passed, not container persistence; INFRASTRUCTURE; 03,06 |
| I04 | Health checks | Implemented and verified locally: migrated SQL positive readiness, missing-dependency 503, gateway upstream probes; containers unverified | Validate actual container health/recovery after engine restoration | Truthful status handling | Local readiness/routing tests; INFRASTRUCTURE; 03 |
| I05 | Isolated database networks | Partially implemented: topology validator proves declared owner-only SQL networks/no ports; packet isolation unverified | Verify actual networks/credentials in Docker | — | Static topology passed; runtime isolation gate; INFRASTRUCTURE/ADR-013; 03 |

## Business workflows and ranking

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| B01 | Exactly Candidate, CommissionMember, Administrator | Implemented and verified in target Identity: exactly three roles, idempotent init and legacy membership/claim/hash merge/login tests; source host preserved | Retain tested role mapping; actual source-user cutover remains explicit | Canonical role navigation in 10 | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| B02 | Public registration assigns Candidate and profile | Implemented and verified in backend: Candidate only, confirmed Admission profile, duplicate/concurrent provisioning and durable pending recovery | Maintain idempotent owner REST/recovery; profile expansion in 06 | Bulgarian registration/status/errors in 10 | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| B03 | Candidate completes application | Partially implemented: Application model and placeholder | Own draft CRUD/completeness validation | Data/overview steps | Ownership/required data/E2E; BR; 06,11 |
| B04 | Candidate enters exam results | Partially implemented: ExamResult model/range constraints only | Validated results/subject/grade data | Exam form | Range/duplicates/missing-data tests; BR; 06,11 |
| B05 | Candidate uploads documents | Partially implemented: metadata model only | Private upload/download/version/validation | Upload/viewer/status | Hostile upload/IDOR/version tests; BR; 06,11 |
| B06 | Candidate adds and reorders preferences | Partially implemented: model/unique constraints only | Same-campaign distinct contiguous ordering, atomic reorder | dnd-kit and explicit move buttons | Uniqueness/order/concurrency/E2E; BR; 06,11 |
| B07 | Submit only in permitted periods | Partially implemented: UTC dates/ordering constraint only | Server-clock period/completeness gates | Deadline/status/confirmation | Before/at/after boundary tests; BR; 05–06,11 |
| B08 | Correct returned applications | Partially implemented: Returned enum/comment only | Versioned return/edit/resubmit workflow | Persistent reasons/correction/resubmit | Full return/correction/approval loop; BR; 06–07,11–12 |
| B09 | View published results | Missing: result model/page without run/publication/access API | Owned published result/history query | Result/status/history page | Unpublished denial and ownership; BR; 09,11 |
| B10 | Commission reviews submitted applications/documents | Partially implemented: role-gated placeholder only | Queue/details/private file/version review | Queue and reviewer page | Role/status/access tests; BR; 07,12 |
| B11 | Commission approves applications | Missing: enum does not implement action | Reviewed-data approval transition/audit/concurrency | Approval confirmation | Invalid/stale transition tests; BR; 07,12 |
| B12 | Commission returns with mandatory comments | Missing: nullable comment not enforcement | Required meaningful reason and history | Required return dialog/feedback | Blank reason/review version/E2E; BR; 07,12 |
| B13 | Admin campaigns and stages | Partially implemented: entities/read views only | Authorized campaign/stage CRUD and valid periods | Campaign/stage editors | CRUD/reference/deadline validation; BR; 05,13 |
| B14 | Admin schools and programs | Missing | School/Program entities and CRUD | School/program management | Reference/permission tests; BR; 05,13 |
| B15 | Admin classes and capacities | Partially implemented: class/capacity constraint only | Class CRUD/campaign links/capacity rules | Class/capacity editor | Capacity/reference/concurrency tests; BR; 05,13 |
| B16 | Admin exam subjects | Missing: free-text subject only | Subject definitions/scales/CRUD | Subject management | Subject/range/reference tests; BR; 05,13 |
| B17 | Admin scoring formulas | Partially implemented: legacy two weights/strategy key only | Declarative versioned supported-formula CRUD | Validated formula editor | Schema/unknown key/version tests; BR; 05,08,13 |
| B18 | Admin commission accounts | Implemented and verified in Identity backend: admin-only create/list/details/status/role controls and last-admin guard | Admission administration consumes Identity account APIs; no duplicate account logic | Account management in 13 | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| B19 | Admin rankings | Missing: health/placeholder only | Run/inspect/failure/publish/history APIs | Distinct run and publication controls | Role/idempotency/publication E2E; BR; 09,13 |
| B20 | Genuine Strategy Pattern | Missing: StrategyKey is data, no strategies | Interface plus >=2 distinct DI-resolved strategies | Supported key/parameter selection | Exact decimal strategy tests; BR/ADR-005; 08 |
| B21 | Configurable different formula per class | Partially implemented: class→ScoreFormula FK only | Versioned configuration and class-specific scoring | Formula assignment/editor | Differing class scores/replay tests; BR; 05,08 |
| B22 | Only approved applications rank | Missing: no input filtering/ranking | Authoritative approved-only frozen snapshot | Eligibility/status feedback | Exclusion of every other status; BR; 07,09 |
| B23 | Ordered preferences, scores and capacities; applicant-proposing deferred acceptance | Missing: no algorithm | Proposal/displacement loop, one match/candidate, per-class comparator | Explain outcome/preference/status | Displacement, invariants, no blocking pairs, permutations; BR/TEST; 09 |
| B24 | Proposed tie order: score, Math, Bulgarian, grade descending, registration ascending | Missing: no comparator/grade/registration number | Versioned lexicographic policy; approval gate | Explain configured project-specific rule | Each tie level/precision/stable number; BR/ADR-006; 06,08–09 |
| B25 | Preserve existing approved policy; do not claim official law | Implemented and verified in documentation: existing proposal found, no approved detailed rule | Do not operationalize unapproved comparator | Policy wording from approved contract | Approval evidence/document review; ADR-006/AUDIT; 08–09,15 |
| B26 | Separate ranking execution and publication | Missing | Completed validated run then separate authorized publish | Separate confirmations/views | No prepublication leaks/failed-run publish; BR; 09,13 |
| B27 | Preserve snapshots and historical results | Missing: result rows lack run/snapshot/publication | Immutable inputs/results/versions/history | History and current publication context | Source-edit/rerun/history tests; BR; 09,11,13 |

## Engineering and security standards

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| E01 | Separate entity/DTO/request/response/interface/implementation files | Implemented and verified for migrated/new models: separate entity/DTO/request/response/interface/service files | Maintain one appropriately named model/interface/implementation per file | Split contracts/components as appropriate | File/architecture review; AGENTS/ARCH; 02 onward |
| E02 | Thin controllers; BLL business logic; DAL EF models/context/config/migrations | Implemented and verified for new services: API/BLL/DAL boundaries and thin controller graph tested | Complete actual domain services in later phases | — | Graph and code review; ARCH; 02 |
| E03 | Never expose EF entities in public responses | Implemented and verified for current reads: view models/internal API DTOs | Maintain explicit response mapping | Consume DTOs only | Serialization/contract tests; ARCH; all API phases |
| E04 | Strong types; no unnecessary abstractions/generic repositories | Partially implemented: typed models/services, unvalidated JSON cast | Purposeful contracts/interfaces only | Runtime validation alongside TS | Build/schema/review; ARCH/UI; 02–13 |
| E05 | Asynchronous database/network I/O | Partially implemented: EF reads/seed and fetch only | Async persistence/typed REST | Cancellable query/mutation calls | Cancellation/failure tests; ARCH/UI; 02–14 |
| E06 | Validate all backend inputs | Partially implemented: Identity validation and SQL constraints only | Request plus business validation | Matching helpful client errors | Negative/boundary tests; BR/TEST; 04–09 |
| E07 | Consistent ProblemDetails | Implemented and verified for new APIs: safe ProblemDetails, validation and correlation responses tested | Extend typed business error mapping when workflows exist | Bulgarian field/global mapping | Status/error-contract tests; ARCH/UI; 02 onward |
| E08 | Backend role and ownership enforcement | Partially implemented: role/scope/BLL checks, deactivation and immediate session revocation verified; application ownership later | Maintain direct-service enforcement; add resource ownership in domain phases | Guards and permission feedback | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| E09 | UTC storage and Europe/Sofia display | Requires refactoring: UTC-named fields, MVC displays UTC | Preserve explicit UTC semantics | Sofia/DST formatting and clear deadlines | DST/window tests; BR/UI; 05–13 |
| E10 | Decimal scores | Partially implemented: decimal columns, no calculator | Decimal strategies and documented rounding | Display server-calculated scores | Exact precision/rounding tests; BR; 08–09 |
| E11 | Never execute admin-provided code | Partially implemented: no execution exists, future formula editor absent | Allowlisted keys/declarative schema only | Structured editor | Unsafe expression/unknown-key rejection; BR; 05,08 |
| E12 | Never commit secrets, credentials or sensitive documents | Implemented and verified for current scope: ignored local secrets/private files, per-owner security generator/ACLs and build exclusions; no sensitive tracked paths | Maintain exclusions/private storage; actual container permissions remain a release gate | No tokens/PII in logs/artifacts | SQL/HTTP/native TLS evidence; AUTHENTICATION/ADR-014/PROGRESS; 04 and mapped later phases |
| E13 | EF migrations, not manual SQL initialization | Implemented and verified: explicit EF migration and applied history | Owned EF migrations and controlled jobs | — | Fresh/upgrade SQL tests; ARCH; 03 |

## Frontend quality

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| U01 | Professional educational SaaS; preserve branding or use fallback if absent | Partially implemented: existing coherent green/teal demo | Functional contracts | Preserve brand, strengthen real workflow design | Visual review/real actions; UI/ADR-009; 10–13 |
| U02 | Bulgarian UI; English code/contracts/technical docs/commits; Bulgarian academic docs | Partially implemented: Bulgarian demo, English standard Identity UI | English API contracts/error codes | Bulgarian pages/errors/a11y labels | Locale/text review; UI/REQ; 04,10–15 |
| U03 | Responsive mobile/tablet/desktop | Implemented but unverified: responsive CSS exists, no browser matrix | — | Full role layouts/tables/forms | 360/768/1440, zoom/browser evidence; UI/TEST; 10–14 |
| U04 | Role-specific navigation | Requires refactoring: MVC partial role links; React none | Role policies | Consistent role shells/guards | Role-route matrix; UI; 10–13 |
| U05 | Reusable components | Partially implemented: ServiceStatus/shared MVC layout only | — | Shared form/table/dialog/status/upload patterns | Component interaction tests; UI; 10 |
| U06 | Accessible forms | Missing for target workflows | Field-level validation contracts | Labels/errors/focus summaries | Keyboard/RTL/browser tests; UI; 10–13 |
| U07 | Professional data tables | Missing | Filter/sort/page APIs | Accessible meaningful tables/actions | Query/sort/pagination/a11y tests; UI; 12–13 |
| U08 | Consistent loading, empty and error states | Partially implemented: catalog states only | Stable errors and retry semantics | Shared states everywhere | Failure/retry/empty tests; UI; 10–13 |
| U09 | Confirmation dialogs | Missing | Idempotent/concurrent mutation rules | Consequential-action dialogs | Focus/cancel/confirm tests; UI; 10–13 |
| U10 | Toast notifications | Missing | Confirmed mutation responses | Bulgarian success/error feedback | No premature success assertions; UI; 10–13 |
| U11 | Real API dashboard statistics | Missing | Authorized owner-specific aggregates | Real counts/empty/error states | API provenance/access tests; UI; 11–13 |
| U12 | Every visible action functional; no fake stats/testimonials/decorative buttons | Partially implemented: retry works; future cards labeled, workflows absent | Implement endpoints before actions | Only functional/clearly explained actions | Route/action inventory and E2E; UI; 10–14 |
| U13 | Keyboard accessibility | Partially implemented: native controls/focus; no workflow checks | — | Skip/focus/keyboard/dnd alternatives | Full keyboard journeys; UI/TEST; 10–14 |
| U14 | Purposeful animations/feedback | Partially implemented: text status, no shared/reduced-motion convention | Real operation status | Pending feedback/reduced-motion transitions | Reduced-motion/pending state tests; UI; 10–13 |

## Documentation, Git, academic delivery and audit process

| ID | Supplied requirement | Status and observed evidence | Planned backend / infrastructure | Planned frontend | Verification / documentation / phase |
| --- | --- | --- | --- | --- | --- |
| D01 | Preserve existing name, working Stage 1 and user changes; inspect before implementing | Implemented and verified for audit: clean baseline, smoke passed, documentation-only scope | Safe extraction/import/regression gates | Retain demo until replacement | Diff/status/smoke; AUDIT/ADR-010; all |
| D02 | All nine permanent files; agents read first | Implemented and verified: Phase 00 files/links exist | Follow recorded standards | Follow UI standards | Links/consistency validation; AGENTS/PROGRESS; 00–15 |
| D03 | Record Phases 01–15 with status/features/tests/decisions/issues/commits; no false completion | Implemented and verified as planning records, not implementation | Incremental acceptance gates | Incremental role acceptance | Phase register validation; PLAN/PROGRESS; all |
| D04 | Small meaningful validated commits; no fabrication/backdating/reset/discard | Implemented and verified for current local history/scope | Commit validated steps | Same rule | Git diff/log/status; AGENTS/PROGRESS; all |
| D05 | No push without explicit authorization | Implemented and verified: user now explicitly authorizes validated commits/push after every phase; AGENTS preserves standing rule | Inspect remote/PR state and push intended changes; never force | — | Remote/PR/CI checks recorded per phase; PROGRESS; all |
| D06 | Exclude node_modules/bin/obj/.env/databases/secrets/uploads | Implemented and verified as Git/build exclusions: environment variants, private documents/backups/local settings covered; example remains trackable | Keep secrets/private/generated artifacts excluded | Exclude bundles/private artifacts | Ignore/tracked-path/build-context checks; INFRASTRUCTURE; 03 |
| D07 | Chapter 2 title and Bulgarian language | Missing; historical notes are not Chapter 2 | Actual code/revision evidence | Actual UI examples if relevant | Bulgarian **Глава 2. Проектиране и технологии** review; REQ; 15 |
| D08 | Chapter: actual system/layer architecture and service communication | Missing final chapter; target Mermaid exists only as plan | Actual owner/contracts/dependencies | Gateway route explanation | Delivered-revision checks; ARCH/chapter; 15 |
| D09 | Chapter: ER diagrams for all databases | Missing | Actual three EF models/keys | — | ER versus migrations review; chapter; 15 |
| D10 | Chapter: three UML use-case diagrams | Missing | Actual Candidate/CommissionMember/Admin actions | Actual role routes | UML versus permission/workflow matrix; chapter; 15 |
| D11 | Chapter: ranking algorithm and equal-score policy | Missing final chapter; proposal documented | Actual deferred acceptance/versioned policy | Explain published outcomes | Worked example versus tests; BR/chapter; 15 |
| D12 | Chapter: technology selection/justification | Missing final chapter; stack baseline documented | Supported stack/version rationale | Required frontend choices | Sources/version/build evidence; ADR/chapter; 15 |
| D13 | Chapter: Strategy justification and implementation | Missing | Actual interface/concrete strategies/DI examples | Actual configured editor if relevant | Real revision-linked code/test examples; chapter; 15 |
| D14 | Chapter: security/access control, relevant diagrams and real code examples | Missing | Actual auth/ownership/REST/storage controls | Actual role behavior | Code/diagram/claim consistency; chapter; 15 |
| D15 | Documentation reflects actual implementation | Partially implemented: Phase 00 target clearly separated; final chapter absent | Keep actual/planned facts distinct | Same for screenshots/actions | Review delivered revision and limitations; all docs; all |
| P01 | Inspect all implementation areas and academic/Git history | Implemented and verified: AUDIT inventories source/models/endpoints/config/docs/history | No migration in audit | Static inventory, runtime HTTP checks | Audit evidence; AUDIT; 01 |
| P02 | Restore/build/install/typecheck/test/Compose/migration baseline with exact honest results | Implemented and verified as audit: failures/skips separately recorded | Existing SQL/Identity/API checks | npm ci/build/configured+strict check | Backend/frontend/runtime/Docker ledgers; AUDIT/PROGRESS; 01 |
| P03 | Requirements classification and backend/frontend/test/doc mapping | Implemented and verified as this matrix | Owner and phase per requirement | Route inventory | Matrix completeness/links; this file; 01 |
| P04 | Safe reusable-code/entity/data migration and internal APIs; no shared DB | Implemented and verified as plan only | Owner table, staged import/rollback | Contract-preserving gateway transition | Migration rehearsal gates; ARCH/ADR-010; 01 plan,02–04 execution |
| P05 | Frontend branding/component/accessibility/responsive and complete page/route inventory | Implemented and verified as inventory; browser visual verification unperformed | Owner/API links | All target role routes and missing patterns | AUDIT inventory; UI; 01 plan,10–14 execution |
| P06 | Update four planning files/create audit+traceability; documentation commit; stop before Phase 02 | Implemented and verified: Phase 01 audit completed before explicit Phase 02 request | Phase 02 is now separately implemented; no audit-scope migration was hidden | No UI implementation | Required-file/diff/status checks; PROGRESS; 01 |
| L01 | Preserve academic enrollment-by-stage and notifications goals | Partially implemented: models/placeholders only | Admission owns enrollment; owner-local notices; explicit scope/rule gate | Conditional planned routes, no fake actions | Compatibility/decision and later workflow tests; ADR-011/PLAN; 01 decision,09/11–14 if required |

The legacy-extension row preserves earlier academic intent without claiming that every optional delivery decision has stakeholder approval. The equal-score approval, stage rules and other open decisions remain explicit acceptance gates in ADR, not requirements silently removed from this matrix.

## Phase 02 acceptance overlay

The Phase 01 audit remains a historical inventory. Current evidence: 19 solution projects, nine service layers, four executed test projects (14 tests), .NET 10 build/model/legacy-login regression, migrated demo/alias and frontend compatibility checks. Details and exact commands are recorded in IMPLEMENTATION_PROGRESS.md; protocol semantics and unimplemented producer operations are in [SERVICE_CONTRACTS.md](SERVICE_CONTRACTS.md). No JWT/application/review/scoring/ranking/publication requirement is credited as complete merely because its contracts compile. Candidate profile ownership follows the explicit Phase 02 request/ADR-012, superseding Identity-local atomic profile creation. Business-role migration and registration recovery remain Phase 04.

## Phase 03 acceptance overlay

Current suite: 18 passing tests with real SQL opt-in enabled. The newer Phase 03 rows supersede Phase 02 infrastructure statuses above. [INFRASTRUCTURE.md](INFRASTRUCTURE.md) maps the required database names, baseline models/migrations, eight runtime definitions/three initialization jobs, five networks, four volumes, exact route ownership, environment/production/SSMS settings, health/migration concurrency, startup and diagnostics. Local SQL/gateway/configuration evidence is verified; Docker image execution, container health/isolation/SQL-auth privileges/mount/restart retention remain explicitly unverified under the user's allowed Docker-unavailable clause. This is implementation closure with a carried deployment gate, not a passed full-stack runtime claim. No Phase 04 authentication/workflow is credited by infrastructure routing alone.

## Phase 04 scope and evidence

[AUTHENTICATION.md](AUTHENTICATION.md) maps the detailed Phase 04 contracts: persistence/roles (Identity DAL/initialization and migration tests), registration/provisioning/recovery (Identity BLL plus Admission profile API/DAL and SQL HTTP tests), sessions/passwords (Identity BLL/API and rotation/reuse/reset/expiry tests), cross-service JWT/scopes (technical defaults/gateway and HTTP/native TLS tests), administrator accounts (Identity administration API/BLL and permission/deactivation/last-admin tests), rate limits/CSRF/HTTPS (API/defaults and edge tests), environment-only development seeding (initialization/production exclusion tests), and operations (INFRASTRUCTURE/API guide/ADR-014). No auth requirement is satisfied by a mock response; the explicit failure injection only exercises recovery.

Backend Phase 04 verification does not mark the React auth UI, actual Stage 1 source-user import, ranking/domain producers, container/SMTP execution or Bulgarian Chapter 2 complete. Those remain mapped to their own phases and operational gates.
