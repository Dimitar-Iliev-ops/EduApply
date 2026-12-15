# EduApply development plan

Stage 2 deadline: **2026-12-18**, Europe/Sofia. These phases specify order and acceptance, not a claim that the remaining scope fits the available time. Phase 01 must assess schedule risk without silently dropping requirements. The Phase 00 inspection is preliminary input; it does not mark Phase 01 complete.

## Working protocol and common completion gate

Before each phase, read [AGENTS.md](../AGENTS.md) and its referenced documents, inspect Git status and relevant implementation, confirm prerequisites, and implement the requested scope incrementally. Preserve user changes and legacy functionality throughout migration. Dependencies can be scaffolded in an earlier phase, but unfinished downstream behavior remains explicitly pending.

A phase is complete only when its acceptance criteria below and applicable [testing guidelines](TESTING_GUIDELINES.md) pass, integrated behavior is verified, no blocking issue remains for that scope, relevant documentation agrees with implementation, and validated changes have a meaningful local commit. Record status, features, exact evidence, decisions, unresolved issues and commits in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md). A successful build alone does not establish a working business workflow.

Use statuses: Not started, In progress, Blocked (with cause), Complete (with evidence). A dependency blocked by an unapproved business policy must be explicit, not disguised as completion. Record revisions honestly; no fabricated/backdated commits or push without authorization.

## Phase 00 — Project initialization and permanent instructions

Scope: preliminary inspection, the nine permanent instruction/engineering files, document navigation and validated local documentation commit. Acceptance: files exist, agree on the target, separate observed/proposed facts, preserve baseline behavior and user changes, and cover all requested phases and academic delivery. Check links, whitespace, Git diff/status and commit contents. No application implementation.

## Phase 01 — Repository analysis

Prerequisite: Phase 00. Acceptance: reproducible inventory of project/dependency references, endpoints, data schema/migrations, security, UI and tests; baseline build/run evidence where environment permits; documented gaps and migration map. Resolve the runtime lifecycle plan (ADR-008), legacy role/data compatibility, enrollment/notification scope and schedule risk. Establish the remaining business decisions with evidence/owners. Preserve existing approved policy if discovered. Do not mark the phase complete with unexplained build or environment failures.

Phase 01 deliverables: [REPOSITORY_AUDIT.md](REPOSITORY_AUDIT.md), [REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md), expanded entity/operation/internal API map and protected data migration/cutover sequence in ARCHITECTURE.md, and ADR-008/010/011. Environment failures and absent test suites are recorded honestly; an audit can finish while future runtime acceptance remains blocked. Optional enrollment/notification delivery and unresolved business policies remain explicit later gates, not silently approved or dropped. Do not start Phase 02 automatically after the audit commit.

## Phase 02 — Multi-service and three-layer architecture

Prerequisite: Phase 01. Acceptance: Identity, Admission and Ranking each have separate API/BLL/DAL projects; dependency graph is API → BLL → DAL with no cycles or cross-service references. Thin endpoints/controllers and separated model files establish the conventions. Catalog/Applications responsibilities transition into Admission with documented API compatibility. Legacy functionality remains verified or replaced equivalently before retirement. Complete any justified runtime upgrade with aligned SDK/EF/tooling and regression evidence. Solution builds and architecture dependency checks pass.

Execution sequence: provision/verify the selected supported SDK tuple from ADR-008; scaffold additively; split entities/DTOs; move owned model/query behavior and BLL registration; keep original projects/migrations runnable; establish reference-graph checks and actual xUnit discovery; rerun Stage 1 Identity/catalog smoke evidence. No source database import/deletion is required for compile-only scaffolding. Stop if credentials/data would be overwritten. SQL/container import remains a separate controlled Phase 03/04 task under ADR-010.

## Phase 03 — Databases, Docker Compose and API Gateway

Prerequisite: Phase 02. Acceptance: exactly three owned SQL Server databases and service migration sets; repeatable empty-database/upgrade setup through EF migrations; YARP routes the service APIs; Compose runs the target topology with configuration variables, persistent volumes, liveness/readiness and isolated database networks. Validate gateway routing, startup failure/recovery, data persistence after container recreation and peer database isolation. No committed secrets or private uploads. Document safe startup/shutdown/migration commands. Schema grows in subsequent phases using migrations.

