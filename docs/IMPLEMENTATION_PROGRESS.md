# EduApply implementation progress

Last updated: 2026-12-10 (Europe/Sofia). Stage 2 submission deadline: **2026-12-18**. This file records facts and outstanding work, not planned features as completed functionality.

## Phase 00 baseline and inspection (historical)

- Initial Git branch: `microservices-starter`; HEAD: `d895092` (`Add React frontend and starter admission microservices`). The working tree was clean before Phase 00. No pre-existing AGENTS.md was found in the repository or inspected parent directories.
- Stage 1 is completed as documented in [Stage-1-checklist.md](Stage-1-checklist.md) and [Verification.md](Verification.md). Their 2026-11-03 checks are historical evidence, not rerun results.
- Seven .NET projects: Web/Services/Data/Models plus standalone Catalog/Applications/Ranking API starters. net8.0; SDK 8.0.425/latestPatch; EF/Identity packages and dotnet-ef 8.0.31. One existing combined Identity/admission DbContext and InitialCreate migration. No three-service API/BLL/DAL implementation yet.
- MVC cookie Identity and database-backed campaign reads exist. Application/preferences/documents/ranking/enrollment/administration pages are protected placeholders. Public Identity registration currently creates neither a Candidate role nor its profile. Legacy roles are Applicant, Committee and Administrator.
- Starter Catalog serves one explicitly labeled in-memory demo campaign. Applications and Ranking expose process health only. Frontend uses direct Vite proxy routes, not YARP; no authentication/business workflows there.
- Frontend manifest: React/React DOM ^19.3.1, TypeScript ~6.0.0, Vite ^8.3.6, plugin-react ^6.1.2. Lockfile resolves React 19.3.1, TypeScript 6.0.3, Vite 8.3.8, plugin-react 6.3.0. Explicit TypeScript strict mode is absent. Required Router/Tailwind/shadcn/query/forms/validation/dnd/charts/test libraries are not yet present.
- Existing green/teal styling and EduApply identity are preserved. No Compose, Dockerfiles, gateway, xUnit/Vitest/Playwright suite or completed Chapter 2 was found. Existing tools include local database setup and a Stage 1 HTTPS/Identity smoke script.
- Local tools observed: .NET SDKs 8.0.425 and 10.0.401; selected SDK 8.0.425; Node v24.20.0; npm 11.19.0; Docker CLI 29.8.2. CLI presence does not verify Docker daemon readiness, container resource capacity or SQL connectivity.
- Tracked-path check found no .env files, uploads, database files, node_modules, bin or obj paths. Local secret values were not read or printed. Builds generated only ignored outputs.

## Phase status register

Every row records status, actual features, evidence, decisions, unresolved issues and commits. Detailed acceptance criteria live in [DEVELOPMENT_PLAN.md](DEVELOPMENT_PLAN.md). Future phases remain Not started even when the baseline contains related skeletons.

| Phase | Status | Implemented features | Testing evidence | Decisions | Unresolved issues | Relevant commits |
| --- | --- | --- | --- | --- | --- | --- |
| 00 — Project initialization | Complete | AGENTS.md and eight engineering documents; README navigation; preliminary baseline inventory | Both baseline builds, documentation validator, manual consistency review and staged Git checks passed; documentation committed | ADR-001–009; tie policy proposed, version set pending | No Phase 00 blockers; implementation constraints below carry into Phase 01 | `6960bdf` — `docs: establish stage two engineering requirements`; completion record: `docs: record phase zero validation and completion` |
| 01 — Repository analysis | Complete | Verified source/dependency/route/data/UI inventory; audit and full traceability; owner/internal API map; safe extraction/import/rollback plan; supported-version selection | Restores/builds, configured and strict TS, SQL/migration checks, Stage 1 smoke and API/Vite checks passed; 115 requirement mappings/document checks and staged scope passed; no target test suites; Docker failures classified | ADR-008/010/011; inherited ADR-001–009 | No audit blocker; future environment/business gates recorded below | `a7b3076` — `docs: audit stage one implementation and define migration plan`; completion record: `docs: record verified phase one completion` |
| 02 — Multi-service and three-layer architecture | Complete | Nine service layers, shared HTTP conventions, typed internal contracts, gateway scaffold, moved frontend, migrated demo aliases, split legacy models and four test projects | Restore/build: 19 projects, 0 warnings/errors; 14 tests; real hosts/legacy smoke/frontend build/model consistency passed | ADR-008/012; profile ownership updated to explicit Phase 02 request | No Phase 02 blocker; new SQL/routing/auth/domain workflows remain later phases | 7c15e0d, 59e6b2f, d99ccf0, 1bfc257, 7818859, 24ad87c, 1606148; completion: `docs: record phase two architecture and verification` |
| 03 — Databases, Docker Compose and API Gateway | Complete under Docker-unavailable exception | Three owned EF baselines; locked migration jobs/runtime principals; Compose networks/volumes/images; same-origin YARP/Swagger | Config/overrides/topology, 19-project build, 18 tests, real LocalDB migrations/readiness and local routing/legacy smoke passed | ADR-013; explicit user runtime exception; standing commit/push authorization | Docker engine absent: image execution, container health/isolation/SQL-auth/volume permissions/restart persistence unverified | e54da95, 984d862, 64b09db, 37b303f, 501bb40, 81a01ef, 6e5512e, 7290742 |
| 04 — Identity and authentication | Complete for scoped API/development acceptance | Identity persistence/roles; Candidate registration and Admission provisioning/recovery; JWT/refresh/password flows; admin accounts; cross-service scopes/HTTPS | 19-project build, 28 tests including real SQL HTTP flows, actual native TLS/YARP/SQL restart persistence, legacy/frontend regression and Compose configuration passed | ADR-014; Admission profile ownership retained | Docker/Nginx/SQL-auth/volume and SMTP execution unverified; no automatic source-user cutover or React auth UI | 8557abe, e2b6d35, e806d3b, 78b7711, 4d6e512, 6c85d38; completion subject: `docs: record phase four authentication contracts and verification` |
| 05 — Administration backend | Complete for scoped backend/development acceptance | Seven SQL-backed admin resources, public operational catalog, versioned formulas, UTC stage gates, rowVersion/audit and ER source | 19-project build, 52 SQL-enabled tests, actual native HTTPS/YARP/SQL/Swagger, legacy/frontend regression and docs/config checks passed | ADR-015; Identity retains commission accounts | Docker runtime gate; actual scoring/snapshots/publication/Candidate workflows/UI remain later phases | 071b54c, 8bdb80d, 19ad2d0; completion: docs: record phase five administration contracts and verification |
| 06 — Candidate backend | Complete for scoped backend/development; review integration verified in 07 | Real own profile/drafts/results/preferences/private files/completeness/history; atomic submit/resubmit, immutable numbers and submission revisions | 19-project build, 63 SQL-enabled tests, actual native TLS/YARP/SQL/files/OpenAPI/restart, legacy/frontend/config/docs checks passed | ADR-016; explicit document/personal policy and five-state review chain | Real commission return/correction/resubmit/approval verified in 07; Docker runtime, scanning/retention operations and UI remain later work | b0a7191, a870ddc, 0fe2a03; completion subject: docs: record phase six candidate contracts and verification |
| 07 — Commission backend | Complete for scoped backend/development acceptance | Claimed review queue/details/private submitted files, approve/mandatory return, persistent reviews/history, real correction integration/dashboard and private live approved eligibility | 19-project build, 74 SQL-enabled tests, actual native TLS/YARP/SQL/files/deadline eligibility, legacy/frontend/config/docs checks | ADR-017; CommissionMember-only global submitted-campaign scope, no admin override; dual versions and live preflight eligibility | Docker runtime; production scanning/retention and audited stuck-review recovery; actual scoring/snapshot/ranking/UI later | 3753d96, b940ad1, 8896eec; completion subject: docs: record phase seven review contracts and verification |
| 08 — Strategy Pattern | Complete for scoped backend/development acceptance | Four distinct pure strategies, versioned registry/DI/calculator, mathematical formula validation and real Admin/Candidate/Commission previews | 19-project build, 111 SQL-enabled tests, actual trusted HTTPS/YARP/SQL/Ranking, legacy/frontend/config/docs checks | ADR-018; FinalOnly-v1, canonical maxima, explicit optional inputs and academic-only eligibility | Preserved invalid old formula maxima need corrected versions/new campaigns; actual run persistence/snapshots/publication, approved tie policy, UI and Docker runtime remain later | ba17099, 2d785ea, 6d68c53, 5f9ef7a; closing subject: docs: record phase eight GitHub synchronization |
| 09 — Ranking Service | Not started | Scoring engine and approved preflight exist; no allocation/snapshot/publication implementation | Not run | ADR-004/006 | Policy approval, frozen inputs, deferred acceptance, publication/history | None |
| 10 — Frontend foundation | Not started | None in this phase; React demo remains baseline | Not run | ADR-009; ADR-014 session protocol established | Strict mode, required libraries, gateway/auth client, accessible layouts | None |
| 11 — Candidate frontend | Not started | None | Not run | ADR-003/009 | API-backed candidate journey and responsive/E2E acceptance | None |
| 12 — Commission frontend | Not started | None | Not run | ADR-003/009 | Queue, private document review and decision workflows | None |
| 13 — Administrator frontend | Not started | None | Not run | ADR-005/006/009 | Real configuration/statistics, run/publication/history flows | None |
| 14 — Integration and quality assurance | Not started | None; historical Stage 1 checks are separate | Not run | All applicable ADRs | End-to-end, security, SQL/infrastructure, ranking and UI evidence | None |
| 15 — Chapter 2 and final delivery | Not started | None; Stage 1 notes are not Chapter 2 | Not run | Actual delivered ADRs required | Bulgarian chapter, actual ER/UML/code, final delivery evidence | None |

## Phase 08 scoring implementation and evidence (2026-12-10)

### Scope and preservation

Started from clean Phase 07 HEAD 326b0492d45e18625c23cad070db316388157e2f. Read the attached Phase 08 scope, permanent instructions/contracts and relevant configuration/Candidate/review/security code; fetched remote history and created codex/phase08-scoring-strategies. No user changes were discarded. Stopped only the chat-owned preview launchers/children for build/test verification; restoration is recorded below. Existing Stage 1 source/migrations/data, EduApply branding, frontend/package lock and dependency versions remain unchanged. No source-user cutover, implicit PR merge/deployment or Phase 09 implementation is performed.

### Delivered behavior and decisions

