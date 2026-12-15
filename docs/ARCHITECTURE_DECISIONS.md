# EduApply architecture decisions

## ADR-020 — React route groups and same-origin browser sessions

Phase 10, 2026-12-14. Preserve the EduApply green and teal identity and implement route groups for public, auth, Candidate, CommissionMember and Administrator screens. Share form, table, feedback and navigation components while placing API schemas by feature. Use TanStack Query for gateway data and Zod to validate its shape, with subject-specific private cache keys. Stage 1 and the labeled compatibility API remain available. Full role workflows remain in their corresponding phases.

Use the existing same-origin cookie and CSRF flow over HTTPS. Store access tokens in memory and leave refresh cookies under Identity control. Acquire the Web Lock before fetching CSRF and mutating session cookies, including initial restore across tabs. Broadcast invalidation events without credentials. Coordinate protected read refresh within a tab and replay once. Surface write failures to the caller. The native HTTPS Vite proxy validates its specific gateway certificate and uses the existing frontend development certificate. Use the existing same-origin HTTPS ingress in Compose.

## ADR-019 — Frozen ranking input, strict priorities, SQL leases and reserved publication

Status: implemented Phase 09, 2026-12-10; executed evidence in progress. This supersedes ADR-006's proposed comparator gate: the supplied Phase 09 request explicitly says to use the proposed five-level policy when no existing supervisor-approved policy is available. None was found. Adopt ScoreMathBulgarianGradeRegistration-v1 as a project policy under that instruction, without inventing supervisor approval/legal authority. Freeze the literal score/Math/Bulgarian/class-grade descending and registration ascending criteria, selected subject metadata and RankBelowPresent optional-null rule. Use one comparator and Phase 08 canonical decimal policy for engine, replay, tests and explanations.

Admission creates one complete immutable source under the same exclusive transaction-owned application lock used by all supported domain writes. Validate current real approval evidence, saved academic/preference/document integrity, active locked first stage and UTC availability; retain the exact minimal JSON/hash/UUID and idempotent request content. Ranking fetches it through a new separately scoped HTTPS client, verifies hash/identities/versions and stores independent owned copies. Old unused split-request/flat snapshot scaffolds are retired; live eligibility remains explicitly preflight. No peer database/project, PII/file-byte transfer or distributed transaction is added.

DeferredAcceptanceEngine is pure BLL: real per-class strategies, FIFO applicant proposals, next indexes and SortedSet class holders using strict RankingPriorityComparer. Store all selected-class calculations/academic issues, exclude ineligible preferences, and verify uniqueness/capacity/preference membership/termination bound/no blocking pair before completion. Preserve full configuration/strategy/numeric/policy versions, results and logs. Actual complexity and worked displacement example are documented in [ranking-algorithm.md](architecture/ranking-algorithm.md), with flowchart and owner-local ER sources.

Use a session-owned SQL exclusive application lock per campaign across source capture, synchronous calculation and completion, and the same lease for publication. It serializes replicas and is intentionally conservative about throughput. Pending/Running rows are durable; one transaction commits all snapshots/scores/results with Completed. Roll back partial evidence and retain Failed logs; a next lease holder marks interrupted work Failed. Same request UUID/content returns the existing result; new UUID creates a new version. Latest successfully Completed run alone may publish, after frozen-input replay, complete score/result comparison, UTC timing and expected rowVersion. Publication/status/audit are atomic; a filtered unique campaign index protects one publication. Candidate access is only subject-owned Published data; no public applicant lists.

Adopt FirstStageOnly-v1 under the request's explicit permission for documented stage restrictions: only sequence 1 can allocate. Unpublished versions reserve no seats. Published allocations conservatively reserve their places forever within the current workflow; block every later stage, rerun and replacement publication for that campaign. Implement audited confirmation/reservation/withdrawal/carry-over before relaxing this rule. Preserve optional academic enrollment/notification goals as future scope, without implying delivery or adding messaging/services. Archival remains timing-based close/history, does not claim publication and never releases published seats. Frozen replay/history survives archival/source edits.

Additive EF migrations add one Admission source-snapshot table and seven Ranking evidence/lifecycle tables with composite same-run FKs, decimal(18,4) scores, decimal(10,4) tie inputs, immutable write guards and history-preserving deletion restrictions. No old rows/migrations/databases are deleted. Bound synchronous captures to 200 classes/2,000 approved candidates/20,000 preferences/20 MiB raw JSON and reject excess rather than truncate. Larger-scale private-file hashing, SQL-auth/container permission/runtime, backup/retention operations and role UI require their own verification. Final Chapter 2 remains Bulgarian Phase 15. Stop after Phase 09.

## ADR-018 — Pure versioned scoring, optional inputs and one preview engine

Status: implemented Phase 08, 2026-12-10; executed evidence in progress. The attached Phase 08 request supersedes ADR-005's two-strategy minimum with at least three. Four implementations are registered: WeightedExamScoreStrategy, NormalizedWeightedScoreStrategy, ExamAndGradeScoreStrategy and SpecializedProgramScoreStrategy. They differ in raw, normalized-average, normalized-grade-point and entrance-scale/qualification behavior. A dictionary resolver from DI registrations selects exact key/version; the test-only QuadraticTestStrategy demonstrates Open/Closed extension without calculator changes.