Audit prerequisites: enable a working Linux Docker daemon and verify its resource budget (only 2.39 GiB RAM was free at the audit sample); resolve image digests/current patches; add .env-variant/private-upload/backup exclusions before creating files; rehearse three new EF histories and logical import rather than restoring 17.x LocalDB backups onto the selected 16.x SQL engine. No `down -v`, source reset or destructive database recreation is part of normal verification.

## Phase 04 — Identity and authentication

Phase 03's explicit user scope permits recording unavailable Docker runtime checks: implementation and available validation can close under that exception, while image execution, container isolation/health and volume persistence remain release gates. This does not claim successful Docker startup or substitute native tests for container checks. See [infrastructure evidence](INFRASTRUCTURE.md) and ADR-013. Phase 04 does not start automatically.

Prerequisite: Phase 03. Acceptance: Identity, JWT issuance/validation and refresh rotation/revocation/reuse handling work; public registration completes Candidate membership and recoverable Admission profile provisioning before success/activation and cannot escalate roles; legacy roles/accounts are migrated safely; commission accounts are administrator-managed. Internal REST authentication and typed HttpClient credential handling are verified. Record browser token transport and CSRF/CORS choices. Test valid/invalid tokens, expiry, logout, role denial, registration rollback and refresh replay. No Candidate/CommissionMember workflow is assumed implemented merely by login success.

Phase 04 delivered the scoped authentication gate on 2026-12-10: real Candidate registration/profile recovery, all auth/password/session/admin-account operations, canonical role migration, JWT/live-session policies, scoped HTTPS credentials and native SQL/HTTP tests. [AUTHENTICATION.md](AUTHENTICATION.md) fixes the Phase 10 client protocol. Stage 1 source-user import/cutover is not automatic; preserve its backup/reconciliation/original-user login gate before retiring the legacy host. Docker/SMTP operational verification remains explicit in progress. Do not start Phase 05 without its own user request.

## Phase 05 — Administration backend

Prerequisite: Phase 04. Acceptance: authorized validated APIs manage campaigns, stages, schools, programs, classes, subjects, capacities, versioned formula configuration and commission accounts (through Identity ownership). Reject invalid references, inconsistent periods and unauthorized changes. Configuration and history changes are audited; concurrency is handled. Formula configuration may initially use a validated supported-schema contract, with actual scoring verified in Phase 08. API/integration tests cover CRUD, permissions and validation.

Phase 05 implementation supplies real SQL-backed configuration/admin/public APIs, versioned formula metadata, conservative history protection, audited rowVersion writes and controlled-clock stage gates. [ADMISSION_ADMINISTRATION.md](ADMISSION_ADMINISTRATION.md) fixes the Phase 06/07 inputs and Phase 08/09 integration obligations. Formula calculation, snapshots and actual publication are not delivered by these metadata endpoints. Phase 06 must use active owned configuration plus ownership/status checks alongside the documented half-open time windows. Do not start it automatically.

## Phase 06 — Candidate backend

Prerequisite: Phase 05. Acceptance: profile-linked application drafts, academic results, private uploads/downloads, unique contiguous preferences and atomic reorder, immutable registration numbers, period-checked submission and correction/resubmission work. Ownership, required data, window boundaries and concurrent edits are enforced. Required snapshot/version input semantics are designed for ranking. Review-return integration is verified once Phase 07 exists; do not close this acceptance item early. Test private file access, hostile uploads, duplicate applications and deadline edges.

The requested Candidate scope is implemented in [CANDIDATE_APPLICATIONS.md](CANDIDATE_APPLICATIONS.md): real profile/draft/results/preferences/file/history/validation/submit/resubmit APIs and an additive migration. SQL tests seed returned state explicitly to verify correction boundaries and retained history without pretending reviewer APIs exist. Candidate scope can be reported verified after its checks; the phase register keeps the cross-phase review integration gate open until Phase 07. Reuse these DTOs, snapshots, state machine and protected storage in Phase 07, adding properly scoped staff access rather than a second document subsystem. Do not start Phase 07 automatically.

## Phase 07 — Commission backend

Prerequisite: Phase 06. Acceptance: commission queues, submitted application/document review, approve and return with mandatory comments, version checks and audit history work. Returned applications can be corrected/resubmitted and approved applications qualify for snapshot export. Test stale decisions, invalid transitions, unauthorized roles and candidate privacy. Close the cross-phase correction integration gate for Phase 06 here.

