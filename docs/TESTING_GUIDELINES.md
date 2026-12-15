# EduApply testing guidelines

## Phase 09 ranking verification

Current SQL-enabled suite: **155 passed, zero failed/skipped** (Admission 17, Identity 1, Ranking 59, Integration 78). Thirty new pure Ranking cases cover the real 400/450 versus 420/390 displacement, actual class-specific strategies, all five comparator levels/null ties, empty/zero-capacity/cohort/exhausted/ineligible/missing/unapproved/duplicate/version/stage cases, invalid empty-cohort eligibility and ten seeded source permutations with independent capacity/one-match/no-blocking checks. The two old snapshot-client tests now exercise the implemented coherent request/envelope, stable UUID/no retry and cancellation instead of retired flat scaffolds.

Fourteen RankingWorkflowTests use actual Identity/Admission/Ranking HTTP and three isolated SQL databases. They verify real registration/submit/reviewer approval -> readiness/snapshot -> execution/statistics/history -> separate publication -> own-only results, exact decimal persistence, stable request replay/new versions/latest-completed publishing, concurrent real SQL session locks, FK-failure transactional rollback, source hash/outage rejection, current real approval-only eligibility, stage/time restrictions, immutable evidence, interrupted-worker recovery, replay rejection after deliberate out-of-band score corruption and historical independence after deliberate source corruption. Fault injection is confined to negative transport/persistence tests; successful paths delegate the actual engine and producers. Source/score tampering tests bypass supported APIs deliberately to verify detection/history, not to authorize such writes. An approved applicant below a specialized entrance minimum retains that ineligible breakdown and is assigned its next eligible class through real SQL/HTTP.

The initial full suite exposed a historical host assertion expecting the previously absent snapshot route to return 404. The route now exists (GET at the POST-only path is 405). Updating the test to verify POST authorization over plaintext first encountered the existing HTTPS-required 400; the test now uses HTTPS and verifies 401. Final complete suite passes; runtime security was not weakened. Native/full-suite execution remains separate because the absent-upstream gateway readiness test expects 503.

Use the SDK helper, explicit EDUAPPLY_TEST_SQL_SERVER and `dotnet test EduApply.sln --no-build --no-restore --nologo -v minimal` after a build, with native hosts stopped. New SQL theory cases use SqlServerTheoryAttribute so SQL-unavailable runs are skipped explicitly. Then `python -X utf8 -u tools/verify_phase9.py` applies owned development migrations and verifies trusted HTTPS/YARP/three SQL owners, actual correction/approval, frozen scores/versions/statistics/history/publication/ownership and a Ranking restart after real UTC boundaries. The corrected native verifier refreshes real cookie/CSRF sessions after long boundary waits; the initial run reached publication but a final check observed a legitimately expired administrator JWT. No lifetime/authorization/clock setting was weakened. Synthetic development evidence is retained. Exact outcomes and environment limits are recorded in progress, without crediting native tests as Docker/browser UI tests.

## Phase 08 scoring verification

At Phase 08 completion the SQL-enabled suite had **111 passed, zero failed/skipped** (Admission 17, Identity 1, Ranking 29, Integration 64). Ranking tests cover all four genuine strategies, exact Technology/Language/entrance examples, midpoint/no-intermediate rounding, maxima, invalid configuration, missing/optional/zero results, academic eligibility, version resolution, duplicate registry rejection, cancellation, a test-only new strategy without calculator edits, scoped preview delegation and direct-engine consistency.

Ten ScoringPreviewTests use real Identity/Admission/Ranking HTTP pipelines and disposable SQL databases. They verify unsaved preview without persistence, class-specific pinned versions, roles/ownership/internal credential rejection, required JSON scores, real return/correction/resubmit saved/current separation, optional submission inputs, entrance scales, transport failure without unchecked saves/fallbacks, invalid preserved legacy metadata and HTTP/direct calculator equivalence. The successful calculator runs with Ranking database readiness absent, proving scoring has no database dependency. No allocation run or persisted-score consistency test is claimed before Phase 09.