Admission owns immutable configuration and uses scoped typed HTTPS to Ranking for authoritative mathematical validation and previews. Ranking's pure calculator has no direct database, clock or user dependencies. Separate transport DTOs preserve service boundaries. The schema no longer hardcodes a two-key SQL allowlist; business strategy validity comes from the registry. Configuration validation under Admission's write lock must remain stateless and must not callback Admission. Preview inputs are assembled under a shared read lock released before network I/O and expose the observed revision.

Pin formula family/content version, strategy implementation version and FinalOnly-v1. Use decimal throughout, do not explicitly round intermediate terms, and round once at the end to 0–4 places with the configured supported midpoint mode. The canonical total governs future comparisons/persistence. Existing inputs/coefficients/thresholds are decimal(10,4), formula maximum decimal(12,4); future ranking scores must be decimal(18,4), but no result table exists yet. The calculated theoretical maximum must match the configured canonical maximum; normalized-average output uses its configured canonical scale. Mathematical errors leave total null, not capped/faked.

Required missing inputs invalidate; optional omissions are null breakdown entries and absent terms. Normalized denominators retain configured weights so omission cannot improve the result. ExamAndGrade normalizes grade scales to point weights; SpecializedProgram scales its required entrance exam to 0..100 and applies a raw-scale minimum. Academic threshold failure can have a valid score while being academically ineligible; it does not determine review/approval/ranking eligibility. Exact formulas/examples/validation and actual classes are in [score-strategy.md](architecture/score-strategy.md).

Admin unsaved examples and own Candidate/authorized Commission previews invoke the same engine over the dedicated ranking.scores.preview credential. User JWTs and the reverse admission.eligibility.read credential cannot call it. Submitted/staff previews retain saved academic/formula-version inputs; corrections remain separate. No PII or document bytes are sent to Ranking. Outages fail closed without local calculation or unchecked saves. The unused flat preview scaffold is replaced by the implemented structured batch contract; reserved Phase 09 snapshot/result contracts still require alignment before implementation.

Additive migration 20261210140031_ScoreStrategyConfiguration preserves existing histories/assignments and defaults old implementation/policy versions. Invalid old maximum metadata is reported, not silently repaired; a corrected family version/new campaign for frozen assignments is required. Do not rank invalid definitions. React previews, persisted scores, immutable approved ranking snapshots/runs/publication, approved tie policy and Bulgarian Chapter 2 remain later work. No peer project/database access or messaging is introduced.

## ADR-017 — Commission scope, claimed revisions and live eligibility

Status: implemented in Phase 07, 2026-12-10; executed evidence is recorded in progress. [COMMISSION_REVIEWS.md](COMMISSION_REVIEWS.md) defines exact HTTP/use-case/operational contracts.

No existing campaign/school assignments were found. Adopt CommissionMember-only access to all saved submitted applications from activated campaigns, including archived history for reading; no draft campaign/application or unsubmitted correction content is exposed. Administrator manages configuration/accounts but has no implicit reviewer override. A future assignment restriction must be applied consistently to queues/details/documents/history/decisions/stats. No extra business role or assignment subsystem is invented.

Start claims one submission revision to the authenticated reviewer. Only that reviewer completes it, with expected application and review rowVersions, during the review window. Return additionally requires the correction window and a meaningful 10–1000-character comment with at least three letters/digits. This avoids returning work after the candidate can correct it. No silent takeover or reassignment exists; deactivated/stuck reviewer claims need a separately designed audited recovery operation. Preserve earlier completed review rows and create a fresh row after resubmission. Use a composite FK to the owning application submission snapshot, unique application/revision and SQL state/timestamp constraints.

Inspect saved submission personal/academic/preference/document metadata, not current editable profiles/corrections. Derive a persisted SQL computed CandidateName from snapshot JSON for safe server-side queue search/sort rather than querying Identity or copying mutable account names. Private historical files must be referenced by a real submitted revision and pass saved metadata/hash checks. Candidate-facing own review/history APIs expose immutable return comments. Refactor completeness, protected-file reading and preview-input building into shared Admission BLL behavior so candidate/reviewer/eligibility rules do not diverge. No calculator is added.

Review writes use the existing exclusive owning SQL application lock/local transaction plus both optimistic versions; history/audit/state/review commit together. Split-query review reads/counts/dashboard and eligibility use a shared lock on the same resource for local consistency. This favors integrity; throughput and file hash costs remain unbenchmarked. No peer database transaction/reference is introduced.