Phase 07 implements the review gate in [COMMISSION_REVIEWS.md](COMMISSION_REVIEWS.md): globally scoped activated-campaign submitted evidence for CommissionMember only, claimed reviewer ownership, dual rowVersions, saved-revision files, mandatory return comments, real SQL dashboard and private live approved eligibility. The real Candidate return/correction/resubmit/approval journey closes Phase 06's integration item once its executed results are recorded. Native verification waits for real UTC boundaries; no runtime clock override or fabricated snapshot exists. Phase 08 should consume saved academic/formula-version preview inputs and add genuine strategies/breakdowns. Phase 09 must still create frozen approved input/configuration snapshots rather than using live eligibility pages as run data. Do not start Phase 08 automatically.

## Phase 08 — Strategy Pattern

Prerequisites: Phase 05 configuration and Phase 07 verified academic data. Acceptance: genuine interface, separate concrete strategies with at least three meaningful calculation behaviors, DI/key resolution, validated class-specific configuration and versioned formula contracts. Document exact decimal precision, rounding, ranges, grade normalization, missing data and proposed-policy approval status. Unit tests prove different classes/formulas produce expected exact scores and reject invalid configuration; snapshots pin strategy/configuration versions. No executable administrator formulas.

Phase 08 delivers four distinct DI-resolved strategies, immutable implementation/policy metadata, mathematical maxima validation, optional-input semantics and real Administrator/own Candidate/saved Commission previews. [score-strategy.md](architecture/score-strategy.md), its actual PlantUML class source and ADR-018 define the exact engine. SQL/unit/native verification and commands are in progress. Existing invalid development maxima are preserved and require corrected versions/new campaigns for frozen assignments. No actual Ranking snapshot/run/publication/result persistence or frontend is claimed. Phase 09 must reuse IScoreCalculationService and FinalOnly-v1, preserve canonical decimal totals with formula/strategy/policy versions, and align reserved snapshot DTOs with full structured definitions. Do not start it automatically.

## Phase 09 — Ranking Service

Prerequisites: Phases 06–08 integration. The explicit Phase 09 fallback request adopts the project equal-score policy in ADR-019; no supervisor/legal approval is invented. Acceptance: authenticated consistent Admission snapshot transfer, applicant-proposing deferred acceptance, deterministic class comparators, approved-only eligibility, capacity and one-match invariants, failed-run handling, idempotency/concurrency, separate execution/publication and retained snapshots/history. Decide/test stage carry-over and publication privacy. Test displacement, differing class scores, all tie levels, no blocking pairs, replay and publication access. Candidate APIs reveal only published owned results.

Phase 09 delivers the backend ranking journey in [ranking-algorithm.md](architecture/ranking-algorithm.md): complete immutable approved source capture, copied RankingDb evidence, genuine class scores, shared strict comparator, applicant-proposing deferred acceptance, SQL campaign leases/failed recovery, transactional results and separate replay-validated publication with owned results. FirstStageOnly-v1 intentionally blocks later stages and reruns after publication until audited occupancy/enrollment/carry-over exists. Optional enrollment/notice delivery remains future scope under that explicit restriction. Acceptance evidence and commands are in progress. No role React/Chapter 2/container runtime completion is inferred. Do not start Phase 10 automatically.

## Phase 10 — Frontend foundation

Prerequisites: gateway/auth contracts from Phases 03–04; may proceed once those are stable. Acceptance: required foundation libraries, explicit TypeScript strict settings, shared EduApply tokens/components, Bulgarian text, React Router role layouts, typed gateway client, TanStack Query integration, accessible form/error/toast/dialog patterns and tests. Login/refresh/logout work with the documented token transport. Verify responsive/keyboard behavior and real loading/empty/error states. No nonfunctional dashboard actions or invented statistics.

Phase 10 delivers the responsive Bulgarian design system, public operational catalog, login and registration, protected role summaries and the shared HTTPS gateway session client. The Candidate, Commission and Administrator workflow screens continue in their dedicated phases. Refer to [the frontend guidelines](FRONTEND_GUIDELINES.md) for routes, component contracts and verification.

## Phase 11 — Candidate frontend

