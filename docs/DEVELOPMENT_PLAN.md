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

## Phase 02 — Multi-service and three-layer architecture

Prerequisite: Phase 01. Acceptance: Identity, Admission and Ranking each have separate API/BLL/DAL projects; dependency graph is API → BLL → DAL with no cycles or cross-service references. Thin endpoints/controllers and separated model files establish the conventions. Catalog/Applications responsibilities transition into Admission with documented API compatibility. Legacy functionality remains verified or replaced equivalently before retirement. Complete any justified runtime upgrade with aligned SDK/EF/tooling and regression evidence. Solution builds and architecture dependency checks pass.

## Phase 03 — Databases, Docker Compose and API Gateway

Prerequisite: Phase 02. Acceptance: exactly three owned SQL Server databases and service migration sets; repeatable empty-database/upgrade setup through EF migrations; YARP routes the service APIs; Compose runs the target topology with configuration variables, persistent volumes, liveness/readiness and isolated database networks. Validate gateway routing, startup failure/recovery, data persistence after container recreation and peer database isolation. No committed secrets or private uploads. Document safe startup/shutdown/migration commands. Schema grows in subsequent phases using migrations.

## Phase 04 — Identity and authentication

Prerequisite: Phase 03. Acceptance: Identity, JWT issuance/validation and refresh rotation/revocation/reuse handling work; public registration creates Candidate/profile atomically and cannot escalate roles; legacy roles/accounts are migrated safely; commission accounts are administrator-managed. Internal REST authentication and typed HttpClient credential handling are verified. Record browser token transport and CSRF/CORS choices. Test valid/invalid tokens, expiry, logout, role denial, registration rollback and refresh replay. No Candidate/CommissionMember workflow is assumed implemented merely by login success.

## Phase 05 — Administration backend

Prerequisite: Phase 04. Acceptance: authorized validated APIs manage campaigns, stages, schools, programs, classes, subjects, capacities, versioned formula configuration and commission accounts (through Identity ownership). Reject invalid references, inconsistent periods and unauthorized changes. Configuration and history changes are audited; concurrency is handled. Formula configuration may initially use a validated supported-schema contract, with actual scoring verified in Phase 08. API/integration tests cover CRUD, permissions and validation.

## Phase 06 — Candidate backend

Prerequisite: Phase 05. Acceptance: profile-linked application drafts, academic results, private uploads/downloads, unique contiguous preferences and atomic reorder, immutable registration numbers, period-checked submission and correction/resubmission work. Ownership, required data, window boundaries and concurrent edits are enforced. Required snapshot/version input semantics are designed for ranking. Review-return integration is verified once Phase 07 exists; do not close this acceptance item early. Test private file access, hostile uploads, duplicate applications and deadline edges.

## Phase 07 — Commission backend

Prerequisite: Phase 06. Acceptance: commission queues, submitted application/document review, approve and return with mandatory comments, version checks and audit history work. Returned applications can be corrected/resubmitted and approved applications qualify for snapshot export. Test stale decisions, invalid transitions, unauthorized roles and candidate privacy. Close the cross-phase correction integration gate for Phase 06 here.

## Phase 08 — Strategy Pattern

Prerequisites: Phase 05 configuration and Phase 07 verified academic data. Acceptance: genuine interface, separate concrete strategies with at least two meaningful calculation behaviors, DI/key resolution, validated class-specific configuration and versioned formula contracts. Document exact decimal precision, rounding, ranges, grade normalization, missing data and proposed-policy approval status. Unit tests prove different classes/formulas produce expected exact scores and reject invalid configuration; snapshots pin strategy/configuration versions. No executable administrator formulas.

## Phase 09 — Ranking Service

Prerequisites: Phases 06–08 integration and recorded approval of the equal-score policy. Acceptance: authenticated consistent Admission snapshot transfer, applicant-proposing deferred acceptance, deterministic class comparators, approved-only eligibility, capacity and one-match invariants, failed-run handling, idempotency/concurrency, separate execution/publication and retained snapshots/history. Decide/test stage carry-over and publication privacy. Test displacement, differing class scores, all tie levels, no blocking pairs, replay and publication access. Candidate APIs reveal only published owned results.

## Phase 10 — Frontend foundation

Prerequisites: gateway/auth contracts from Phases 03–04; may proceed once those are stable. Acceptance: required foundation libraries, explicit TypeScript strict settings, shared EduApply tokens/components, Bulgarian text, React Router role layouts, typed gateway client, TanStack Query integration, accessible form/error/toast/dialog patterns and tests. Login/refresh/logout work with the documented token transport. Verify responsive/keyboard behavior and real loading/empty/error states. No nonfunctional dashboard actions or invented statistics.

## Phase 11 — Candidate frontend

Prerequisites: Phase 10 and candidate/review/ranking APIs as each flow requires. Acceptance: real API-backed profile/application workflow, exam results, private document management, dnd-kit preferences plus keyboard/button reordering, period-aware submission, returned reasons/corrections and published results. Playwright verifies candidate journey, form errors, mobile behavior and ownership denial. No placeholder action counts as delivered behavior.

## Phase 12 — Commission frontend

Prerequisites: Phases 07 and 10. Acceptance: real review queue/table/filter states, private document inspection, clear submitted data and history, approval/return with mandatory comment, confirmations and concurrency feedback. Keyboard and responsive acceptance plus component/E2E review workflows pass.

## Phase 13 — Administrator frontend

Prerequisites: Phases 05, 08–10. Acceptance: usable configuration CRUD, commission accounts, validated formula editor, real statistics where available and distinct run/publication/history screens. Confirm consequential actions and show server validation/conflicts. Verify permission denial, formula errors and run-versus-publication behavior through API-backed E2E tests across responsive layouts.

## Phase 14 — Integration and quality assurance

Prerequisites: all preceding implementation acceptance gates. Acceptance: complete registration → draft → submission → return/correction → approval → ranking → separate publication → candidate result journey, plus administration/review denial tests. Fresh Compose startup/migrations and persistence/isolation checks pass. Backend, frontend and E2E suites cover critical business rules, uploads, token refresh, concurrency, deterministic ranking and accessibility/responsiveness. Record reproducible commands, actual coverage if measured, remaining nonblocking limitations and resolved defects. No invented coverage threshold or security certification.

## Phase 15 — Chapter 2 and final delivery

Prerequisite: Phase 14. Acceptance: Bulgarian **Глава 2. Проектиране и технологии** covers the actual system/layers/REST communication, all three database ER diagrams, three role-specific UML use-case diagrams, algorithm and equal-score policy, technology choices, Strategy implementation and justification, security/access control, relevant diagrams and real code examples. Diagrams/claims are checked against the delivered revision. Include reproducible setup/demo/test instructions, decisions, limitations, final evidence and clean intended Git state. Create the final local delivery commit; publishing/pushing still requires explicit authorization.