- Ranking BLL owns IScoreCalculationStrategy, four deterministic database-independent implementations, exact key/implementation-version ScoreStrategyResolver, IScoreCalculationService/ScoreCalculationService, shared ScoringMath and ScoreRoundingPolicy. DI registers the four implementations; no central calculation switch. A test-only fifth QuadraticTestStrategy proves extension without changing the engine. The attached minimum of three supersedes earlier planning's minimum of two.
- WeightedExams sums raw weighted academic values; NormalizedWeightedExams takes a fixed-weight normalized average on a configured output scale; ExamAndGrade adds raw exams and normalized grade points; SpecializedProgram scales its designated mandatory entrance exam to 0..100, keeps other exams raw and applies a raw-scale entrance threshold. Exact project examples: Technology 370/440, Language 380/440, specialized 330/400 with entrance 16 on 0..20, raw weighted 540/640 and normalized 379.55/500. They are illustrative project formulas, not official regulations.
- Structured results carry canonical/unrounded total, human-readable formula, weighted terms/coefficients, formula/family/strategy/policy versions, application/class/revision identities and validation/academic eligibility issues. Required missing/invalid inputs have no total; optional terms remain null/OmittedOptional, never invented recorded zeros. Normalized denominator keeps every configured weight. Below a threshold gives a valid score but academically ineligible result; AcademicInputsOnly never establishes approval/allocation eligibility.
- FinalOnly-v1 uses decimal throughout, no explicit intermediate rounding, then one final round to 0–4 places with configured ToEven/AwayFromZero. Unsupported key/implementation/policy/rounding parameters fail; raw/mixed/special maximum must equal the canonical theoretical maximum, normalized maximum is the canonical scale. Future comparisons/persisted totals must use that canonical value. Admission input/scale/coefficient/threshold precision is decimal(10,4), formula maximum decimal(12,4); Phase 09 persistence contract is decimal(18,4), with no score-result table/persisted ranking score claimed here.
- Admission owns subjects and immutable formula definitions. Create/update and campaign activation call Ranking's authoritative mathematical validator, failing closed on outage without unchecked saves or a local calculator. Formula families retain their old rows and class assignments. Additive migration 20261210140031_ScoreStrategyConfiguration adds implementation/policy versions and nullable entrance metadata/FK, permits optional components and replaces the SQL two-key allowlist with structural constraints. Existing old maxima such as 200 for raw 100+6 remain preserved and produce maximum_score_mismatch/null total. Correct through a new version/new campaign for frozen assignments; no silent historical rewrite, database deletion or Down migration.
- Thin Admission preview controller/BLL implements Admin POST /api/admin/formulas/preview for unsaved examples, GET /api/admin/formulas/strategies, own Candidate GET /api/applications/{id}/score-preview and authorized Commission GET /api/commission/applications/{id}/score-preview, plus versioned aliases. Candidate Draft/Returned uses current recorded data; other states and all staff views use an actual saved submission. Optional selected class/submission revision is validated. Ownership/staff scope and explicit Administrator denial apply. Responses report observed rowVersion/application/submission revision and change no state.
- Admission's new independent typed ScoreCalculationClient calls private Ranking batch/validate/catalog producers under the dedicated ranking.scores.preview scope. API/BLL both enforce scope; JWTs, reverse eligibility credentials and public /internal paths cannot call it. Batch response identities/order/versions are checked. Input preparation holds an owning shared read lock released before HTTP; formula validation inside a write transaction remains stateless and must never callback Admission. Ranking receives no PII/account data/document bytes. Existing bounded pinned HTTPS/cancellation/no automatic write retries are retained. The unused flat preview scaffold is replaced; future result/snapshot scaffolds remain unimplemented.
- Initialize-ScoringSecurity.ps1 adds only separate Admission caller/Ranking recipient material, preserving existing signing/session/provisioning/review credentials and ACLs, rejecting custom/partial client setups without overwrite. Base setup invokes it; native helpers map the new client to Ranking TLS 7203. Values are never printed/committed. Required JSON numeric score members now reject absent fields rather than defaulting to zero.
- ADR-018, score-strategy.md and actual strategy-class-diagram.puml document interface/concrete classes/resolver/calculator/formula/context/DI and exact examples. Permanent requirements/rules/architecture/plan/audit/trace/testing/frontend/service/security/infra/Candidate/Commission guidance and Admission ER source are updated. Source PlantUML relationships/class names are reviewed against code; no unavailable local PlantUML renderer or rendered-image validation is claimed. Final Bulgarian Chapter 2 remains Phase 15.

### Exact executed checks and outcomes

Dotnet commands use `. ./tools/Use-LocalDotNet.ps1` (SDK 10.0.405, net10.0/Microsoft dependencies 10.0.16 unchanged). SQL-enabled tests set EDUAPPLY_TEST_SQL_SERVER to `Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=True;Connect Timeout=5`. Disposable test SQL/files are cleaned; only clearly synthetic native development data is retained. Native and full-suite verification are deliberately separate to avoid the documented absent-upstream test interference.

| Exact command / check | Observed result |
| --- | --- |
| `dotnet build EduApply.sln --no-restore --nologo -v quiet` | Exit 0; all 19 projects, zero warnings/errors |
| `dotnet ef migrations add ScoreStrategyConfiguration --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build` | Exit 0; additive four-column/FK/index/check changes reviewed, existing rows/migrations retained |
| `./tools/Initialize-ScoringSecurity.ps1` and repeat | Exit 0; first adds new scoped material, repeat preserves matching material; no secret values printed |
| Initial scoring unit test run | One expected-fixture total was incorrectly written 550 rather than hand-calculated 540; corrected the test expectation. The algorithm already returned 540. Follow-up scoring cases and final full suite pass; no failure waived |
| `dotnet test EduApply.sln --no-build --no-restore --nologo -v minimal` with explicit SQL | Final exit 0: Admission 17, Identity 1, Ranking 29, Integration 64 = **111 passed, zero failed/skipped**. Ranking has 27 new tests and Integration 10 new ScoringPreviewTests |
| Strategy tests | Every concrete example, Technology versus Language, entrance scale/threshold, raw versus normalized grade semantics, ToEven/AwayFromZero boundaries, no intermediate rounding, optional/missing/zero, invalid scales/duplicates/keys/versions/policy/coefficients/maxima, academic threshold, resolver duplicates/extension, cancellation and scoped adapter/direct-engine consistency pass |
| Real SQL/HTTP scoring integration | Unsaved no-persistence Admin, authoritative save rejection/catalog, class-specific pinned versions, roles/ownership/direct internal scopes/Swagger/required JSON score, real return/correction/resubmit current versus saved data, optional submission input, entrance scale20, legacy invalid maximum without rewrite, unavailable Ranking without fallback/unchecked save and HTTP/direct calculator equivalence pass. Pure scoring also succeeds with Ranking SQL readiness absent |
| `python -X utf8 tools/verify_phase8.py` | Exit 0; real trusted HTTPS/YARP/SQL migrations, Candidate workflow/private files/submission/replay, Admission restart persistence, all four unsaved strategies/exact totals, selected-class Candidate and frozen Commission previews, immutable formula versions, scoped internal calls, cross-owner/role denial and Swagger pass. Test-owned hosts stopped |
| `dotnet ef migrations has-pending-model-changes --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build` | Exit 0; no model drift |
| Read-only AdmissionDb `sqlcmd` history/table count | All five owned migrations applied, including ScoreStrategyConfiguration; 17 business/profile tables; no new ranking score table |
| Read-only master `sqlcmd` disposable database count | Zero EduApplyPhase03/Phase04 disposable databases remain after the final SQL suite |
| `python tools/verify_phase2.py` | Exit 0; original Stage 1 HTTPS/Identity/password/roles/cookie/antiforgery/campaign smoke and real Web/API/YARP/Vite demo/health/private-route/OpenAPI compatibility pass; only test-owned hosts stopped |
| `npm --prefix src/frontend run build` | Exit 0; TypeScript and Vite production build pass; frontend and lockfile unchanged |
| `docker compose config --quiet` and `python tools/verify_compose.py` | Each exit 0; declared topology, migration gates and credential isolation validate without expanded secrets |
| `docker info --format '{{.ServerVersion}}'` | Exit 1; dockerDesktopLinuxEngine pipe absent. Container images/Nginx/SQL-auth/network/volume/runtime persistence remain unverified |
| `python -m py_compile tools/verify_phase4.py tools/verify_phase6.py tools/verify_phase8.py` | Exit 0; updated native configuration/driver/score verifier compile |
| `python tools/verify_documentation.py` | Exit 0; 25 Markdown files, UTF-8/links/anchors/tables and all 115 unique baseline requirement IDs; final post-progress validation follows before commit |
| `git diff --name-only 326b049 -- src/EduApply.Data src/frontend` | Empty; original Stage 1 data/migrations and complete frontend untouched |

### Limits, readiness and Git

Phase 08 scoped backend acceptance is satisfied. Older inconsistent metadata requires explicit corrected versions/new campaigns for frozen assignments. Math/transport/current-versus-saved previews are verified; no allocation run, persisted-score round trip, ranking snapshot/hash or published result exists yet. Phase 09 must use this calculator/policy and full immutable approved input/configuration snapshots, obtain the still-proposed tie-policy approval, and decide stage carry-over/publication privacy/optional enrollment-notice scope. Role UI, final Bulgarian Chapter 2, production scanning/retention/backups/source cutover, SMTP and Docker runtime remain their own gates. The conservative owning configuration lock has not been load-benchmarked.

Fresh PR #5 inspection: open/unmerged draft stacked on Phase 06, no comments/reviews to fix. Phase 08 will be a separate draft stacked on its Phase 07 base; no merge is inferred. Validated commits: ba17099 (four-strategy engine, DI, private producers and unit/extension tests), 2d785ea (owning Admission schema/configuration/previews and scoped security setup), and 6d68c53 (real SQL/HTTP/native scoring and authorization verification). Final normal push/remote verification follows. The completion entry's own commit uses exact subject `docs: record phase eight scoring contracts and verification`; resolve its hash afterward. Stop after Phase 08.

### Phase 08 GitHub synchronization and restored preview