Run `. ./tools/Use-LocalDotNet.ps1`, set EDUAPPLY_TEST_SQL_SERVER to an isolated test-capable SQL connection, build, and run `dotnet test EduApply.sln --no-build --no-restore --nologo -v minimal`. Keep native preview/verifier hosts stopped during the full suite because the existing absent-upstream gateway readiness test expects 503. Then run `python -u tools/verify_phase8.py` separately for actual trusted HTTPS/YARP/SQL/Ranking, all four Admin examples, own/saved staff previews, exact totals, immutable versions and scope/role/owner denial. Its shared Candidate driver waits for an actual application opening; there is no production clock override. It applies owned development migrations, retains synthetic data and stops only its own hosts. Initialize the separate score credential first. Docker runtime, browser UI/E2E, actual run persistence/publication and final Chapter 2 remain later gates; exact observed outcomes are in progress.

## Phase 07 commission verification

Current SQL-enabled suite: 74 passing tests (Admission 17, Identity 1, Ranking 2, Integration 54). The added OpenAPI contract test verifies user JWT versus internal service schemes and anonymous catalog metadata. Ten CommissionReviewTests use real Identity accounts/live roles and Admission HTTP/SQL/private files: full return/correction/resubmit/approval, all role/BLL denials, documented global submitted scope and draft/unactivated exclusions, frozen names/filter/sort/paging, exclusive concurrent reviewer claims/decisions, required comments/stale versions/exact deadlines, historical versus unsubmitted replacement files, accurate dashboard counts, corrupt-evidence approval rejection and scoped approved-only eligibility with a real typed Ranking consumer. Every unapproved state and a manually changed Approved flag without review evidence are excluded. Prior candidate/auth/configuration suites remain green.

`python -u tools/verify_phase7.py` reuses the actual Phase 06 candidate setup and then verifies physical trusted HTTPS/YARP/staff files/queue/decisions/history/correction/dashboard/OpenAPI/private scoped eligibility. It waits roughly four minutes for real UTC review/ranking boundaries, printing periodic progress; no production clock override exists. It applies owned development migrations, retains synthetic rows/private files and stops only its own hosts. Run Initialize-Security.ps1 or Initialize-ReviewSecurity.ps1 first, with affected services stopped. No secrets are printed. Test SQL schemas remain disposable unique-suffix databases; Stage 1 is untouched by migration.

Run the full suite with native preview/verifier hosts stopped: the existing absent-upstream gateway readiness test deliberately expects 503 and observes 200 if real native upstreams are running. The Phase 07 first overlap was diagnosed as harness/environment interference and the complete suite rerun successfully after stopping those hosts. Native TLS is separate from TestServer SQL evidence; Docker/Nginx/SQL-auth/network/volume execution, actual Strategy/ranking/publication, browser E2E and production scanning/retention remain later gates. [Review contracts/use cases](COMMISSION_REVIEWS.md) and progress define exact commands, outcomes and limitations.

## Phase 06 candidate verification

At Phase 06 completion the SQL-enabled suite had 63 passing tests: Admission 17, Identity 1, Ranking 2, Integration 43. CandidateApplicationTests uses real Identity registration/token/session HTTP, owning Admission HTTP/SQL and private filesystem storage. Configuration and future reviewer output are explicit test setup; mandatory Candidate operations are not mocks. Cases cover profile ownership/identity-field rejection, duplicate/concurrent draft/edit/submit, decimal exam/grade validation, missing inputs/eligibility, transactional reverse ordering and foreign/inactive preferences, state locks/cross-candidate denial, UTC boundaries, returned editing/resubmission, immutable numbers/snapshots, hostile uploads/private preview, size/category/count limits, missing/corrupt files and safe orphan/history retention. ApplicationStateMachineTests guards the review/approval/correction policy. Actual reviewer-return integration is still Phase 07.

Use the existing explicit EDUAPPLY_TEST_SQL_SERVER and SDK helper; SQL-less runs skip database evidence. `python -u tools/verify_phase6.py` applies owned development migrations and exercises actual trusted TLS, YARP, internal account lookup, multipart upload, OpenAPI contracts, full submission/retry/locks and Admission restart persistence. The tool retains synthetic dev rows/private files, stops only its own processes and never prints credentials. Read [CANDIDATE_APPLICATIONS.md](CANDIDATE_APPLICATIONS.md) for policies/limits and progress for exact results/failure corrections. Native persistence is not Docker volume verification; no AV, final retention policy, real browser journey or ranking evidence is implied.