Expose private admission.eligibility.read to a dedicated Ranking credential/client, not Identity provisioning or browser roles. An active locked campaign, matching stage and reached ranking availability time are required. Only current Approved submissions with matching Completed/Approved review evidence qualify; inconsistent selected data/files fail the whole page. Exclude personal/contact/security data. The DTO explicitly says isSnapshot=false: this is live preflight eligibility, never a frozen ranking run. Phase 09 must still snapshot all approved inputs/configuration/capacities/versions/hash atomically before computation/publication. No automatic account/enrollment/carry-over rule is invented. Initializer extension preserves old secret material and adds only the new scoped caller/recipient configuration; custom/partial client setups fail without overwrite. Docker/scanning/retention/source cutover remain their existing operational gates.

## ADR-016 — Candidate revisions, ordered preferences and private objects

Status: implemented for Phase 06 Candidate backend; actual reviewer integration remains Phase 07. Date: 2026-12-10.

Extend the existing CandidateAdmissionProfile/table rather than introducing a competing profile. Identity's scoped typed HTTPS lookup remains the source of account names/email/phone. Admission owns birth/address/academic/application data, and exposes no candidate-supplied subject or peer database FK. Submitted personal information is frozen in a local immutable submission revision so later profile edits cannot silently change review evidence.

One application per candidate/campaign preserves Stage 1's invariant. Choose the active campaign's earliest not-closed application stage at creation and never reassign it implicitly; preparation before opening is allowed, submission is not. Multi-stage carry-over remains a later explicit policy. Allocate an immutable global positive SQL bigint sequence registration number at draft creation. Gaps after failure are acceptable. This provides deterministic future tie-breaking without approving the still-proposed equal-score policy.

Use the explicit Draft → Submitted → UnderReview → Approved/ReturnedForCorrection chain; corrections resubmit to Submitted. This supersedes earlier direct Submitted review decisions and the shorthand Returned target state. Reviewer handlers are reserved for Phase 07. Ranking outcomes remain separate. Draft edits end at application close; returned edits/resubmission use the correction window. Backend ownership/state/window checks cover every alternative content operation.

All candidate/configuration writes share the Admission transaction/application lock and expected SQL rowVersion; child mutations increment the application root. This is intentionally conservative about throughput and can be revisited with load evidence. Complete-list result/preference replacement deletes and reinserts inside the transaction, avoiding transient unique indexes during reorder. Submissions atomically append snapshot/history/audit and record requestId+command+source-rowVersion for safe retries. These are application submission snapshots, not Ranking's later approved input snapshots. Formula components/eligibility inputs are required rather than silently zero-filled; the existing schema admits required components only. Phase 08 receives a typed preview input builder without an invented score engine.

Adopt documented project submission data: valid birth date/city/address/previous school and one current EducationCertificate; optional SupportingDocument, maximum ten current files of 5 MiB. This is not a legal policy claim. Validate names/MIME/feasible signatures and use generated GUID private storage keys plus SQL hashes/metadata. Default downloads are attachments; explicit inline preview is sandboxed/no-store/nosniff. Signature checking is not full content parsing or malware scanning. Staff access is deferred to Phase 07's actual authorization model.

Write staging bytes, rename atomically, then commit metadata after a second permission/version check. Do not delete potentially committed content after an ambiguous SQL failure. Reconcile only objects older than 24 hours with no retained metadata; soft-removed never-submitted draft files become eligible, while any submission-associated history retains files conservatively. Hourly owning-service worker, private existing volume and owner permissions avoid new infrastructure. Coordinated backups, production retention/scanning and Docker permission/restart execution remain operational gates. Native HTTP/SQL/restart evidence is distinct from container verification. Full contracts and limits: [CANDIDATE_APPLICATIONS.md](CANDIDATE_APPLICATIONS.md).

Established 2026-12-09. Accepted target decisions are requirements for future implementation, not claims that code already implements them. Proposed decisions remain unresolved. Record amendments with date, reason, consequences, evidence and affected phases; never silently revise a historical result.

## ADR-001 — Three business services and a gateway

Status: Accepted target, 2026-12-09. Basis: Phase 00 project requirements.

Use Identity, Admission and Ranking plus YARP and React. Admission owns both the public catalog and application/review configuration. Transition starter Catalog/Applications APIs to Admission rather than introducing a fourth business service/database. Preserve working demo/MVC behavior until tested replacements exist. Consequence: the existing seven-project solution is a baseline to migrate, not the target architecture. Phases 01–03 must document route and data compatibility.

## ADR-002 — Per-service layers and database ownership

Status: Accepted target, 2026-12-09. Basis: explicit architecture requirements.

Each business service has separate API/BLL/DAL projects with API → BLL → DAL references only, no cycles and no cross-service project references. BLL exposes registration to API; API does not directly reference DAL. Every service owns its SQL Server database/migrations. Cross-service data travels as typed REST contracts, never shared EF objects, SQL joins or cross-database FKs. Consequence: the legacy combined AdmissionDbContext cannot become a shared persistence layer. Extraction/data migration must be planned and verified in Phases 01–03.

## ADR-003 — Atomic public registration and role vocabulary

Status: Superseded for profile ownership/atomicity by ADR-012 in Phase 02, 2026-12-09. The following preserves the original Phase 00 rationale; canonical role requirements remain active.

