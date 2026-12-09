# EduApply architecture decisions

Established 2026-12-09. Accepted target decisions are requirements for future implementation, not claims that code already implements them. Proposed decisions remain unresolved. Record amendments with date, reason, consequences, evidence and affected phases; never silently revise a historical result.

## ADR-001 — Three business services and a gateway

Status: Accepted target, 2026-12-09. Basis: Phase 00 project requirements.

Use Identity, Admission and Ranking plus YARP and React. Admission owns both the public catalog and application/review configuration. Transition starter Catalog/Applications APIs to Admission rather than introducing a fourth business service/database. Preserve working demo/MVC behavior until tested replacements exist. Consequence: the existing seven-project solution is a baseline to migrate, not the target architecture. Phases 01–03 must document route and data compatibility.

## ADR-002 — Per-service layers and database ownership

Status: Accepted target, 2026-12-09. Basis: explicit architecture requirements.

Each business service has separate API/BLL/DAL projects with API → BLL → DAL references only, no cycles and no cross-service project references. BLL exposes registration to API; API does not directly reference DAL. Every service owns its SQL Server database/migrations. Cross-service data travels as typed REST contracts, never shared EF objects, SQL joins or cross-database FKs. Consequence: the legacy combined AdmissionDbContext cannot become a shared persistence layer. Extraction/data migration must be planned and verified in Phases 01–03.

## ADR-003 — Atomic public registration and role vocabulary

Status: Accepted target design, 2026-12-09. Basis: mandatory Candidate registration/profile invariant and single-owner databases.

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

Status: Existing runtime preserved in Phase 00; supported-runtime migration required, exact SDK/package set pending Phase 01 compatibility verification. Date: 2026-12-09.

Observed: Directory.Build.props targets net8.0, global.json pins SDK 8.0.425, Identity/EF dependencies and dotnet-ef are 8.0.31. Local SDKs include 8.0.425 and 10.0.401. Both baseline .NET and frontend builds passed during Phase 00.

Microsoft states that .NET 8 reached end of support on **2026-11-10**, before the Stage 2 deadline. Sources checked 2026-12-09: [Microsoft end-of-support announcement](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/) and [official support policy](https://dotnet.microsoft.com/en-us/platform/support/policy). .NET 10 is listed as an active LTS release by the support policy.

Decision: make no runtime/package edits in this documentation phase. The supported-dependency requirement justifies a necessary upgrade rather than treating unsupported .NET 8 as the final supported platform. Use .NET 10 LTS as the migration candidate; Phase 01 verifies compatibility and records the exact supported SDK/runtime/EF/Identity/YARP/container versions, and Phase 02 implements and validates the upgrade. Preserve regression behavior and migration compatibility. Do not claim that installing another SDK upgrades projects pinned by global.json.

## ADR-009 — Preserve branding and language boundaries

Status: Accepted target, 2026-12-09. Basis: project requirements and inspected styles.

Keep EduApply and its existing green/teal identity, neutral backgrounds and clean surfaces. The navy/blue fallback applies only if no identity exists, which is not the observed case. Bulgarian UI and academic Chapter 2; English source/contracts/technical documents/commits. Existing Bulgarian academic/historical documentation remains preserved. Consequences: frontend modernization extracts coherent design tokens instead of silently rebranding.

## Open decision register

Track outcomes here and in the relevant phase before accepting dependent features:

| Question | Resolve by | Required evidence |
| --- | --- | --- |
| Exact supported runtime/package versions and migration plan | Phase 01, implement Phase 02 | Lifecycle/compatibility sources, build and legacy regression plan |
| Legacy data/roles/routes, enrollment and notification scope | Phase 01 | Repository inventory, approved scope and migration map |
| Submission/correction time boundaries and required data/document policy | Phases 05–06 | Explicit rules with boundary/negative tests |
| Registration-number scope and atomic allocation | Phase 06 | Stable unique numbering and concurrency/resubmission tests |
| Browser token transport, refresh storage and CSRF/CORS | Phase 04 | Threat-informed design and authentication tests |
| Snapshot consistency, idempotency and concurrent edit semantics | Phases 06–09 | Versioned contracts and failure/concurrency tests |
| Strategy schema, precision/rounding, grade component and missing data | Phase 08 | Formula examples and exact decimal tests |
| Approval of the proposed equal-score policy | Before Phase 09 acceptance | Recorded approval/source and comparator tests |
| Stage carry-over/enrollment effects and publication visibility | Phase 09 | Explicit eligibility/capacity/privacy rules and tests |
| Private storage limits/types/retention and audit scope | Before relevant upload/history acceptance | Documented controls and access/version tests |

Add new decisions only when needed. Do not invent stakeholder approval, legal authority, or completed implementation.