## Phase 05 executable administration baseline

At Phase 05 completion the SQL-enabled suite had 52 passing tests: Admission 16, Identity 1, Ranking 2, Integration 33. Added controlled-clock submission/correction/review/ranking/publication boundary and Sofia DST tests, direct API/BLL role rejection, all seven resource persistence/edit flows, incomplete/late activation, invalid references/ranges/UTC/precision, class code scope/composite SQL FK enforcement, stale edits, concurrent formula versions, frozen history, archive, non-sensitive atomic audit/correlation, public filtering/privacy and pagination/sorting.

Use the explicit test SQL connection and `dotnet test EduApply.sln --no-build --no-restore`; unset SQL means database cases skip, not pass. `python -u tools/verify_phase5.py` additionally proves actual TLS/YARP/SQL administrator/public/OpenAPI behavior and applies owned development migrations. It retains clearly synthetic development data and a random-password private smoke admin. It never imports/changes Stage 1, prints credentials or establishes Docker properties. Real ranking snapshots/calculation/publication and frontend admin E2E remain later-phase evidence. Read ADMISSION_ADMINISTRATION.md before extending these contracts.

Phase 03 update: the latest suite has **18 passing tests**, including the opt-in real SQL migration test. Set EDUAPPLY_TEST_SQL_SERVER to an isolated test server connection before running `dotnet test EduApply.sln --no-build --no-restore --verbosity minimal`; otherwise that one test is explicitly skipped. It creates uniquely named EduApplyPhase03 test databases, verifies concurrent/replayed initialization, profile retention/UTC/uniqueness and positive readiness, and deletes only databases matching its exact generated suffix. It never uses the Stage 1 database as its target. Gateway tests cover forwarding, rewrites, correlation, protected-route denial and Production documentation exclusion. See [infrastructure evidence and remaining container checks](INFRASTRUCTURE.md).

`docker compose config --quiet` and `python tools/verify_compose.py` validate configuration/topology without printing secrets. Base/SSMS/production overrides passed syntax checks. Actual image execution, container health/network/SQL-auth login/private-volume/restart persistence checks remain unverified because Docker is unavailable; native SQL/gateway tests must not be reported as container verification. `python tools/verify_phase2.py` remains the real-host legacy/frontend regression tool and now exercises Nginx-equivalent same-origin API paths through local YARP (Nginx itself is unverified until containers run).

## Evidence and completion

Validate behavior at the level where it can fail. Every phase records exact commands, date/environment, results, limitations, relevant artifacts and commit references in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md). Separate newly executed checks from historical evidence and planned tests. A build proves compilation, a process health response proves liveness, and neither proves admission workflows. Never invent passing tests or coverage; no numeric coverage threshold has been approved.

For documentation-only changes, check required files, links, consistency, phase coverage, diff/whitespace and staged-file scope. New application tests are not required for Phase 00. The baseline builds recorded here are regression evidence, not proof of target functionality. Use synthetic data; never commit credentials, private candidate documents, database files or generated dependencies/test artifacts containing personal data.

## Backend: xUnit

- Unit-test business transitions, required comments, permissions/ownership decisions, period boundaries using controlled time, preference validation, formula schemas and decimal strategies.
- Integration-test API contracts/statuses/ProblemDetails, authentication/authorization, local transactions, concurrency tokens, unique constraints, EF migrations, typed REST clients and partial failures. Use isolated Microsoft SQL Server test databases for relational behavior; EF InMemory/SQLite cannot establish SQL Server migration/precision/concurrency correctness.
- Verify public registration creates exactly one account/Candidate/profile, rejects role escalation and rolls back on provisioning failure. Verify invalid/expired/wrong-audience tokens, refresh rotation/revocation/reuse and legacy role compatibility. Exercise direct service endpoints so gateway filtering does not conceal missing service authorization.
- Exercise cross-candidate ID access, private download paths, unsafe uploads, stale review/reorder changes and configuration validation. Do not use real personal documents as fixtures.
- Architecture checks must verify project references follow API → BLL → DAL, no cycles/cross-service references, and API responses do not serialize EF entities.

## Scoring and ranking: mandatory cases