Identity owns a minimal CandidateProfile keyed to its user; account, Candidate membership and profile are created in a local transaction. Admission owns application-specific data linked by immutable IDs. This avoids distributed account/profile transactions and requires no messaging. Public registration has no role-selection contract. Primary roles are Candidate, CommissionMember and Administrator; migrate Applicant/Committee with tested compatibility rather than treating them as permanent extra roles. Consequences: profile details and migration mapping must be designed in Phases 01/04, and registration rollback must be tested.

## ADR-004 — Authenticated REST communication

Status: Accepted target, 2026-12-09. Basis: project architecture requirements.

Use authenticated internal REST, typed HttpClient implementations, constrained service credentials, timeouts, cancellation and explicit idempotency/failure handling. Services validate credentials even on internal networks. No Kafka or other messaging infrastructure unless a genuine requirement is identified and explicitly approved. Browser token transport remains a Phase 04 security decision, not an implicit localStorage default.

## ADR-005 — Scoring configuration and genuine strategies

Status: Accepted target, 2026-12-09. Basis: class-specific formulas and Strategy Pattern requirement.

Admission stores versioned validated declarative formula configuration; Ranking BLL owns a scoring interface, separate meaningful concrete strategies and DI/key selection. At least two distinct calculation behaviors must be demonstrated. Use decimal, never executable administrator code. Snapshot formula/strategy versions with runs. Consequences: decide supported configuration contract, precision, rounding, grade normalization and missing-component rules in Phase 08. Existing ScoreFormula fields alone are not a Strategy implementation.

## ADR-006 — Allocation, publication, and proposed tie policy

Status: Accepted algorithm/history target; equal-score details **Proposed**, 2026-12-09.

Use applicant-proposing deferred acceptance with approved-only applications, ordered preferences, class-specific scores and capacities. Execution creates an immutable input/result snapshot; publication is a separate authorized operation and history is retained. The proposed comparator is calculated score, Mathematics, Bulgarian Language, configured admission grade component (descending), then immutable application registration number (ascending). It is a project-specific proposal, not official Bulgarian policy. Research.md only records an incomplete proposal; no approved detailed policy was found in the initial inspection.

Consequences: record policy approval before Phase 09 acceptance/operational ranking; preserve any existing approved policy discovered later and reconcile explicitly. Define grade component/scale, registration-number uniqueness and precision semantics. Do not block unrelated phase work waiting for this decision.

## ADR-007 — Compose database isolation

Status: Accepted target design, 2026-12-09. Basis: three owned databases and isolated database networks.

Use one SQL Server container per business service, a persistent volume per SQL container, a private database network per service/SQL pair and no published SQL ports by default. Gateway and frontend do not join database networks. Migration jobs access only their owner's database. Health checks distinguish liveness/readiness and startup dependencies have bounded recovery. Consequence: local resource cost is higher than a shared SQL instance; Phase 01 records available resources and Phase 03 verifies actual isolation/persistence. Do not silently relax isolation to meet resource constraints.

## ADR-008 — Runtime preservation and support conflict

Status: Phase 02 runtime upgrade implemented and verified (ADR-012). The following preserves the Phase 01 version-selection evidence and migration rationale. Date: 2026-12-09.

Observed: Directory.Build.props targets net8.0, global.json pins SDK 8.0.425, Identity/EF dependencies and dotnet-ef are 8.0.31. Local SDKs include 8.0.425 and 10.0.401. Both baseline .NET and frontend builds passed during Phase 00.