Prerequisites: Phase 10 and candidate/review/ranking APIs as each flow requires. Acceptance: real API-backed profile/application workflow, exam results, private document management, dnd-kit preferences plus keyboard/button reordering, period-aware submission, returned reasons/corrections and published results. Playwright verifies candidate journey, form errors, mobile behavior and ownership denial. No placeholder action counts as delivered behavior.

Phase 11 implementation and validation are recorded in [progress](IMPLEMENTATION_PROGRESS.md), with the complete page/API inventory in [Candidate portal](CANDIDATE_PORTAL.md). Stop after Candidate acceptance; Commission/Administrator workflows remain later phases.

## Phase 12 — Commission frontend

Prerequisites: Phases 07 and 10. Acceptance: real review queue/table/filter states, private document inspection, clear submitted data and history, approval/return with mandatory comment, confirmations and concurrency feedback. Keyboard and responsive acceptance plus component/E2E review workflows pass.

## Phase 13 — Administrator frontend

Prerequisites: Phases 05, 08–10. Acceptance: usable configuration CRUD, commission accounts, validated formula editor, real statistics where available and distinct run/publication/history screens. Confirm consequential actions and show server validation/conflicts. Verify permission denial, formula errors and run-versus-publication behavior through API-backed E2E tests across responsive layouts.

## Phase 14 — Integration and quality assurance

Prerequisites: all preceding implementation acceptance gates. Acceptance: complete registration → draft → submission → return/correction → approval → ranking → separate publication → candidate result journey, plus administration/review denial tests. Fresh Compose startup/migrations and persistence/isolation checks pass. Backend, frontend and E2E suites cover critical business rules, uploads, token refresh, concurrency, deterministic ranking and accessibility/responsiveness. Record reproducible commands, actual coverage if measured, remaining nonblocking limitations and resolved defects. No invented coverage threshold or security certification.

## Phase 15 — Chapter 2 and final delivery

Prerequisite: Phase 14. Acceptance: Bulgarian **Глава 2. Проектиране и технологии** covers the actual system/layers/REST communication, all three database ER diagrams, three role-specific UML use-case diagrams, algorithm and equal-score policy, technology choices, Strategy implementation and justification, security/access control, relevant diagrams and real code examples. Diagrams/claims are checked against the delivered revision. Include reproducible setup/demo/test instructions, decisions, limitations, final evidence and clean intended Git state. Create the final local delivery commit; commit/push validated changes under the user's standing authorization; merging/deploying still requires separate explicit authorization.

## Delivery risk and implementation checkpoints (Phase 01 assessment)

There are nine calendar days from the 2026-12-09 audit to the 2026-12-18 submission date; the time of day is unspecified. The remaining scope includes new workflows, service/database extraction, a justified runtime upgrade, almost all role UI, tests and Chapter 2. There is no evidence-based estimate supporting a promise that all fourteen phases fit. Treat schedule risk as high; do not mark unfinished requirements complete or drop mandatory stack/quality gates to fit the deadline.

Use the following evidence checkpoints rather than speculative completion dates:

1. Architecture/runtime compiles while legacy smoke stays green (02); Docker/resources and three stores/gateway are proven (03).
2. A real Candidate can register and submit; a commission member can return/correct/approve through authorized APIs (04–07). Candidate correction completion remains open until the cross-phase test passes.
3. Exact decimal strategies and approved comparator feed deterministic ranking with a frozen snapshot and separate publication (08–09). Decide enrollment/notice extension delivery and stage effects before this gate.
4. The frontend foundation can begin once gateway/auth contracts stabilize; role screens use the complete route inventory in the audit and traceability IDs to avoid omissions (10–13). This is a dependency option for later work, not authorization to skip or automatically start a phase.
5. Integrated role journeys, SQL/container/privacy/concurrency/UI checks and evidence-backed Bulgarian Chapter 2 close delivery (14–15).

Unresolved choices have responsible roles: project owner confirms comparator/extension scope/stage policy; implementation engineer proposes time/document/numbering/security contracts with tests before the relevant phase gate. The audit records these gates without inventing stakeholder approval. After every implemented requirement, update its traceability classification with actual evidence and the progress register. Current-session GitHub synchronization/PR review requested by the user after Phase 01 is a separate follow-up; it does not authorize Phase 02 implementation.