Use hand-calculated decimal fixtures and meaningful strategy differences. Test zero/max values, invalid coefficients/keys, missing components, precision/rounding boundaries and immutable formula version replay.

For applicant-proposing deferred acceptance, verify:

1. Draft/Submitted/Returned/unapproved applications are excluded, even if they have high scores.
2. Class-specific scores differ and preference order is honored; no global single-score sorting shortcut.
3. Full classes displace a worse provisional holder, who then proposes to a later preference.
4. No candidate receives multiple seats; no class exceeds capacity; matches reference only valid submitted preferences; exhausted applicants remain unmatched.
5. Every comparator level, including the immutable lower registration number, breaks ties exactly as the recorded policy specifies.
6. Termination and determinism under input/proposal order permutations, identical snapshot replay, and absence of blocking candidate/class pairs under strict preferences/comparators.
7. Empty inputs, unfilled classes, invalid snapshots and inconsistent/changed Admission versions are handled explicitly.
8. Repeated/concurrent run commands, interrupted execution and publication of failed/incomplete runs follow the documented policy.
9. Execution alone exposes no candidate results; authorized publication does; historical snapshots/results survive later source edits and reruns.
10. Multi-stage eligibility, capacity carry-over and publication privacy follow decided rules, not assumptions.

A minimal displacement fixture: classes X and Y each have one seat; A prefers X then Y, B prefers X; X scores B above A. Even if A proposes first, the final result is B→X and A→Y. Add a fixture where X and Y use different strategy/formula scores to detect global sorting. This is a planned fixture, not evidence that tests already exist.

## Frontend: Vitest and React Testing Library

Test user-visible behavior: Bulgarian labels and validation, form submission/error mapping, loading/empty/failure/retry states, modal focus and confirmations, role navigation, server-confirmed toasts, safe token-expiry handling and cache invalidation after mutations. Use API mocks for isolated tests but clearly distinguish them from integrated evidence. Test dnd-kit keyboard interactions and explicit move controls, including saved contiguous priorities. Avoid implementation-mirroring snapshots with no behavioral assertions.

## End-to-end: Playwright

Run the real gateway/service/SQL stack with synthetic test accounts. Cover public registration/login → candidate draft/documents/exams/preferences → submission → commission return with comment → correction/resubmission → approval → administrator run → separate publication → candidate results. Verify unauthorized role and cross-candidate access, stale edits, expiry/refresh, failed API feedback and private downloads.

Check mobile, tablet and desktop layouts (representative widths 360/768/1440), Cyrillic wrapping, browser zoom, reduced motion, keyboard navigation, focus restoration, label/error association, non-color status and accessible table/dialog behavior. Cover Chromium and the supported additional browser engines selected in Phase 10; record the actual matrix and limitations. Screenshots are evidence for visual checks, not a replacement for workflow assertions.

## Infrastructure and migrations

From an isolated test environment, verify Compose configuration, build/start, SQL-backed readiness, gateway routing, migrations on empty and upgraded databases, persistence after container recreation and recovery after dependency restart. Verify peer services/gateway cannot reach another service's private database network and runtime credentials cannot access peer databases. Distinguish network isolation and credential isolation tests.

Never run destructive cleanup against a developer's existing database or use `docker compose down -v` on their persistent data as a routine test. Temporary database/container resources must be explicitly identified as disposable, and resolved paths/resources checked before cleanup. Confirm upload volumes remain private and secrets/document content are absent from logs and tracked files.

## Commands and current baseline

Commands verified during Phase 00 (2026-12-09):

```powershell
dotnet build EduApply.sln --no-restore
npm --prefix frontend run build
git diff --check
```

The .NET build passed with zero warnings/errors; frontend TypeScript/Vite build passed. Existing restored dependencies were used; no clean restore, runtime/database smoke checks or new business suites were run. `tools/verify_stage1.py` is an existing local HTTPS/Identity smoke tool with local User Secrets prerequisites; its historical passing results in [Verification.md](Verification.md) were not rerun in Phase 00. Do not display its secret inputs.