Microsoft states that .NET 8 reached end of support on **2026-11-10**, before the Stage 2 deadline. Sources checked 2026-12-09: [Microsoft end-of-support announcement](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/) and [official support policy](https://dotnet.microsoft.com/en-us/platform/support/policy). .NET 10 is listed as an active LTS release by the support policy.

Decision: make no runtime/package edits in this documentation phase. The supported-dependency requirement justifies a necessary upgrade rather than treating unsupported .NET 8 as the final supported platform. Use .NET 10 LTS as the migration candidate; Phase 01 verifies compatibility and records the exact supported SDK/runtime/EF/Identity/YARP/container versions, and Phase 02 implements and validates the upgrade. Preserve regression behavior and migration compatibility. Do not claim that installing another SDK upgrades projects pinned by global.json.

Phase 01 outcome: select net10.0, **SDK 10.0.405**, **ASP.NET Core/.NET runtime 10.0.16**, and **10.0.16** for EF.SqlServer/Design, Identity.EntityFrameworkCore/UI, JwtBearer, Microsoft.AspNetCore.OpenApi and dotnet-ef wherever used. Use **Yarp.ReverseProxy 2.3.0**. The official download/support pages list that SDK/runtime as current .NET 10 LTS; NuGet flat-container nuspec requests verified package availability and net10.0 dependency groups; [YARP guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/getting-started?view=aspnetcore-10.0) supports .NET 8 or later. Sources checked 2026-12-09: [download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [EF.SqlServer package](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/10.0.16), [NuGet metadata API](https://api.nuget.org/v3-flatcontainer/microsoft.entityframeworkcore.sqlserver/10.0.16/microsoft.entityframeworkcore.sqlserver.nuspec).

Selected container tags, confirmed present through MCR tags/list on the audit date: `mcr.microsoft.com/dotnet/sdk:10.0.405-noble`, `mcr.microsoft.com/dotnet/aspnet:10.0.16-noble`, `mcr.microsoft.com/mssql/server:2022-CU27-GDR2-ubuntu-22.04`. Registry evidence: [SDK tags](https://mcr.microsoft.com/v2/dotnet/sdk/tags/list), [ASP.NET tags](https://mcr.microsoft.com/v2/dotnet/aspnet/tags/list), [SQL Server tags](https://mcr.microsoft.com/v2/mssql/server/tags/list). Phase 03 must resolve/pin deployment digests, verify selected SQL patch/support and actual pull/start against available resources; tag presence alone is not a security or runtime verification. Recheck supported patches when implementation begins rather than freezing a stale advisory state.

The host currently has SDK 10.0.401/runtime 10.0.12, not the selected patched pair. Phase 02 must provision the selected SDK safely, update global.json/Directory.Build.props/package references/tool manifest together, review [EF 9](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-9.0/breaking-changes) and [EF 10 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/breaking-changes), and run build/Identity/query/migration regressions. Metadata compatibility is verified; upgraded compilation, password compatibility, SQL 2022 imports and containers remain unverified. Phase 01 installs no SDK or backend package and changes no runtime pins. Keep current frontend resolutions after clean npm ci/build/strict diagnostic; select exact versions for new frontend libraries against peer/engine requirements in Phase 10.

## ADR-009 — Preserve branding and language boundaries

Status: Accepted target, 2026-12-09. Basis: project requirements and inspected styles.

Keep EduApply and its existing green/teal identity, neutral backgrounds and clean surfaces. The navy/blue fallback applies only if no identity exists, which is not the observed case. Bulgarian UI and academic Chapter 2; English source/contracts/technical documents/commits. Existing Bulgarian academic/historical documentation remains preserved. Consequences: frontend modernization extracts coherent design tokens instead of silently rebranding.

## Open decision register

Track outcomes here and in the relevant phase before accepting dependent features:

| Question | Resolve by | Required evidence |
| --- | --- | --- |
| Selected runtime/package/image tuple and preservation plan | Phase 01 selection complete; implement/verify 02–04 | ADR-008 metadata and ARCH migration sequence; upgraded runtime tests still required |
| Legacy role/data/route preservation and extension ownership | Phase 01 plan complete; confirm optional delivery scope before 09 | ADR-010/011; no deletion or stakeholder scope approval inferred |
| Submission/correction time boundaries and required data/document policy | Phases 05–06 | Explicit rules with boundary/negative tests |
| Registration-number scope and atomic allocation | Phase 06 | Stable unique numbering and concurrency/resubmission tests |
| Browser token transport, refresh storage and CSRF/CORS | Phase 04 | Threat-informed design and authentication tests |
| Snapshot consistency, idempotency and concurrent edit semantics | Phases 06–09 | Versioned contracts and failure/concurrency tests |
| Strategy schema, precision/rounding, grade component and missing data | Resolved in Phase 08; Phase 09 must apply it to persistence/comparison | ADR-018, four strategies, exact decimal/optional/version tests and real previews |
| Proposed equal-score policy | Adopted by explicit Phase 09 fallback instruction | ADR-019, literal frozen criteria and five-level comparator tests; no supervisor/legal approval invented |
| Stage carry-over/enrollment effects and publication visibility | FirstStageOnly-v1 and own-only publication adopted in 09 | Later stages/reruns after publication rejected; occupancy/confirmation extensions remain future scope |
| Private storage limits/types/retention and audit scope | Before relevant upload/history acceptance | Documented controls and access/version tests |

Add new decisions only when needed. Do not invent stakeholder approval, legal authority, or completed implementation.

## ADR-010 — Additive extraction, offline import and tested cutover

Status: Accepted engineering migration plan, 2026-12-09; implementation/rehearsal pending. Basis: verified legacy schema/SQL version and preservation requirements.

Retain the original Web/Services/Data/Models, InitialCreate history and source database through additive scaffolding and regression testing. Create three new owned migration sets/databases. Transfer any actual deployment data with protected logical export and owner-specific offline import, stable subject/domain IDs or explicit mappings, role/profile reconciliation and count/value/file verification. Runtime services never read the old combined store or peer databases. The local source is 17.x and the planned SQL 2022 target is 16.x; a physical backup cannot be used as a downgrade-import shortcut. Preserve source backup on a compatible engine for recovery.

Source for the backup limitation, checked 2026-12-09: [Microsoft backup/restore troubleshooting](https://learn.microsoft.com/en-us/troubleshoot/sql/database-engine/backup-restore/backup-restore-operations). A schema/data logical migration must be rehearsed; selecting an older supported SQL engine does not establish that an arbitrary existing deployment is downgrade-compatible.

Identity import must preserve hashes/IDs/memberships, handle unprovisioned registered users explicitly and test logins before cutover; no password reset or cookie-to-JWT conversion is assumed. Legacy ranking rows with no input/publication evidence remain labeled legacy history, not invented snapshots. Rollback after target writes requires pause/reconciliation rather than reverting to stale source. ARCH contains the ordered gates. No export/import or database mutation is performed during Phase 01.

## ADR-011 — Preserve academic extensions without implicit service growth

Status: Accepted preservation/ownership plan, 2026-12-09; optional Stage 2 workflow delivery requires an explicit scope/rule decision before Phase 09. Basis: Introduction.md goal 7, legacy Enrollment/Notification entities and placeholder pages.

Do not delete enrollment/notification goals or their data merely because the newer Phase 00 feature list focuses on application/ranking. Admission owns enrollment, using published Ranking result IDs by value through authenticated REST if that extension is implemented. Preserve existing notification rows with recipient subject IDs; future notices stay with their owning domain, composed by the frontend if needed. No fourth service/database, central notification broker, email sender or fake unread-count UI is implied. Ranking retains authoritative publication/results; Admission does not duplicate its algorithm/publication policy. Phase 09 must record stage eligibility/reservation/capacity/concurrency rules and obtain any required business scope decision before promising enrollment behavior; pending scope is visible in traceability and the plan.


## ADR-012 — Phase 02 profile boundary, conventions and limited shared code

Status: Implemented architecture/contracts; registration workflow remains Phase 04. Date: 2026-12-09. Basis: explicit Phase 02 ownership instructions supersede the Phase 00 Identity-owned CandidateProfile decision.

Identity owns accounts/roles/authentication/basic identity; Admission owns CandidateAdmissionProfile with unique IdentitySubjectId stored by value, plus admission records. Identity's typed provisioning client calls Admission's reserved authenticated PUT contract. Successful registration must await complete provisioning before activation/success; partial failures require durable inactive state/idempotent reconciliation, not a fictional distributed atomic transaction. Implement/test that workflow in Phase 04; no provisioning endpoint is exposed now. Existing Applicant data remains in the legacy database until the protected import phase.

API → BLL → DAL is enforced by architecture tests with no reverse/cross-service references. The user permits API→DAL only for necessary composition; the current implementation needs no such exception because BLL forwards DAL registration. Shared ServiceDefaults contains only HTTP/configuration/transport/pagination technical conventions, no EF access or business types. Each consumer owns its BLL contracts; corresponding producer/contract tests are required when endpoints are implemented.

Use /api/v1 and /internal/v1 paths; preserve legacy demo aliases through the same Admission implementation. Internal typed clients require configured HTTPS origins/scoped bearer credentials, finite timeouts/cancellation, redacted headers, no redirects/cookies and no automatic retries. Authentication issuance/scopes/rotation are Phase 04, not a completed security implementation. Gateway blocks /internal and has no forwarding routes until Phase 03. Health distinguishes process liveness from absent database/routing readiness; readiness 503 is intentional.

The public React tree moves intact to src/frontend; only its Applications proxy target changes to Admission. Old starter hosts are removed after actual compatibility verification. The original MVC host, source database, migration history and academic materials stay available, with grouped legacy models split by file. No duplicate active demo catalog or target persistence shortcut is introduced.

Runtime selection in ADR-008 is now implemented and verified: local ignored SDK 10.0.405, net10.0, runtime 10.0.16, EF/Identity/dotnet-ef 10.0.16. Restore/build, original Identity logins/role gates and migration-model consistency passed. Test packages resolved from NuGet: xUnit 2.9.3, runner 4.0.2, Microsoft.NET.Test.Sdk 18.13.0; integration host package 10.0.16. No vulnerability advisory was reported for solution dependencies by configured sources at verification time. Compose, new database migrations/imports, JWT workflows, strategies and ranking are later phases.

## ADR-013 — Owner-local migration jobs and bounded infrastructure verification

Status: Implemented configuration/local verification; Docker runtime unverified under the explicit Phase 03 exception. Date: 2026-12-09. ADR-012's no-routing/no-migration statements describe its prior-phase state, superseded here.

Use three SQL Server 2022 containers and logical names IdentityDb, AdmissionDb and RankingDb. Preserve Stage 1 source data/migrations. New owner-specific EF InitialBaseline migrations model only migrated Identity/profile data; Ranking deliberately has no invented domain tables yet. Fluent configurations bound strings, profile UTC timestamp and explicit Restrict deletes. Precision accompanies real score entities in later phases.

Owner --migrate jobs run before APIs with separate admin/runtime connections and SQL session locks across database creation, migrations and principal setup. EF owns schema; parameterized/quoted administrative bootstrap creates owning runtime users/data roles and denies migration-history writes, without passwords in migration source. Bounded retries apply to startup connections, not HTTP writes. SQL-auth provisioning/least privilege remains unverified in containers; LocalDB integrated-auth tests proved schema concurrency/replay/retention/readiness only.

Five networks, four persistent volumes, no default SQL host ports, digest-pinned base manifests, non-root .NET images and Admission-only private file mount implement the topology. Three jobs are initialization containers, not extra business services/databases. Reserve proxy IPs outside the dynamic pool; trust configured proxy hops only. External production TLS offload requires trusted Nginx scheme configuration; development defaults are localhost HTTP. No production security/authentication claim precedes Phase 04.

YARP implements owner prefixes/auth aliases, same-origin frontend support, body/time limits and Development-only Swagger routes. Protected route metadata currently denies all access pending JWT integration; internal paths are blocked independently. Service authorization remains Phase 04+. Routing and infrastructure health do not establish business workflow completion.

The Phase 03 user explicitly permits recording unverified runtime checks if Docker is unavailable. Config/base/SSMS/production validation, native migrations and 18 tests passed; Compose startup/status failed because the Linux engine pipe is absent. Implementation/documentation closes under that exception only. Carry image build, container health/network/SQL-login/private-volume/restart persistence as an unresolved release gate, not a passed check; never destroy volumes to recover an environment issue.

## ADR-014 — Identity sessions, provisioning and transport security

Status: Implemented and verified natively with SQL/HTTPS; container/SMTP execution unverified. Date: 2026-12-10.

Use ASP.NET Core Identity's password hashing, validation, lockout and single-use Data Protection reset tokens in Identity's three layers. Add basic UserProfile, hashed refresh families and minimal event-only authentication audit data in Identity DAL; academic CandidateAdmissionProfile remains Admission-owned. The new additive IdentityAuthentication migration retains baseline Identity tables/history and source Stage 1 is untouched. Canonical role initialization merges Applicant/Committee names and memberships/claims safely; unknown roles stop for explicit repair. This is not an implicit legacy database import/cookie cutover.

Return successful Candidate registration only after authenticated Admission profile provisioning confirms the immutable subject. Persist pending state, retry identical provisioning under SQL locks/unique subject, and recover through a background worker and credential-checked registration/login retries. An incomplete account cannot authenticate. Recovery never reactivates a deactivated account. No distributed transaction, messaging or peer database access is added.

Use five-minute RS256 access JWTs (private PKCS8 key only in Identity; SPKI public key elsewhere) with issuer/audience/signature/expiry validation and explicit role/sub/version/session claims. Rotate SHA-256-hashed random refresh values in a seven-day absolute session family under a per-user SQL lock. Reuse commits family revocation before 401; concurrent refresh must be single-flight on the client and has no grace window. Password/role/status changes revoke sessions/version. Live validation through narrowly scoped authenticated HTTPS checks gives immediate cross-service revocation and fails closed on Identity outage; accept the latency/availability coupling until measurement justifies a documented bounded cache.

Browser refresh cookies use __Host-, Secure, HttpOnly, SameSite=Strict, Path=/; access tokens remain in memory. All auth POSTs require ASP.NET antiforgery protection, including login/register. Bearer-only administrator mutations do not use cookie authentication. Sensitive endpoint rate limits and Identity lockout complement role and BLL checks. Last active admin demotion/deactivation is serialized globally, with per-user session locking. Candidate accounts cannot be converted into privileged accounts by generic role assignment.

The project requested its own JWT service; this is a closed platform session protocol, not an OAuth/OIDC authorization server for external clients. Per-caller/recipient random opaque service credentials with recipient-held hashes/scopes are appropriate for the present three-service scope. This explicitly replaces the earlier prospective short-lived internal-token plan in SERVICE_CONTRACTS; no automatic service-credential/key rotation is claimed. Use a standard authority/managed credentials if external integrations or operational scale require one.

All internal and gateway-to-owner traffic uses HTTPS; normal trust or explicit development certificate pins require correct names/dates. Nginx serves HTTPS and verifies gateway TLS. Sensitive service/gateway routes reject HTTP. Health/demo reads remain available. Disable outbound environment proxies for internal clients, redirects/cookies and automatic write retries. Generate ignored, per-owner private development material with ACLs; persist/encrypt Identity Data Protection keys. Development seeding is optional and environment-driven, never Production. Default reset delivery is disabled; private development outbox files are not emails. An SMTP adapter exists but real delivery is unverified.

See [actual API contracts, configuration and limitations](AUTHENTICATION.md). Guidance: [Microsoft JWT bearer validation](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0), [Microsoft antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0), and [OWASP session management](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html). These sources inform the controls; they do not certify the application or verify its deployment.

Phase 04 dependency validation found Microsoft.Bcl.Cryptography 10.0.2 transitively selected by the JWT dependency graph. Pin 10.0.16 explicitly in technical defaults to address [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg); upgrading only the runtime does not replace an older standalone package. Restore/build and the full SQL-backed suite passed after the override.

## ADR-015 — Admission configuration, stage timing and versioned definitions

Status: Implemented and verified with SQL/HTTP/native TLS; Docker runtime remains unverified. Date: 2026-12-10.

Admission owns campaign/stage/school/program/class/subject/formula/component/audit entities in separate DAL files/configurations. School-specific programs have a composite alternate key; classes enforce program/school consistency through a composite FK. Codes are normalized and unique globally for schools/subjects, per school for programs and per campaign for classes. All references use Restrict deletion; no configuration DELETE API exists. Identity alone retains commission/user accounts. Actual schema: [ER source](diagrams/admission-er.mmd).

Choose a conservative lifecycle: Draft → Active → Archived or Draft → Archived. Activation validates at least one active class, complete active dependencies, contiguous valid stages and a first opening not already passed. It freezes campaign/stages/classes/capacities/assignments and referenced school/program configuration. This prevents invalidating applications/results without querying a peer database or fabricating ranking snapshots. Archive retains data and requires all configured publication timing gates elapsed for an active campaign; it does not assert actual results are published. Phase 09 must add actual run/publication lifecycle checks. Relaxation of frozen edits needs explicit tested snapshot/revision semantics.

Use injected TimeProvider and explicit UTC ISO inputs. Opening bounds are inclusive; closing/correction/review deadlines exclusive. Correction runs during review and closes no later than review close; ranking/publication timing gates are inclusive. Stage states derive from authoritative time, not an arbitrary administrator flag. PublicationTimeReached is never a published-result state. Adjacent stage schedules cannot overlap; eligibility carry-over remains undecided. [Business/API rules](ADMISSION_ADMINISTRATION.md) give exact inequalities and status rules.

Formula edits always create immutable family versions; classes pin an explicit version row. Required components reference configurable exam/grade subjects and decimal coefficients, never executable expressions. Only WeightedExams/NormalizedWeightedExams and ToEven/AwayFromZero metadata are accepted. Input precision is at most four places; subject code/scale/type cannot mutate once referenced. No temporary scoring engine is introduced. Phase 08 must implement genuine distinct strategies and mathematical schema consistency/output semantics; Phase 09 must snapshot capacities, formula/subject metadata and versions. Current reserved Ranking consumer DTOs must be aligned with structured definitions before those producers operate.

Serialize configuration writes with an owning SQL application lock/local transaction plus rowVersion client checks; commit non-sensitive field-name audit metadata with the entity write. This deliberately favors correctness over concurrent admin throughput; future submission/snapshot consistency must respect the same boundary or implement a tested revision protocol. Dedicated per-domain stores/services keep EF in DAL, validation/permissions in BLL and controllers thin without a generic repository.

Operational public reads use SQL and return only active referenced campaign data, dates, capacities and human-readable formula metadata. The unchanged React demo retains its explicitly labeled /api/catalog/campaigns compatibility route. The versioned campaign route now means operational data, with empty pages or 503 instead of fallback samples; this is an intentional contract transition. No candidate/private-profile/audit/concurrency information is public.


## ADR-021 — Candidate browser persistence and historical presentation

Status: Accepted for Phase 11 (2026-12-14).

Use the Phase 10 same-origin HTTPS/memory-session client for all Candidate reads, JSON mutations and authenticated private bytes. Persist wizard sections explicitly through the existing Admission operations; replace the application rowVersion after every child write and invalidate dependent observations. Official scores and submission windows come from the backend. Retain one requestId per submission intent/version for an uncertain retry, without generic write retries. Keep unsaved private values in memory, with link/unload warnings and visible saved/unsaved states.

Use dnd-kit pointer/keyboard reordering plus explicit move buttons, followed by atomic ordered-list replacement. Accept .NET GUID response values without requiring an RFC UUID variant: the existing EF SQL sequential GUIDs are legitimate route identifiers. Request idempotency IDs still use crypto.randomUUID().

Show frozen personal/application/calculation evidence after submission. Resolve school/campaign/stage labels from the public catalog when available; the existing Ranking snapshot does not contain every display label. Preserve explicit unavailable/ID fallbacks for archived data instead of inventing or rewriting historical records. Adding immutable display metadata is a future additive contract decision. Browser Back/Forward interception and SMTP delivery certification are outside this phase's verified behavior; explicit saves remain essential.

Consequences: no service/database migration, shared database access, duplicate score algorithm, browser token storage or private public-file URL is introduced. See [Candidate portal](CANDIDATE_PORTAL.md) and [progress](IMPLEMENTATION_PROGRESS.md) for routes and actual verification.


## ADR-022 — Commission workspace evidence and scope metadata

Phase 12 extends only the Commission API presentation data. Admission lists activated or archived campaign/stage pairs represented in the authorized submitted cohort and returns queue counts from the exact saved submission JSON. The detail response enriches selected class IDs with the owning school/program metadata. This uses the existing Admission SQL read boundary and needs no migration. Historic score previews still select the submitted revision and call Ranking. The browser keeps file bytes in a revocable object URL and decisions use the two existing concurrency versions.


## ADR-023 — Administrator reporting and publication boundaries

Admission provides scoped operational aggregates and safe application/audit projections from its own database. Identity provides exact role filtering. Ranking keeps the existing class snapshots and adds a bounded class-ID result filter before paging. The browser combines these authorized HTTP views for presentation. Document content and private reviewer comments remain within the Candidate and Commission access policies. No schema migration or ranking algorithm change is needed. See [Administrator portal](ADMINISTRATOR_PORTAL.md).