Documentation/evidence completion resolved to **5f9ef7a9da1949ef53dde0b157a67c45083e98fd** (`docs: record phase eight scoring contracts and verification`). Normal branch push succeeded; git ls-remote matches that SHA, local/remote ahead-behind is 0/0, and the working tree was clean before this closing note. [Draft PR #6](https://github.com/Dimitar-Iliev-ops/EduApply/pull/6) is open/unmerged and stacked on Phase 07 #5. Its description records final 111-test/HTTPS/SQL scope and the dependency/legacy/Docker limits. Prior PR #5 has no comments/reviews to fix. The push workflow query at the completion SHA returned zero runs; local verification is not remote CI evidence. No implicit merge, force-push or deployment occurred.

Restored the chat-owned Identity/Admission/Ranking/gateway launchers and Vite preview hidden, retaining their tracked process IDs only in ignored local state. Actual trusted HTTPS gateway readiness, operational campaigns and Swagger return 200; anonymous Candidate/Commission score-preview calls return 401 and the public internal score path returns 404. Gateway OpenAPI declares Bearer JWT on all three public preview actions. Frontend home/demo catalog/application health return 200. No secret values/private documents or generated artifacts are staged/committed. Source PlantUML validation matches all 23 declared types to actual source; a diagram render is not claimed. Final documentation validation passes across 25 Markdown files and all 115 baseline requirement IDs.

This closing note uses exact subject `docs: record phase eight GitHub synchronization`; resolve its own hash from Git after commit. Its normal push and final status/remote check follow. Phase 08 is complete for the requested backend scope; Phase 09 remains Not started and is not authorized by completion.

## Phase 07 commission implementation and evidence (2026-12-10)

### Scope, preservation and decisions

Started from clean Phase 06 HEAD bc9ec04ef1a4333ff572fe273f64c979578db895; read the Phase 07 attachment, permanent documents and implemented Candidate/Identity/configuration/security code. Created codex/phase07-commission-review after fetching remote history. Phase 05/06 draft PRs remain unmerged; no implicit merge is authorized. Stopped only the preview launchers/child hosts created by this chat and preserve their scripts/settings for restoration. Existing Stage 1 source/data/migrations, EduApply branding, frontend/package lock and dependencies remain preserved. No Phase 08, source cutover, ranking execution/publication or deployment is implemented.

ADR-017 adopts CommissionMember-only scope covering all saved submitted applications from activated campaigns, including archived history for reading; no school/campaign assignments exist. Draft/unsubmitted evidence is excluded, and Administrator has no reviewer override. Starting review exclusively claims one submitted revision; only its authenticated reviewer may decide. Deactivated/stuck claims have no implicit takeover; a future explicit audited recovery policy is an operational gate. Return requires an open correction window as well as review time, so candidates are not returned work after correction closes.

### Implemented functionality

- ApplicationReviews stores external reviewer ID, exact application/submission revision, InProgress/Completed status, nullable approval/return decision, comment, UTC start/completion and SQL rowVersion. Unique application/revision and composite submission FK preserve earlier decisions; the additive 20261210131238_CommissionReviews migration adds the table, snapshot alternate key and saved-name computed column. No original schema/migration/data is deleted.
- Thin commission controllers/separate requests/DTOs/BLL/DAL expose all seven requested APIs, protected document access and versioned aliases. Live CommissionMember and BLL scope/ownership apply independently of the gateway. Queue filters campaign/stage/status/UTC submission range/saved candidate name/registration/reviewer/search with deterministic allowlisted sorting, SQL count/paging and overflow-safe offsets. Dashboard reports actual scoped submitted/pending/under-review/approved/returned counts and recent persisted review activity.
- Details and private files come from saved submissions, never current editable corrections/profile values. Historical soft-removed files are available only when an actual submitted revision references their saved metadata/hash. Unsubmitted replacement guesses are 404. Staff/Candidate file reading and validation share the same BLL implementation; content is no-store/nosniff/sandboxed and remains outside public hosting/Git.
- Start Submitted → UnderReview; assigned reviewer approve UnderReview → Approved or return → ReturnedForCorrection. Require expected application and review rowVersions, exact UTC windows and meaningful 10–1000-character return comments. Review/state/history/non-sensitive audit commit together under the owning exclusive SQL application lock. Competing claims/decisions/stale versions/duplicate approvals conflict, rather than silently overwrite. Shared read batches keep split-query counts/evidence/history coherent; read graphs do not reuse tracked write-state snapshots after transaction release.
- Candidate own /api/applications/{id}/reviews and history expose persistent return reasons. Real correction/resubmission creates a new immutable submitted revision/new review while preserving previous comments/files/reviews/snapshots and registration number. Approved content stays locked. This actual API integration closes Phase 06's cross-phase gate, not merely a seeded future-review fixture.
- Candidate submit, approval and eligibility share completeness rules over current or explicitly frozen input; approval checks physical document hashes. A shared preview-input factory supplies typed academic/class/formula-version input for 08 without a fake calculator.
- Private GET /internal/v1/ranking-eligibility and Ranking-owned typed AdmissionEligibilityClient use a new dedicated admission.eligibility.read credential. Require active locked campaign, matching stage/reached ranking time, current Approved status and actual Completed/Approved review of that exact saved revision. Exclude every other status and an unsupported Approved flag without review evidence; revalidate selected data/files and fail the whole page on inconsistency. Output excludes personal/security data and explicitly says isSnapshot=false. Actual consistent ranking input/configuration snapshots remain 09.
- Initialize-ReviewSecurity.ps1 adds only Ranking's new client and Admission's hash/scope/pin to private existing owner files; preserves old keys/sessions/provisioning material and ACLs, verifies idempotence and rejects custom/partial client setups rather than overwriting them. Base security setup invokes it for new/existing setups. No values are displayed/committed.
- Updated rules/status transitions, architecture/ADR-017, project/plan/audit/trace/service/security/infrastructure/frontend/testing guidance and README. COMMISSION_REVIEWS.md contains exact routes, policy, five implemented use-case descriptions and limits; Admission ER source includes the real review/snapshot relation and computed saved name. Bulgarian Chapter 2/role UI remain later phases.

### Exact executed checks and corrections

Dotnet commands use `. ./tools/Use-LocalDotNet.ps1` (SDK 10.0.405, net10.0/Microsoft dependencies 10.0.16 unchanged). Tests set EDUAPPLY_TEST_SQL_SERVER to `Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=True;Connect Timeout=5`; unique generated test databases/files are cleaned with existing guards. No Stage 1 migration/seed/import command is run.

| Exact command / check | Observed result |
| --- | --- |
| `dotnet build EduApply.sln --no-restore --nologo -v quiet` | Exit 0; all 19 projects, zero warnings/errors; final build after read-tracking hardening also passed |
| `dotnet ef migrations add CommissionReviews --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build` | Exit 0; reviewed additive one-table/computed-column/key migration; explicit completed-decision NOT NULL check hardened before release; existing migrations retained |
| `./tools/Initialize-ReviewSecurity.ps1` | Initial public-certificate loading attempt failed before any write; corrected to X509CertificateLoader.LoadCertificateFromFile. First successful run adds only scoped eligibility material; second returns existing matching material preserved; no private values printed |
| `dotnet test tests/EduApply.Integration.Tests --no-restore --filter FullyQualifiedName~CommissionReviewTests --nologo -v minimal` | First run: seven pass, one queue test 500 due to SQL translation of filtering/sorting a constructed record. Moved filtering/sorting to a SQL-translatable scalar projection and materialized DTOs after paging. Follow-up nine tests passed; a tenth corrupt-approval/scope case then passed in final full suite |
| `dotnet test EduApply.sln --no-build --no-restore --nologo -v minimal` with explicit SQL | Final exit 0 after Swagger metadata fix: Admission 17, Identity 1, Ranking 2, Integration 54 = 74 passed, zero failures/skips. Earlier 73-test suite passed after no-tracking read hardening; the additional security-schema test raises the final total to 74 |
| First full-suite overlap with native verifier | 72 pass/one existing absent-upstream gateway readiness assertion fails (expected 503, actual 200 because real native upstreams were running). Classified as harness/environment interference; stopped native-owned hosts and reran all 73 successfully. No failed check waived or API readiness weakened |
| Commission SQL HTTP cases | Role/BLL/Candidate/Administrator/anonymous denial, documented submitted scope and draft/unactivated exclusions, queue filters/sorts/extreme paging, full saved-evidence inspection, real return/correction/resubmit/new approval, immutable prior comments/snapshots/number, reviewer claim/dual-version/duplicate conflicts, exact review/correction closes, historical/unsubmitted replacement files, corrupt-evidence approval failure, scoped dashboard counts, private typed approved-only eligibility and every unapproved status exclusion all pass |
| `python -u tools/verify_phase7.py` | First complete run exit 0: real Candidate registration/profile/draft/results/grade/preferences/private upload/preview/submit/replay and Admission restart persistence, then actual trusted HTTPS/YARP commission queue/details/files/start/return/required comment/correction/resubmit/approval/history/roles/dashboard/OpenAPI and private scoped approved eligibility after real UTC boundaries. Test-owned hosts stopped |
| Final native repeat after read-tracking hardening | Exit 0; complete real Candidate/staff/correction/approval/private eligibility workflow passed again with final review logic before the later documentation-only OpenAPI metadata fix, including real UTC boundary waits; test-owned hosts stopped |
| `dotnet ef migrations has-pending-model-changes --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build` | Exit 0; no model drift, including final model |
| Read-only AdmissionDb `sqlcmd` history/table/review counts | All four owned migrations present; 17 business/profile tables; first native run retained two review rows and one Approved application. Counts are synthetic persistence evidence, not dashboard fixtures |
| Read-only master `sqlcmd` disposable database count | Zero EduApplyPhase03/Phase04 disposable databases remain after the final SQL suite |
| `python tools/verify_phase2.py` | Exit 0; original Stage 1 HTTPS/Identity/password/roles/cookie/antiforgery/campaign smoke, real Web/API/YARP/Vite hosts and health/demo/private-route/OpenAPI compatibility pass; only test-owned hosts stopped |
| `npm --prefix src/frontend run build` | Exit 0; TypeScript and Vite production build pass; existing UI and lockfile unchanged |
| `docker compose config --quiet` and `python tools/verify_compose.py` | Each exit 0; declared topology/credential isolation/migration gates validate without expanded secrets |
| `docker info --format '{{.ServerVersion}}'` | Exit 1; dockerDesktopLinuxEngine pipe absent; no image/Nginx/container/SQL-auth/network/volume runtime success claimed |
| `git diff --name-only bc9ec04 -- src/EduApply.Data src/frontend` | Empty; original Stage 1 data source/migrations and complete frontend untouched |
| `python tools/verify_documentation.py` | Exit 0; 24 Markdown files, UTF-8/links/anchors/tables and all 115 unique requirement IDs |
| `python -m py_compile tools/verify_phase6.py tools/verify_phase7.py` | Exit 0; reused native verification driver and phase extension compile |
| Final Development Swagger verification | Found missing inherited Bearer scheme metadata, added per-operation user/internal credential schemes without changing authorization; corrected one nullable-document compiler error, then final build/74 tests passed. Native schema/401/404/preview checks verify protected user Bearer, distinct internal scheme and anonymous public reads |
| Tracked/pending path inspection | No private/generated/environment/database/key/candidate-content paths; intentional .env.example placeholder allowed |

### Limits, readiness and Git

The Candidate and Commission backend acceptance journey is implemented with real SQL/file/authenticated HTTP operations and the Phase 06 cross-phase correction gate is closed. Review scope is explicitly global across activated-campaign submissions, not school/campaign-assigned. Only CommissionMember decides, and only its current claim; stuck/deactivated claims require a future audited recovery operation. No implicit Administrator takeover, rejected/withdrawn/reversed state or multi-stage carry-over is invented.

Internal eligibility is live approved preflight, not a Ranking snapshot/run/publication. Phase 08 may consume saved academic/formula-version preview inputs to implement actual strategies and breakdowns; it is not started. Phase 09 must freeze approved inputs/configuration/capacities/versions/hash consistently and obtain the still-proposed tie-policy approval before real ranking. Role React screens, final Bulgarian Chapter 2, source-data cutover and Docker/SMTP/scanning/retention/coordinated backup execution remain their own gates. Shared owning locks and per-page file hashing are conservative, not a proven throughput target.

Validated commits: 3753d96 (review schema/stores/read consistency), b940ad1 (commission/eligibility APIs, shared validation/files/preview input and security setup), 8896eec (SQL/HTTP/private-file/native lifecycle tests), 2b2ce55 (Development Swagger bearer metadata and contract test). Normal push created origin/codex/phase07-commission-review; remote SHA matched the implementation/test head. [Draft PR #5](https://github.com/Dimitar-Iliev-ops/EduApply/pull/5) is stacked on Phase 06 #4; it must be retargeted in dependency order after separately authorized merges. Final documentation synchronization follows. Existing Phase 06 draft PR #4 is open/unmerged and has no comments/reviews to fix. No force-push, implicit merge/deployment or Phase 08 work.

The completion/evidence commit uses exact subject `docs: record phase seven review contracts and verification`; resolve its hash afterward. Its final push and synchronization record follow; never invent a self-referential hash.

### Phase 07 GitHub synchronization and restored preview

Documentation/evidence completion resolved to d8d24f44844a5ae8b3dff348fdab825d6d52b232 (`docs: record phase seven review contracts and verification`). Normal push, fresh fetch and git ls-remote match that SHA; ahead/behind 0/0 and working tree clean before this closing note. [Draft PR #5](https://github.com/Dimitar-Iliev-ops/EduApply/pull/5) is open/unmerged and stacked on Phase 06 #4; description now reflects the final 74-test/OpenAPI scope. The push workflow query returned zero runs; local verification is not remote CI evidence.

Restored native Identity/Admission/Ranking/gateway and Vite preview. Gateway readiness, operational campaigns, Swagger, frontend home/demo catalog/application health return 200. Actual HTTPS OpenAPI confirms user Bearer JWT requirements, distinct scoped internal credentials and anonymous public reads; anonymous commission access is 401 and public internal access is 404. Schema metadata fix does not alter runtime permissions. No production documentation or deployment is enabled.

This closing note uses exact subject `docs: record phase seven GitHub synchronization`; resolve its own hash from Git after commit. Its normal push and final status/remote check follow. Phase 06's real review integration gate is closed; Phase 08, automatic merging/deployment and unavailable container runtime checks were not performed.

## Phase 06 candidate implementation and evidence (2026-12-10)

### Scope and preservation

Started from clean Phase 05 HEAD 6543dd6121854ab46deeb850674cac288392166f on codex/phase05-admission-administration; read the Phase 06 attachment, permanent instructions/contracts and relevant code. Created codex/phase06-candidate-workflow. Stopped only the preview processes owned by this chat while rebuilding; later restored them. Existing Stage 1 source/data/migrations, EduApply branding, frontend/package lock and dependencies remain preserved. No Phase 07 implementation, implicit PR merge, source-data cutover or deployment occurred.

### Delivered Candidate scope

- Extended CandidateAdmissionProfile (existing CandidateProfiles table) with birth/address/revision/rowVersion, immutable subject semantics and own idempotent GET/PUT. Basic names/email/optional phone come from Identity's existing scoped authenticated HTTPS typed lookup, extended on producer/consumer together. No peer database reference or candidate account-identity override.
- Added Application, ExamResult, ApplicationPreference, ApplicationDocument, ApplicationStatusHistory and ApplicationSubmissionSnapshot in individual entity/configuration files. Additive migration 20261210124502_CandidateApplications adds six tables, global bigint registration sequence and profile columns/alternate keys without deleting existing data/history. Same-campaign composite FKs, distinct/contiguous preference positions, unique subject/results, profile/campaign uniqueness, bounded decimal fields and SQL rowVersion support real persistence. Registration numbers are assigned at draft creation, unique/immutable across corrections; gaps are allowed.
- Dedicated Candidate API/BLL/DAL files expose all fifteen required routes and versioned aliases, with Candidate/live-session/ownership enforcement, strong DTOs and ProblemDetails. Gateway protects new namespaces while preserving exact public health compatibility routes. Own list/details/history/completeness and active public configuration support preparation through Development Swagger.
- Full-list academic/preference replacement validates configurable exam/grade scales, precision, required formula/eligibility inputs and active same-campaign classes. Reorder deletes/reinserts in one owning transaction; no committed intermediate gap or transient position collision. Typed ApplicationScorePreviewInput builder prepares Phase 08 without a fake calculator.
- Protected PDF/PNG/JPEG multipart files validate plain filenames, MIME/signatures, category/count/size. GUID object paths, SQL metadata/hashes, no public static hosting, authenticated no-store/nosniff/sandboxed preview and conservative age-delayed orphan/history retention use the existing private volume. Never-submitted removed draft files can age out; historical submitted objects are retained pending a real retention policy. Actual staff access is reserved for 07.
- Explicit Draft → Submitted → UnderReview → Approved/ReturnedForCorrection; corrections resubmit to Submitted. Only Candidate transitions are implemented in 06. All content endpoints enforce active campaign/current rowVersion/editable status/server UTC window. Submission independently checks personal/academic/document/preference completeness and atomically records frozen personal/results/preferences/document metadata, status history and audit. Persisted requestId/command/source-rowVersion makes concurrent identical retries safe. Later profile edits cannot rewrite submission evidence. Ranking outcomes remain separate from approval history.
- ADR-016 and CANDIDATE_APPLICATIONS.md record the project-specific EducationCertificate and required personal-information policies, exact timing/retry/storage semantics, API contracts and limits. Updated permanent instructions, business rules, architecture/requirements/plan/audit/trace/service/frontend/infrastructure/testing guidance, README and actual Admission ER source.

### Executed verification

Commands ran from the repository root using `. ./tools/Use-LocalDotNet.ps1` where dotnet is used (SDK 10.0.405, net10.0/Microsoft dependencies 10.0.16 unchanged). SQL-enabled tests set EDUAPPLY_TEST_SQL_SERVER to `Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=True;Connect Timeout=5`. Disposable test databases have exact generated names/suffixes and cleanup guards; Stage 1 is never a migration target.

| Exact command / check | Observed result |
| --- | --- |
| `dotnet build EduApply.sln --no-restore --nologo -v quiet` | Exit 0; all 19 projects, zero warnings/errors; final build after multipart/lookup/immutability corrections also passed |
| `dotnet ef migrations add CandidateApplications --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build` | Exit 0; reviewed additive six-table/profile/sequence migration; original migrations untouched |
| `dotnet test tests/EduApply.Integration.Tests --no-restore --filter FullyQualifiedName~CandidateApplicationTests --nologo -v minimal` | Initial exit 1 during test compilation: incorrect test DbSet names and xUnit analyzer usage; corrected. Later minimal run reached 8 passed/1 failed due to test using canSubmit instead of actual canSubmitNow; corrected before final full run |
| `dotnet test tests/EduApply.Integration.Tests --no-restore --filter FullyQualifiedName~CandidateApplicationTests --nologo -v quiet` | First executable run exit 1: 4 passed/5 failed, all valid-upload conflicts. Removed premature GUID initialization so EF tracks new document rows as inserts; validated in subsequent full suite |
| `dotnet test EduApply.sln --no-build --no-restore --nologo -v minimal` with explicit SQL environment | Final exit 0: Admission 17, Identity 1, Ranking 2, Integration 43 = 63 passed, zero failures/skips |
| New CandidateApplicationTests / ApplicationStateMachineTests | Ten real HTTP/SQL/file cases plus state-policy test pass: own profile/draft/duplicate/concurrent edits, ranges/grade/precision/missing required inputs, transactional reverse ordering/foreign/inactive classes, exact deadline and correction edges, all locked alternative endpoints/cross-owner denial, retry concurrency/frozen personal revisions, private/hostile files/count/size/category/hash and orphan/history retention |
| `python -u tools/verify_phase6.py` | Final exit 0. Owned Identity/Admission/Ranking dev migrations/initialization each exit 0; trusted TLS/YARP/SQL/files registration/profile/draft/results/grade/preference reverse/multipart/preview/validation/submit/replay/immutability/OpenAPI pass. Admission restart retains submission/snapshot/registration number/private document bytes. Test-owned hosts stopped |
| Native OpenAPI first run / correction | First run reached successful private upload/preview, then failed multipart metadata assertion. Added explicit Consumes(multipart/form-data), rebuilt, reran the complete native tool successfully. No failed check was waived |
| `dotnet ef migrations has-pending-model-changes --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build` | Exit 0; no model drift |
| Read-only `sqlcmd` queries of AdmissionDb migration history/sys.tables/counts | All three owned migrations present; 16 business/profile tables; four profiles, two awaiting personal completion; one submitted synthetic application and one immutable submission snapshot. No personal values queried or printed |
| Read-only `sqlcmd` disposable database count in master | Zero EduApplyPhase03/Phase04 disposable databases remain |
| `python tools/verify_phase2.py` | Exit 0; original Stage 1 HTTPS/Identity/password/roles/cookie/antiforgery/campaign smoke, real Web/API/YARP/Vite hosts, health/demo compatibility and private route/OpenAPI distinctions pass; test-owned hosts stopped |
| `npm --prefix src/frontend run build` | Exit 0; TypeScript and Vite production build pass; existing UI and lockfile unchanged |
| `docker compose config --quiet` and `python tools/verify_compose.py` | Each exit 0; declared topology/credential isolation/migration gates validate without expanded secrets |
| `docker info --format '{{.ServerVersion}}'` | Exit 1; dockerDesktopLinuxEngine pipe absent. No container image/Nginx/SQL-auth/network/volume/runtime success claimed |
| `git diff --name-only 6543dd6 -- src/EduApply.Data src/frontend` | Empty; Stage 1 data source/migrations and complete frontend remain unchanged |
| `python tools/verify_documentation.py` and `python -m py_compile tools/verify_phase6.py` | Exit 0; 23 Markdown files, UTF-8/links/anchors/tables and all 115 unique requirement IDs; native verifier compiles |
| Restored native preview / public schema inspection | Gateway readiness/public campaigns/Swagger, frontend home/demo catalog/application health all return 200. Actual multipart File schema resolves to string/binary; RowVersion/Category string fields are present. No private file or credential is public |

### Acceptance limits and handoff

The requested Candidate backend scope is verified with real persistence and no mandatory mock operations. The existing plan's actual reviewer-return/correction/resubmit/approval integration gate remains open until Phase 07: returned-state tests deliberately seed future reviewer output and do not claim that staff endpoints exist. Accordingly, the phase register records Candidate scope verified with cross-phase integration open rather than unconditional phase completion. Phase 07 should reuse the state machine, snapshots/history/root revision and protected file subsystem, adding explicit authorized staff access and mandatory reviewer reasons.

Document policy (required EducationCertificate, optional SupportingDocument, ten current files, 5 MiB) and birth/address/previous-school requirements are explicit project choices rather than legal claims. Signature checks are not malware scanning/full parsing. Production retention/scanning/coordinated backup operations remain unresolved; current historical bytes are conservatively retained. Docker's missing engine continues to block container/non-root volume/network/SQL-auth/restart gates; native restart evidence is distinct. Global owning write-lock throughput is conservative and unbenchmarked. Genuine strategies/preview scores, ranking snapshots/algorithm/publication, React role workflows, source-data import and Bulgarian Chapter 2 remain later phases. The tie policy remains proposed/unapproved.

### Commits and GitHub

Validated commits: b0a7191 (schema/persistence), a870ddc (Candidate APIs/BLL/private storage/internal account contract), 0fe2a03 (SQL/file/state/native HTTPS verification). Normal push created origin/codex/phase06-candidate-workflow and remote SHA matched 0fe2a03897821ceaf29daf136606b57b81c2438d. Checked open PRs: only Phase 05 draft #3 existed, remains unmerged/mergeable and has no comments/reviews to fix. Created [draft PR #4](https://github.com/Dimitar-Iliev-ops/EduApply/pull/4) stacked on Phase 05's branch; merge its dependency and retarget to main only when separately authorized. No force-push or implicit merge.

This documentation/evidence commit uses exact subject `docs: record phase six candidate contracts and verification`; resolve its hash afterward. Final synchronization follows and records the actual hash; no self-referential hash is invented. Preview services have been restored; no Phase 07 work started.

### Phase 06 final synchronization

Documentation/evidence completion resolved to ef1b8fccf9828745f0150aa9622648e57ee855e8 (`docs: record phase six candidate contracts and verification`). Normal push, fresh fetch and git ls-remote match that SHA; ahead/behind 0/0 and working tree clean before this closing note. [Draft PR #4](https://github.com/Dimitar-Iliev-ops/EduApply/pull/4) is open, mergeable, unmerged and stacked on Phase 05 #3. Its head matches the documentation commit. Push workflow query returned zero runs; local verification is not remote CI evidence. The tracked-path check allows the intentional placeholder .env.example and finds no secret/private/generated artifacts. Stage 1/frontend diff remains empty.

This closing note uses exact subject `docs: record phase six GitHub synchronization`; resolve its own hash from Git after commit. Its normal push and final status/remote check follow. Native preview remains restored. Phase 07, reviewer integration, container runtime verification, implicit merge and deployment were not performed.

## Phase 05 administration implementation and evidence (2026-12-10)

Initial revision 83ff326 on main after the explicitly authorized PR #2 merge; working tree clean. Read the attached Phase 05 scope, permanent documents and current Admission/legacy models. Created codex/phase05-admission-administration. Stopped only the preview processes created by this chat before rebuilding locked assemblies; retained existing source, databases, secrets, branding and user files. No Phase 06 work was started.

### Delivered configuration backend

- Added AdmissionCampaign, AdmissionStage, School, EducationalProgram, SchoolClass, ExamSubject, ScoreFormula, ScoreFormulaComponent and AuditLog in separate DAL files/Fluent configurations. The additive 20261210083057_AdmissionConfiguration migration adds nine tables and preserves CandidateProfiles/baseline history. Code/sequence/version indexes, range/UTC checks, rowVersion and Restrict FKs enforce relationships. A composite program/school FK prevents cross-school class mismatches at database level.
- Separate BLL services and thin controllers implement real GET/list/detail, POST and PUT for all seven required admin resources, with exact gateway aliases and owner-versioned paths. API and BLL require live Administrator identity; no user-supplied actor/role is trusted. Paging/filter/search/allowlisted sort execute in SQL. Immutable formula PUT returns a new row/ID/version; class assignments do not move automatically. Identity retains commission-account ownership.
- Campaign Draft/Active/Archived transitions validate complete active configuration. Activation freezes campaigns/stages/classes/capacities/assignments and associated school/program configuration; archive retains history. This conservative guard protects future applications/assignments without pretending a Ranking snapshot already exists. Actual snapshots and run/publication lifecycle remain Phase 09.
- Configurable exam/grade subjects, exact decimal coefficients/precision, eligibility subject thresholds, required ordered formula components, allowlisted strategies/rounding and version-family uniqueness are validated. Referenced input codes/scales/types cannot change; required inputs/definitions cannot be deactivated into an invalid graph. No executable expressions or temporary scoring engine were introduced.
- TimeProvider drives derived stage states and exact boundaries: submission [open,close), correction [review open,correction deadline), review [review open,review close), inclusive ranking/publication timing gates. Chronology/overlap/sequence checks and strict UTC ISO JSON validation reject invalid, local/unqualified or non-string timestamps. Publication timing never publishes results. Sofia DST/boundary tests pass.
- SQL application locking/local transactions make validation, entity writes and non-sensitive field-name audit records atomic. Actor/resource/operation/UTC/correlation are retained; stale edits and duplicate/reference conflicts return ProblemDetails without exposing EF entities or private details. No deletion API exists.
- Operational public campaign/date/school/program/class/subject/formula pages/details read SQL, expose only active referenced configuration, and omit candidate/profile/audit/rowVersion data. Configured capacity is not presented as a fabricated remaining-seat statistic. The existing React demo alias/branding remains unchanged; missing operational database configuration returns 503 rather than samples.
- Updated AGENTS, requirements, architecture/ADR-015, business rules, development plan, frontend guidance, audit delta, traceability, service/infrastructure/testing contracts and README. ADMISSION_ADMINISTRATION.md defines exact APIs/rules/limits; diagrams/admission-er.mmd reflects all ten owned domain/profile entities and external identity values without cross-service FKs.

### Actual verification

Commands use the pinned local SDK 10.0.405/Microsoft 10.0.16. No dependency or runtime upgrade occurred. SQL tests use an explicit isolated Windows-auth server setting; tokens/passwords/private settings were never printed.

| Command/check | Result |
| --- | --- |
| dotnet build EduApply.sln --no-restore --nologo -v quiet | Exit 0; all 19 projects, zero warnings/errors |
| dotnet ef migrations add AdmissionConfiguration --project src/services/Admission/EduApply.Admission.DAL --startup-project src/services/Admission/EduApply.Admission.API --no-build | Exit 0; reviewed additive migration only |
| dotnet test EduApply.sln --no-restore --nologo -v quiet with EDUAPPLY_TEST_SQL_SERVER | Exit 0: Admission 16, Identity 1, Ranking 2, Integration 33; 52 passed, zero failures/skips |
| New administration integration cases | Direct API/BLL administrator-only checks; all resource CRUD/persistence; invalid references/capacity/ranges/UTC/precision; duplicate code scope and composite SQL FK; incomplete/late activation; exact clock gates; concurrent formula versions; pinned/frozen history; public privacy/activation/archival filters; safe paging/sort; atomic audit/correlation all passed |
| Existing migration/authentication suite | Real SQL migration concurrency/replay/profile retention and Identity registration/session/reset/authorization regressions passed with the expanded Admission model; temporary databases cleaned safely |
| python -u tools/verify_phase5.py | Exit 0; owning development migrations/initialization applied, actual HTTPS/YARP login and seven admin resources, activated public details, immutable class edits, new formula version visibility, Swagger and internal denial passed; test-owned services stopped |
| Development AdmissionDb inspection | InitialBaseline plus AdmissionConfiguration applied; ten domain/profile tables plus EF history (11 tables). Synthetic smoke configuration/admin persist deliberately; source Stage 1 is untouched |
| dotnet ef migrations has-pending-model-changes --no-build for Admission | Exit 0; no model drift |
| python tools/verify_phase2.py | Exit 0; original Stage 1 HTTPS/Identity/password/roles/cookies/antiforgery/campaign smoke plus Web/API/YARP/Vite demo compatibility passed; regression-owned processes stopped |
| npm --prefix src/frontend run build | Exit 0; TypeScript and Vite production build pass; UI/lockfile retained |
| docker compose config --quiet and python tools/verify_compose.py | Exit 0; topology/security configuration validated without expanded secrets |
| docker info --format ServerVersion | Exit 1; dockerDesktopLinuxEngine pipe missing. No image/Nginx/container/SQL-auth/volume runtime success claimed |
| dotnet list EduApply.sln package --vulnerable --include-transitive | Exit 0; no vulnerable packages reported by configured sources |
| Read-only temporary SQL database count | Zero EduApplyPhase03/Phase04 disposable test databases remain |
| git diff --name-only 83ff326 -- src/EduApply.Data src/frontend/package-lock.json | Empty; legacy data source/migrations and frontend lockfile unchanged |
| python tools/verify_documentation.py and Python compile check | Exit 0; 22 Markdown files, UTF-8/links/anchors/tables and all 115 unique requirement IDs; native verifier compiles |

The first full implementation build/SQL suite passed (50 tests); two additional activation/relational-scope cases and malformed timestamp coverage then passed in the final 52-test run. Native verification required no mock administration responses. TestServer uses real ASP.NET/SQL but not physical TLS; the separate native smoke establishes actual TLS/gateway behavior. No coverage percentage or production certification is claimed.

### Limits and handoff

Docker engine unavailability still blocks container image/Nginx/SQL-auth/non-root volume/network/restart verification. Native evidence does not replace those checks. Synthetic development admin credentials/configuration remain ignored/private or clearly synthetic in the owned development databases; no production defaults were added. Local preview processes are restored after verification; no unrelated process was stopped.

The schema reserves WeightedExams/NormalizedWeightedExams and rounding/max-score metadata only. Phase 08 must implement genuine strategies and mathematical normalization/maxima/missing-input semantics. Phase 09 must align reserved Ranking DTOs with structured components, retain actual input/class/formula snapshots and add real run/publication checks; the proposed tie policy remains unapproved. Candidate submission/correction/review must combine the documented clock flags with ownership/completeness/status checks in Phases 06/07. Actual Stage 1 account/data cutover remains explicit, not performed here. Admin frontend/Chapter 2 remain their own phases.

Validated implementation commits: 071b54c (schema/persistence), 8bdb80d (admin/public APIs), 19ad2d0 (SQL/HTTPS verification). The documentation completion commit uses exact subject docs: record phase five administration contracts and verification; resolve its hash afterward. Feature commits were pushed normally to the new codex branch. Final documentation/GitHub synchronization follows; no force-push, implicit merge/deployment or Phase 06 work is authorized by this phase.

### Phase 05 GitHub synchronization and restored preview

Documentation completion resolved to 23d3b447c28e0cad2e3e6cb3d6710b2b95d3788a (docs: record phase five administration contracts and verification). Normal push published all four schema/API/test/documentation commits to codex/phase05-admission-administration. git ls-remote matched that SHA, ahead/behind was 0/0 and the intended working tree was clean. Created [draft PR #3](https://github.com/Dimitar-Iliev-ops/EduApply/pull/3) against main with final scope, 52-test/native TLS evidence and operational limits. Push workflow query returned zero runs; no remote CI success is claimed.

The user's network-retry request was verified: fresh Git fetch/ls-remote/push succeeded and NuGet returned HTTP 200. Docker still fails because its local Linux-engine pipe is absent, independently of internet connectivity. Restored frontend, compatibility catalog, gateway readiness and operational public campaigns all returned HTTP 200; preview processes remain running for the user.

This closing note uses commit subject docs: record phase five GitHub synchronization; its actual hash is resolved after commit and its normal push/status check follows. No merge, force-push, deployment or Phase 06 work occurred.

## Phase 04 implementation and actual evidence (2026-12-10)

Initial revision 91e2d33 on microservices-starter, clean working tree. Read the attached Phase 04 scope, permanent instructions and project documents. Implemented only Identity/authentication and its required minimal Admission provisioning/security/infrastructure prerequisites. No Phase 05 domain administration, React account UI, ranking or source-user import was performed.

### Delivered behavior

- Identity API → BLL → DAL implements the requested account/profile/role/refresh/audit entities, EF configuration and additive `20261210064558_IdentityAuthentication` migration. It retains the earlier baseline and source Stage 1 migrations/data. Unique normalized email and refresh hashes, bounded account models and Restrict relationships are enforced. Built-in Identity hashes passwords and provides lockout/reset tokens.
- Canonical roles initialize idempotently; Applicant/Committee merge into Candidate/CommissionMember while preserving memberships/claims/password hashes. Synthetic legacy-target login tests pass. Unknown roles stop for explicit reconciliation. Optional env-only admin/commission seeds run only in Development, including migration jobs; no default passwords/public privileged registration exist.
- Public registration rejects role/unknown fields, creates only Candidate, durably records pending provisioning, and confirms an authenticated Admission-owned profile before 201/session eligibility. SQL locks/unique subject make retries/concurrent provisioning idempotent. Explicit failure returns 503; retry/login and a 30-second durable-state recovery worker reconcile partial failure without reactivating disabled users.
- Login/me, five-minute RS256 JWTs, hashed seven-day absolute refresh families, rotation/reuse revocation, logout and password change/reset are real SQL-backed operations. Secure HttpOnly Strict __Host- cookies, ASP antiforgery, HTTPS and sensitive rate limits are enforced. Reset tokens expire after 30 minutes and are single-use; default delivery is disabled, native development can use a private outbox, SMTP delivery is not configured/verified.
- API/BLL administrator permission checks protect paging/filter/details, commission creation, status and permitted role replacement. Candidate privilege conversion is denied. Global/per-user SQL locks retain the last active administrator. Password/status/role changes revoke all account sessions. No credential/hash/stamp/token internals are serialized.
- All owners/gateway verify JWT signature/issuer/audience/expiry and live account/version/session state. Typed scoped authenticated HTTPS backchannels fail closed; recipient hashes/scopes are separate per caller. Nginx/gateway/internal TLS, Identity-only private signing key and persisted encrypted Identity keys are configured. Generated private material is ignored, ACL-protected and excluded from Docker builds. Actual native TLS and restart recovery pass; container execution remains unverified.
- [AUTHENTICATION.md](AUTHENTICATION.md) records exact endpoints, validation, browser protocol, recovery, authorization, key/credential operations and limitations; ADR-014 explains the decisions. Current architecture, business rules, frontend guidance, plan, traceability, audit delta, infrastructure, tests, requirements, README and AGENTS references were updated.

### Commands and verified results

All .NET commands selected SDK 10.0.405/Microsoft 10.0.16 with `. ./tools/Use-LocalDotNet.ps1`. Local test SQL uses explicit Windows authentication; no secret values were printed.

| Command/check | Actual result |
| --- | --- |
| `dotnet restore EduApply.sln --nologo -v quiet` | Exit 0; new Microsoft.AspNetCore.Authentication.JwtBearer 10.0.16 resolves with the existing supported stack |
| `dotnet build EduApply.sln --no-restore --nologo -v quiet` | Exit 0, all 19 projects; 0 warnings/errors |
| `dotnet ef migrations add IdentityAuthentication --project src/services/Identity/EduApply.Identity.DAL --startup-project src/services/Identity/EduApply.Identity.API --no-build` | Exit 0; reviewed additive migration preserves baseline Identity tables/history |
| `dotnet test EduApply.sln --no-build --nologo -v quiet` with EDUAPPLY_TEST_SQL_SERVER explicitly set | Exit 0; Identity 1 + Admission 4 + Ranking 2 + Integration 21 = 28 passed, 0 failed/skipped |
| SQL HTTP integration | Real ASP.NET pipelines/Identity/SQL, Candidate/profile/duplicate/invalid/escalation/internal denial, recovery, JWT/signature/issuer/audience/expiry/live revocation across owners, refresh/reuse/concurrency/logout, admin/last-admin, password change/reset/expiry/single use, safe serialization, HTTPS/CSRF/rate-limit correlation, legacy-role merge/login and production seed exclusion passed |
| `./tools/Initialize-Security.ps1` | Exit 0; generated private owner-scoped TLS/signing/service credentials under ignored .local/security without displaying values; repeat preserves existing material |
| `python -u tools/verify_phase4.py` | Exit 0 after harness corrections; owner --migrate applied IdentityDb/AdmissionDb/RankingDb, gateway/three owners readiness 200, actual TLS provisioning/register/login/me 201/200, candidate admin denial 403, public internal denial 404/direct denial 401, Identity restart/session refresh/logout/live revocation passed; owned processes stopped |
| Read-only local sqlcmd migration/role inventory | IdentityDb has InitialBaseline + IdentityAuthentication and exactly Administrator/Candidate/CommissionMember; separate AdmissionDb/RankingDb and original EduApplyStage1 remain |
| Read-only sys.databases disposable-prefix count | 0 EduApplyPhase03/Phase04 temporary databases remain after xUnit cleanup; synthetic native verification accounts intentionally remain in the owned development databases |
| `python tools/verify_phase2.py` | Exit 0; preserved Stage 1 real HTTPS/Identity/password/roles/secure-cookie/antiforgery/campaign smoke plus Web/API/YARP/Vite/catalog regression passed; audit-owned processes stopped |
| `npm --prefix src/frontend run build` | Exit 0; TypeScript build and Vite 8.3.8 pass; frontend UI/lockfile retained |
| `docker compose config --quiet` and SSMS/Production override config commands | Exit 0; generated ignored owner env files used without displaying expanded secrets; Production override applies to migration jobs too |
| `python tools/verify_compose.py` | Exit 0; five networks/five volumes, three SQL owners/migration gates, no public SQL ports/API migration credentials, scoped HTTPS and Identity-only signing key validated without printing secrets |
| `docker info --format '{{.ServerVersion}}'` | Exit 1; dockerDesktopLinuxEngine pipe absent. No container/Nginx/image/SQL-auth/volume runtime success claimed |
| `git diff --name-only 91e2d33 -- src/EduApply.Data/Migrations src/frontend/package-lock.json` | Empty: original migration files and frontend lockfile unchanged |
| `git fsck --no-reflogs --no-dangling` after local ref repair | Exit 0; source/working branch history intact |
| `dotnet ef migrations has-pending-model-changes --no-build --project ... --startup-project ...` for all three owners | Exit 0 each; no migration model drift |
| `dotnet list EduApply.sln package --vulnerable --include-transitive` | Initial scan found Microsoft.Bcl.Cryptography 10.0.2 via JWT dependencies; explicitly pinned patched 10.0.16, then rebuilt/retested. Final scan exit 0: no vulnerable packages reported by configured sources |
| `python tools/verify_documentation.py` | Exit 0; 21 Markdown files, UTF-8/local links/anchors/table widths and all 115 unique traceability rows validated |
| Python compile / PowerShell parser / security setup replay | Exit 0; verification scripts compile, authentication environment helper parses, existing private security material preserved |

Intermediate failures were corrected before acceptance: initial request `nameof` compile errors; MVC record-property validation metadata and disposed RSA signature-provider caching caused new-flow failures (request classes and noncached signing providers fixed these); the first native harness used the wrong content root, and a premature rebuild collided with harness-owned DLL locks. Harness working directories/cleanup/health parsing and explicit direct internal transport were fixed. Subsequent build, full SQL suite and native run passed. These were implementation/verification issues, not retained environmental exemptions.

### Limits and next-phase gates

- The Docker Linux engine remains unavailable. Actual image execution, Nginx TLS routing/forwarding, non-root bind/named-volume permissions, SQL-auth privileges/isolation and container restart persistence are unverified deployment gates carried from Phase 03. Native TLS/LocalDB is distinct evidence.
- SMTP delivery is unconfigured/unverified; the API explicitly makes no delivery claim. Private development outbox files contain sensitive reset tokens and remain outside Git/web roots. Native synthetic verification accounts remain in development stores; no candidate documents or secrets were committed.
- Stage 1 remains usable and unchanged. Actual source-user/profile import, duplicate/orphan repair, original-user new-service login tests and deliberate cookie/JWT cutover are still required before retiring it; Phase 04 did not silently migrate real users. The tested canonical-role merger operates only in the owning target database.
- Frontend authentication/CSRF/single-flight integration belongs to Phase 10. Static scoped credential/key rotation is operational/manual; no OAuth/OIDC interoperability, automatic key rotation, distributed rate-limit store or production certification is claimed. Identity live-check availability/latency is an explicit architectural tradeoff.
- Phase 05 is Not started. Its domain administration can use the completed Identity account APIs without duplicating account/role logic. Continue only on a new Phase 05 instruction.

### Git and repository recovery

Git fetch initially failed because one Codex checkpoint reference and origin/microservices-starter contained 41 zero bytes each. The actual branch/HEAD and GitHub head were valid and matched 91e2d33. Preserved both invalid files under ignored .local/git-ref-recovery, removed only those unusable references from the ref namespace, and fetched the remote-tracking ref normally. Fetch then passed with ahead/behind 0/0; full reachable-object integrity check passed. No source/user change, branch history, database or valid checkpoint was reset/discarded.

The final dependency scan identified a real transitive advisory, [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg). JWT dependencies resolved Microsoft.Bcl.Cryptography 10.0.2 despite the patched runtime. An explicit 10.0.16 reference in technical defaults follows Microsoft's patched version without changing the existing .NET major version. Full build/28 SQL-backed tests were rerun successfully after the pin; native TLS/restart verification also passed after the pin and final advisory scan exited 0 with no vulnerable packages reported by configured sources.

Validated commits: 8557abe (`feat: add identity persistence and shared security policies`), e2b6d35 (`feat: implement secure registration and session lifecycle`), e806d3b (`feat: secure gateway and internal identity communication`), 78b7711 (`fix: retain correlation metadata on authentication rate limits`), 4d6e512 (`fix: pin patched cryptography dependency for jwt authentication`). The documentation completion commit is referenced by exact subject `docs: record phase four authentication contracts and verification`; its hash is resolved afterward, not fabricated. Final staged/document checks and normal GitHub synchronization are recorded by the closing operation. PR #2 has no comments or review threads at inspection; no merge is authorized.

### Phase 04 GitHub synchronization

Documentation completion resolved to **6c85d38217b19de2de5e385ce3bb5a23a8accc64** (`docs: record phase four authentication contracts and verification`). Normal push published all six Phase 04 implementation/security/document commits; git ls-remote matched that exact SHA and ahead/behind was 0/0 with a clean intended working tree. Updated existing [PR #2](https://github.com/Dimitar-Iliev-ops/EduApply/pull/2) title/body to the final infrastructure/Identity scope, 28-test/native TLS/SQL evidence and explicit remaining limits. Inspection found no PR comments/review threads. Workflow query returned zero push runs for this head; no remote CI success is claimed.

This synchronization entry is committed as `docs: record phase four GitHub synchronization`; resolve that closing commit from actual Git output rather than inventing a self-referential hash. Its final push/status check follows. No force-push, PR merge, source-data deletion, deployment or Phase 05 work occurred.

## Phase 03 implementation and actual evidence (2026-12-09)

Initial revision 0880182; working tree was clean. Read the attached Phase 03 scope and current instructions/architecture/Phase 02 implementation. The user explicitly requires commits and pushes after every phase; AGENTS.md now preserves that standing authorization, while excluding secrets/generated/private data and any implied PR merge/deployment.

Phase closure uses the user's explicit clause: **“If Docker execution is unavailable, clearly record which runtime checks remain unverified.”** Implementation and available checks are complete; the container release gates below are unverified, not waived or reported successful. Phase 04 remains Not started.

### Implemented foundation

- IdentityDb, AdmissionDb and RankingDb have distinct SQL instance definitions, contexts, design-time factories, Fluent baseline configurations, InitialBaseline migrations and snapshots. Identity tables and the admission profile boundary are the migrated baseline; Ranking deliberately has no invented run/score entities before later phases. Original Stage 1 database and migrations remain unchanged.
- Owner --migrate jobs use explicit owning admin/runtime connections and SQL session locks across initial database creation, EF migration and login setup. Five bounded startup connection attempts; no automatic HTTP write retries. Runtime SQL principals have data roles, no schema privileges and denied history writes; actual container SQL-auth creation/permissions are not yet runtime-verified.
- Compose defines eight long-running service definitions plus three one-shot jobs, five networks and four persistent volumes. No default SQL host ports. APIs/jobs join only their own SQL network; gateway/frontend join none. API startup waits for migration completion; later services wait for readiness. Admission files remain private and unmounted in Nginx. Supported base manifests are digest-pinned; image execution remains unverified.
- Nginx same-origin API proxy and native Vite use YARP. Exact public catalog/read/auth routes prevent anonymous access to arbitrary nested resources. Protected candidate/commission/admin/ranking routes deny access pending Phase 04; internal URLs are never forwarded. Development Swagger UI/owner OpenAPI are excluded in Production. Trusted forwarding, correlation, body limits and finite proxy timeouts are configured.
- .env.example contains placeholders. A local ignored .env was generated with six distinct credentials without displaying values; no secret was committed. Git/build ignores now cover environment variants, local secret files, private uploads/documents and database backups. Optional SSMS ports bind to localhost only; production override separates environment/edition settings. README and INFRASTRUCTURE.md explain startup, URLs, migrations, diagnostics, safe stop/down, overrides and troubleshooting.

### Backend, migrations and routing verification

All .NET commands used SDK 10.0.405/Microsoft 10.0.16 via `. ./tools/Use-LocalDotNet.ps1`.

| Command/check | Actual outcome |
| --- | --- |
| `dotnet restore EduApply.sln` | Exit 0; added design-time/Swagger UI dependencies resolve |
| `dotnet build EduApply.sln --no-restore` | Exit 0; all 19 projects, 0 warnings/errors |
| `dotnet ef migrations add InitialBaseline --project src/services/{Owner}/EduApply.{Owner}.DAL --startup-project src/services/{Owner}/EduApply.{Owner}.API --context EduApply.{Owner}.DAL.{Owner}DbContext --output-dir Migrations` | Exit 0 for Identity, Admission and Ranking, each with its own migration/designer/snapshot |
| `dotnet ef migrations has-pending-model-changes --no-build --project src/services/{Owner}/EduApply.{Owner}.DAL --startup-project src/services/{Owner}/EduApply.{Owner}.API` | Exit 0 for all three owners; no model drift |
| `dotnet test EduApply.sln --no-build --no-restore --verbosity minimal` with EDUAPPLY_TEST_SQL_SERVER set to the local Windows-auth SQL test server | Exit 0: Identity 1, Admission 4, Ranking 2, Integration 11; total 18 passed, 0 failed/skipped |
| Real SQL integration test | Created three unique EduApplyPhase03 databases, ran two concurrent initializers per owner, verified one applied migration/no pending/model drift/Restrict deletes, positive SQL readiness, UTC/profile uniqueness and row retention on initializer replay/reopen; deleted only exact generated test databases |
| `SELECT COUNT(*) ... sys.databases WHERE name LIKE N'EduApplyPhase03_%'` through local sqlcmd | 0 temporary test databases remain; no source database was deleted |
| Focused GatewayRoutingTests rerun after tightening exact public paths | 3 passed; public/auth rewrites, correlation, protected nested resources/internal denial and Production documentation exclusion |
| `dotnet list EduApply.sln package --include-transitive --vulnerable` | Exit 0; no package vulnerability reported by configured sources; not a security certification |
| `npm --prefix src/frontend run build` | Exit 0; TypeScript/Vite 8.3.8; lockfile/branding preserved |
| `python tools/verify_phase2.py` | Exit 0; actual Web/three APIs/YARP/Vite hosts and original Stage 1 HTTPS/Identity/campaign/role/cookie/antiforgery smoke passed; frontend compatibility paths now traverse YARP |

SQL test connection used local Windows authentication and uniquely generated test database names, not target deployment databases or the source fixture. The opt-in SQL test is explicitly skipped when its environment variable is absent. Native schema/row-readiness/replay evidence does not establish container restart persistence, network isolation or SQL-auth privileges. Logs stay ignored; fixture credentials were not printed. Audit-started processes were stopped by the regression harness.

### Compose and environment verification

| Command/check | Actual outcome |
| --- | --- |
| `docker compose config --quiet` | Exit 0 |
| `docker compose -f docker-compose.yml -f docker-compose.ssms.yml config --quiet` | Exit 0 |
| `docker compose --env-file .env.example -f docker-compose.yml -f docker-compose.production.yml config --quiet` | Exit 0; placeholders used for configuration-only production validation |
| `python tools/verify_compose.py` | Exit 0; five networks/four volumes, owning-only membership, no public SQL ports/API migration credentials, completion gates and reserved proxy addresses outside the dynamic pool |
| Registry manifest requests to MCR/Docker Hub | All five base digests verified and pinned; no image pull/build success implied |
| `docker info --format '{{.ServerVersion}}'` | Exit 1; dockerDesktopLinuxEngine pipe unavailable |
| `docker compose up --build --detach` | Exit 1; same unavailable engine, no successful container startup |
| `docker compose ps --all` | Exit 1; engine unavailable, actual service/health state cannot be inspected |
| Git/build exclusion and legacy source checks | .env/environment variants/private documents/backups ignored; .env.example remains trackable; original migration diff against 0880182 empty |

**Remaining unverified runtime gates:** image build/platform/entrypoint execution; all eight running container health states and three job exit codes; actual database network/credential isolation and SQL-auth least privilege/history denial; non-root Admission mounted file permissions; real Nginx/container routing/forwarded headers/body limits; row/document persistence through normal container restart. INFRASTRUCTURE.md lists the required follow-up. No Docker volumes were removed and no running deployment is claimed.

### Decisions and commits

ADR-013 records the owner-local migration/credential design and explicit runtime exception. e54da95: database/migration foundations; 984d862: YARP routing; 64b09db: Compose/images/persistence; 37b303f: verified digest pinning/private build exclusions; 501bb40: exact anonymous route hardening; 81a01ef: preserve existing local configuration on repeat setup (PowerShell syntax checked). Validation passed across 20 documentation/instruction files for UTF-8, local links/anchors, Markdown tables and 115 unique requirement rows, with Phase 04+ unchanged; Python syntax/original migration preservation checks also passed. The completion commit uses subject `docs: document phase three infrastructure and runtime limits` rather than a fabricated self-hash. Final staged scope/whitespace and normal GitHub push accompany completion; no force-push, merge or Phase 04 implementation is authorized implicitly.

### Phase 03 final hardening and GitHub synchronization

Final review made runtime role membership assignment explicitly guarded/idempotent in all three owner initializers (7290742). The solution rebuilt with zero warnings/errors and the native SQL migration regression passed again. This remains integrated-auth schema/replay evidence; actual container SQL-auth principal creation/permissions are still unverified.

Normal push published the seven main Phase 03 commits through 6e5512e; remote head matched 6e5512e1f1ef90a68f5f4df675d2487b8456c40f and ahead/behind was 0/0. Updated existing [PR #2](https://github.com/Dimitar-Iliev-ops/EduApply/pull/2) with the final database/Compose/gateway scope, 18-test evidence and explicit Docker runtime exception. GitHub check-run list was empty, so no remote CI success is claimed. Final hardening and this synchronization note are pushed by the closing operation; the note uses commit subject `docs: record phase three GitHub synchronization` rather than its own future hash. No force-push, PR merge, source-data deletion or Phase 04 work occurred.

## Phase 00 evidence

Executed 2026-12-09 using the current working tree and existing restored dependencies:

| Check | Result and limitation |
| --- | --- |
| Repository file inventory, README/all existing docs, solution/project references, backend/frontend/tooling inspection | Completed; baseline facts and target gaps recorded above and in architecture |
| `git status --short`, branch and recent log inspection | Initial working tree clean on microservices-starter at d895092 |
| `dotnet build EduApply.sln --no-restore` | Passed; seven projects built; 0 warnings, 0 errors; selected SDK 8.0.425 |
| `npm --prefix frontend run build` | Passed; TypeScript build and Vite 8.3.8 production build; no target UI workflows implied |
| Runtime lifecycle verification | Microsoft sources checked; .NET 8 support ended 2026-11-10; ADR-008 records justified upgrade work |
| Inline Python documentation validator (`python -` with a PowerShell here-string) | Passed: nine required files, all local Markdown links/anchors, balanced code fences, 16 phase plans/register rows, AGENTS reading links and core requirement coverage; manual consistency review also completed |
| `git diff --check` | Passed; Git reported only automatic LF/CRLF normalization notices |
| `git diff --cached --check` and exact staged-file comparison | Passed; only the nine required files and README were staged; no application, dependency or schema changes |
| Local documentation commit and `git status --short` | `6960bdf` created successfully with the requested subject; working tree clean immediately afterward; this completion-only update is committed separately |

No clean restore, database migration, live Identity smoke, API browser journey, container startup, test coverage measurement or target business-suite execution was performed in Phase 00. No application, dependency, schema, seed, runtime pin or user-secret changes were made.

Phase 00 acceptance is satisfied. Phase 01 is ready to start with the baseline and unresolved constraints below; it remains Not started. No remote push was performed. The completion record uses its commit subject because a commit cannot contain its own final hash; resolve it from Git history when needed.

## Unresolved constraints and assumptions

1. **Runtime support:** net8.0 remains unchanged and is unsupported by the deadline. Phase 01 selected the metadata-compatible .NET 10 tuple in ADR-008; Phase 02 must install the selected SDK and prove upgraded compilation/Identity/EF regressions.
2. **Migration:** Catalog/Applications converge into Admission. ARCH and ADR-010 now define entity ownership, role/profile reconciliation and offline import/cutover/rollback. No data migration or replacement was performed. Reinspect actual deployment data before import; local demo counts do not justify deletion.
3. **Policy:** no approved detailed tie-break rule was found; Mathematics/Bulgarian/grade/registration order remains proposed. Phase 08 resolves configured grade scale, FinalOnly-v1 decimal precision/rounding and missing/optional inputs; approval of the tie comparator and its configured grade component remain unresolved before Phase 09.
4. **Workflow:** decide correction windows and exact time boundaries, registration-number scope/allocation, required documents/ranges and stage carry-over/enrollment effects before accepting dependent workflows.
5. **Security/storage:** token transport, private upload limits/retention, publication visibility, service credentials and consistent snapshot/idempotency details need implementation-phase decisions/tests.
6. **Legacy scope:** Phase 01 preserves academic enrollment/notification goals and assigns owner boundaries (ADR-011). Operational extension delivery/stage rules still need an explicit scope decision before Phase 09; no extra service/database or implicit email implementation.
7. **Branding/language:** existing green/teal identity is present, so preserve it. Historical Bulgarian academic/setup content remains; new engineering documents are English.
8. **Schedule/environment:** deadline is 2026-12-18; time unspecified; nine calendar days remain at audit. Schedule risk is high for fourteen substantial phases. LocalDB/legacy runtime are verified; Docker daemon is unavailable, Compose files are missing and only 2.39 GiB memory was free at sampling. Phase 02 scaffolding can proceed separately from Phase 03 container acceptance.

## Phase 01 evidence and disposition

Starting revision `54e7afb` (Phase 00 completion); initial working tree clean. Read AGENTS and all permanent/historical project documentation; inspected solution/project references, every controller/starter endpoint, business service, entity/configuration/model/migration structure, frontend/code/styles/configuration, tools and Git history. Full evidence, exact command outcomes, endpoints, routes, resources and limitations: [REPOSITORY_AUDIT.md](REPOSITORY_AUDIT.md). Requirement-to-backend/frontend/test/document mapping: [REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md).

### Backend, tests and database

- `dotnet restore EduApply.sln`, `dotnet tool restore`, `dotnet build EduApply.sln --no-restore`: exit 0; seven projects built with 0 warnings/errors; EF tool 8.0.31 restored.
- `dotnet test EduApply.sln --no-build --no-restore --verbosity normal`: exit 0, **no test projects or executed tests**. Existing smoke test result is recorded separately below.
- `dotnet list EduApply.sln package --include-transitive --vulnerable`: exit 0; no package vulnerabilities reported by configured sources, not a supported-runtime/security certification.
- EF `migrations list --no-build --no-connect` found InitialCreate with expected applied-status warning; connected `migrations list --no-build` confirmed it is applied; `migrations has-pending-model-changes --no-build` reported no changes (all using Data project/Web startup, exit 0).
- Existing LocalDB read-only counts: 3 users/roles/memberships, 1 candidate profile/campaign/stage/formula, 2 classes; zero applications/exams/preferences/documents/rankings/enrollments/notices. Source engine 17.0.4025.3. No personal row contents or secrets printed; connection auto-started existing LocalDB.

### Frontend and runtime

- `npm --prefix frontend ci`: exit 0; 25 packages added/26 audited, no reported vulnerabilities; lockfile unchanged. `npm --prefix frontend run build`: exit 0, Vite 8.3.8.
- `node frontend/node_modules/typescript/bin/tsc -b frontend/tsconfig.json --pretty false` and `node frontend/node_modules/typescript/bin/tsc -p frontend/tsconfig.app.json --strict --pretty false`: exit 0. Strict setting remains absent; diagnostic success does not change it.
- `npm --prefix frontend run` lists only dev/build/preview. No Vitest/RTL/Playwright suite exists; none was claimed run.
- Audit-owned Web/three APIs/Vite ran locally: Web home, direct healths, frontend and all four Vite catalog/health proxies returned HTTP 200 with expected payloads.
- `python tools/verify_stage1.py`: exit 0, all existing HTTPS/Identity/campaign/role/cookie/antiforgery smoke checks passed. Test consumed fixture credentials without displaying them. No registration/seed/schema/application write ran; Identity login bookkeeping may change. Audit-started processes were stopped; ignored logs only.
- Frontend accessibility/responsiveness review was static plus HTTP runtime; no browser screenshots/assistive-technology or target role E2E verification is claimed.

### Infrastructure, decisions and documentation

- `docker compose version`: exit 0 (5.5.1). `docker compose config --quiet`: exit 1, missing configuration (implementation gap). `docker info --format '{{.ServerVersion}}'`: exit 1, daemon pipe unavailable (environment blocker). No container validation could run.
- Selected .NET 10 SDK/runtime/EF/Identity/YARP/container metadata in ADR-008 was verified against Microsoft/NuGet/MCR sources. No SDK/package/runtime/architecture migration was performed. SQL 17.x source → 16.x target requires logical import, not backup downgrade.
- Environment sample: 15.81 GiB physical/2.39 GiB free memory; 32.01 GiB free disk. Free/allocated Docker resources must be verified before running the three-SQL topology.
- .env.local/private-upload path ignore probes exposed gaps; no sensitive file was created or tracked. Correct these before Phase 03 resources/uploads. Preserve existing .gitignore during documentation-only work.
- Audit/traceability, ARCH/PLAN/ADRs and AGENTS reading links updated. Inline Python validation passed across 17 Markdown instruction/document files: all local links/anchors, balanced fences/encoding/table shapes, 115 unique classified requirements and all 16 phase plans/register entries. Manual requirements/owner/migration consistency review, `git diff --check`, `git diff --cached --check` and exact seven-file staged comparison passed. Source/frontend/dependency/config/tooling diff against 54e7afb is empty. Audit commit a7b3076 succeeded and the working tree was clean immediately afterward. Phase 01 acceptance is satisfied; Phase 02 remains Not started and is not authorized by completion of this audit.
- User additionally requested GitHub synchronization and PR inspection/fixes after Phase 01. This authorizes the subsequent remote follow-up; it is recorded separately from audit acceptance and does not authorize full Phase 02 implementation.

## Required entry for every phase update

Record phase/date/status; implemented behavior with paths/contracts; exact validation commands/results/environment; ADRs or policy approvals; unresolved issues/next actions; implementation commit hashes. Use a commit subject for the commit containing the entry itself, then resolve the hash afterward or in the next update. Never fabricate a self-referential commit hash. A later phase may close an earlier integration gate, but update both records before declaring completion.

## GitHub follow-up after Phase 01 (2026-12-09)

The user explicitly requested timely GitHub updates with commits and inspection/fixes of existing pull requests after this phase. This supplies authorization to synchronize the validated project changes; it does not start Phase 02.

- `git fetch origin` succeeded; remote main remained d56a9d4 and remote microservices-starter initially remained d895092. No divergent remote commits or user changes needed reconciliation.
- [PR #1](https://github.com/Dimitar-Iliev-ops/EduApply/pull/1) is already merged. [PR #2](https://github.com/Dimitar-Iliev-ops/EduApply/pull/2) is the existing open PR from microservices-starter to main. Both had no discussion comments; #2 had no review threads/conflicts. No review fix was invented.
- The open PR had an empty description and omitted Phase 00/01 work. Pushed the four validated documentation commits (6960bdf, 54e7afb, a7b3076, 78d6ab2) through normal fast-forward `git push origin HEAD:microservices-starter`; exit 0. `git ls-remote` confirmed head 78d6ab2b1e865efbf83608c9be3db10f1e1446e1; local/remote ahead-behind count was 0/0.
- Updated PR #2 title to **Add React/API starter and Stage 2 engineering audit** and replaced the missing description with actual scope, command evidence and limitations. Existing starter functionality was included in the audited diff; no Phase 02 code was added. The PR remains open for review and GitHub reports mergeable/clean.
- GitHub statuses, pull-request workflow runs and check-run APIs returned empty lists at the synced head. No CI success or failed-job repair is claimed. GitHub CLI API access was unavailable because gh is not signed in; the connected GitHub integration handled PR operations, public API verified check-run metadata, and normal Git credentials successfully pushed.
- `git diff --check origin/main...HEAD` passed. No force-push, remote history rewrite, database deletion, deployment or PR merge was performed. Phase 01 commits are a7b3076/78d6ab2. This synchronization record is committed under `docs: record GitHub audit synchronization`; its final hash is resolved from Git history.

Phase 02 is ready for an explicit next instruction, subject to the recorded SDK/resource/policy gates. This follow-up does not change any implementation phase status.


## Phase 02 implementation and verified acceptance (2026-12-09)

User explicitly requested Phase 02 from the attached scope. Initial revision 50e0f84, clean working tree. No user changes were discarded. Phase 03 is Not started. The profile ownership instruction supersedes ADR-003: Admission owns candidate admission profiles, Identity owns basic account identity. Recoverable authenticated provisioning before activation/success is designed, not implemented as a cross-database atomic transaction (ADR-012).

### Created and migrated functionality

- Identity, Admission and Ranking each have independently executable API, BLL and DAL projects under src/services; all nine are in the existing EduApply.sln. API → BLL → DAL; no API directly references DAL and no service references a peer project/context. Shared ServiceDefaults has only technical HTTP/config/transport/pagination, no business entities or EF access.
- Preserved original four MVC projects and database/migration history. Split all legacy entity/enum/role and view-model types into named files without changing namespace/type/schema. Target DALs own their contexts and SQL configuration; no source/peer database is used by new services.
- Migrated the existing in-memory demo catalog to Admission DAL reader → BLL mapping/pagination → thin API controller. Legacy array endpoint/health aliases and Bulgarian demo labels are retained. The new v1 catalog route has validated overflow-safe pagination. Removed old standalone starter projects after compatibility verification, with no second active demo implementation.
- Moved React unchanged to src/frontend, retaining its lockfile/branding/components. Applications health proxy now targets Admission (5201); Ranking is 5203. Identity defaults to 5211, gateway 5210. No frontend foundation/business UI work was performed.
- Added YARP scaffold with health/OpenAPI and private-path guard, no forwarding routes. New API liveness is 200; SQL/routing readiness is intentionally 503 until Phase 03. No target schema/migration/seed/import was run. Internal business server endpoints remain absent/404 until authenticated implementations exist.
- Added compiled typed contracts/clients for profile provisioning, identity lookup, frozen admission/formula retrieval/snapshot command, score preview and published results. Consumer-local BLL DTOs, HTTPS/scoped credential configuration checks, finite 1–60 second timeout, cancellation, correlation, no redirects/cookies and no automatic retries. Token issuance/scopes/rotation and producer idempotency remain future acceptance gates, not completed security claims.

### Backend and test evidence

All commands ran with SDK 10.0.405 selected by `. ./tools/Use-LocalDotNet.ps1` (ignored local SDK) and net10.0/Microsoft dependencies 10.0.16. The official SDK archive installed successfully; restore/build/runtime verify it. No global SDK installation was overwritten.

| Command/check | Verified result |
| --- | --- |
| `dotnet restore EduApply.sln` | Exit 0; final solution has 19 projects |
| `dotnet tool restore` | Exit 0; dotnet-ef 10.0.16 restored |
| `dotnet build EduApply.sln --no-restore` | Exit 0; 0 warnings, 0 errors |
| `dotnet test EduApply.sln --no-build --no-restore --verbosity minimal` | Exit 0; Identity 1, Admission 4, Ranking 2, Integration 7 = 14 passing, 0 failed/skipped |
| Architecture test | Exact layer references, no peer/circular references, no shared project references, no DbContext use in controllers |
| HTTP/config/transport tests | All hosts start; 200 liveness/503 absent-dependency readiness; private routes 404; Development OpenAPI; alias/v1 pagination; ValidationProblemDetails/correlation; rejected insecure/uncredentialed internal clients; snapshot ID/no POST retry/cancellation |
| `dotnet ef migrations has-pending-model-changes --no-build --project src/EduApply.Data --startup-project src/EduApply.Web` | Exit 0 after Microsoft package upgrade; no pending legacy model changes; source migrations untouched |
| `dotnet list EduApply.sln package --include-transitive --vulnerable` | Exit 0; no package vulnerabilities reported by configured sources for all 19 projects; not a security certification |

An initial integration run caught PageRequest model-binding prefix interference (page=2 bound as defaults). Renamed the action parameter to avoid the query prefix collision, then rebuilt/reran the complete suite successfully. No failed test was hidden or waived.

### Runtime and frontend evidence

- `npm --prefix src/frontend run build`: exit 0; TypeScript and Vite 8.3.8 pass with the preserved lockfile/UI.
- `python tools/verify_phase2.py`: exit 0. Real Web, three API hosts, YARP scaffold and Vite started; liveness 200, absent new SQL/routing readiness 503, internal URLs 404, Development OpenAPI 200; all four frontend health/catalog proxies returned expected payloads. The original Stage 1 smoke checks all passed on .NET 10: SQL campaign reads, unknown campaign 404, anonymous redirects, legacy role logins/allow-deny/cookie flags/logout antiforgery.
- Existing fixture credentials are consumed only by the smoke tool and not printed. No source schema/seed/application writes were invoked; Identity login bookkeeping may change. Audit-created processes stopped in finally; logs remain ignored in .local/phase02. No positive target SQL/container readiness or browser visual/E2E business verification is claimed.
- Docker daemon/container/resource limitations from Phase 01 remain for Phase 03. .env variants/private-upload ignore rules and deployment SQL credentials/networks must be completed before creating those resources. Profile registration recovery, JWT, domain CRUD, scoring/Strategy and ranking/publication remain Phases 04–09.

### Documentation and commits

ARCH, ADR-012, requirements/business/frontend/testing/plan documents and traceability now distinguish current architecture from the historical audit. SERVICE_CONTRACTS.md defines actual transport and future server semantics; README has current startup paths. Final inline validation passed across 19 documentation/instruction files for UTF-8, local links/anchors, Markdown tables, 115 unique requirement IDs and unchanged future phase statuses. Moved UI/lock content (except the intended Vite target) and source migration files match revision 50e0f84; reference graph and named-file structure are verified. Final staged scope/whitespace checks accompany the completion commit. No source database, original migration, branding, lockfile or user secret was deleted/replaced.

Validated local steps: 7c15e0d runtime; 59e6b2f HTTP defaults; d99ccf0 Identity; 1bfc257 Admission; 7818859 Ranking; 24ad87c legacy file separation; 1606148 solution/host/test/frontend integration. The completion record uses its exact commit subject rather than fabricating its own hash. GitHub synchronization follows the user's existing authorization; no force-push or PR merge is implied. Stop after Phase 02.


### Phase 02 GitHub synchronization

The user's existing authorization for timely GitHub updates was applied after validation. `git fetch origin` found no divergent remote work. Normal `git push origin HEAD:microservices-starter` succeeded through completion commit **90ccedf**; `git ls-remote` confirmed 90ccedfbd5e479bc9f7408bb424511ffcde4d8fe and local/remote ahead-behind was 0/0. Updated existing [PR #2](https://github.com/Dimitar-Iliev-ops/EduApply/pull/2) title/body to the final service architecture scope, actual test evidence and remaining gates. Check-run API returned zero checks; no remote CI success is claimed. PR remains open; no merge or force-push was performed. The final synchronization note uses its commit subject `docs: record phase two GitHub synchronization`; its own hash is resolved from Git history. Phase 03 remains Not started.