Future phase commands must be added when actual projects/scripts exist. Expected tools are `dotnet test`, Vitest/React Testing Library and Playwright, but none has an implemented test suite/script in this baseline. Do not report hypothetical commands as successful. Use reproducible restore (`dotnet restore`, `npm ci`) when dependency changes or clean-environment verification requires it, and perform the runtime/package support checks from ADR-008.


## Phase 02 executable baseline

The earlier baseline section is historical. Current solution targets net10.0 and includes four xUnit projects: Identity.Tests (1), Admission.Tests (4), Ranking.Tests (2), Integration.Tests (7), total 14 passing tests. Use the SDK from global.json (optionally `. ./tools/Use-LocalDotNet.ps1`), then `dotnet restore EduApply.sln`, `dotnet build EduApply.sln --no-restore`, and `dotnet test EduApply.sln --no-build --no-restore --verbosity minimal`. Tests cover reference graph/cycles, Identity model boundary, cancellation/overflow-safe pagination, typed snapshot request/response/no retry, internal-client configuration, host startup/health, catalog compatibility, invalid-model ProblemDetails and correlation.

`python tools/verify_phase2.py` additionally starts real Kestrel/Web/Vite hosts and invokes the original Stage 1 HTTPS/Identity tool, with its documented local fixture prerequisites. Frontend build is now `npm --prefix src/frontend run build`; the move preserves the package lock and UI. No target SQL schema/seed or business workflow is initialized by these checks. Missing service database/routing readiness intentionally yields 503. Positive SQL readiness, isolated target migrations, JWT/service token lifecycle and true producer/consumer workflow integration remain later-phase tests. Runtime and migration-model regressions passed on Microsoft 10.0.16; source InitialCreate files are unchanged.

## Phase 04 executable identity baseline

Select the pinned SDK, build, and set EDUAPPLY_TEST_SQL_SERVER to an isolated local Windows-auth SQL connection before `dotnet test EduApply.sln --no-build --no-restore`. At Phase 04 validation, 28 tests passed (Identity 1, Admission 4, Ranking 2, Integration 21). Without that environment, SQL tests explicitly skip; never present skips as verified authentication behavior.

HTTP integration uses actual ASP.NET pipelines, Identity hashing/token providers, owning EF SQL databases and real Admission/Identity HTTP handlers. Only delivery goes to a private development outbox; an explicit 503 transport injection tests recovery. TestServer's HTTPS scheme does not perform TLS handshakes. The separate `python -u tools/verify_phase4.py` verifies actual Kestrel TLS/certificate validation, gateway and internal calls, owning development migrations, persistent keys/accounts/sessions across Identity restart and live logout revocation. It leaves synthetic native-test accounts in development databases and stops only its own processes.

Tests cover invalid/duplicate/privileged registration, canonical roles/profile uniqueness and concurrent provisioning, partial recovery, login/passwords, signature/issuer/audience/expiry/live-session checks across owners, refresh rotation/reuse/concurrency/revocation, CSRF, HTTPS, rate-limit ProblemDetails, admin paging/commission/role/deactivation/last-admin rules, reset expiry/single use, safe serialization and production seed exclusion. Legacy-role merge tests retain memberships/claims/hash and verify login; they are synthetic target tests, not proof actual Stage 1 users were imported. Original Stage 1 HTTPS/Identity/cookie/role smoke remains an independent regression.

Container/TLS-Nginx/image/SQL-auth/network/volume gates require actual Docker execution; neither TestServer nor native LocalDB establishes those properties. SMTP delivery likewise needs a configured real provider test. Security material, outbox/reset values, tokens and logs must stay ignored and must not enter CI artifacts. See AUTHENTICATION.md for exact configuration and operations.


## Phase 11 browser checks

The public/Candidate checks are documented in [Candidate portal](CANDIDATE_PORTAL.md). Keep controlled browser error/recovery cases distinct from the real HTTPS/SQL journey. The live Candidate test creates synthetic configuration through authorized staff APIs, then registers and completes the application solely through the browser. It exercises private preview, other-user document denial, ordered preference persistence, real deadline denial, returned correction/resubmission and separate execution/publication visibility. It waits for real UTC gates and preserves the default Identity rate limits; allow a fresh rate-limit window between repeats. Runtime and generated/private screenshots/reports stay ignored under `.local/phase11`. Do not claim new backend/container/SMTP checks from frontend-only validation.
