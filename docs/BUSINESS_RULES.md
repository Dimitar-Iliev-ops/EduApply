# EduApply business rules

## Implemented Phase 09 ranking and capacity rules

The Phase 09 request explicitly instructs use of the proposed comparator when no existing approved policy is found. None was found; **ScoreMathBulgarianGradeRegistration-v1 is now adopted project policy** under that instruction (ADR-019), not an assertion of supervisor approval or Bulgarian legal rules. Order is class canonical score, configured Mathematics, Bulgarian, configured class grade descending, then immutable registration ascending. Optional missing tie values rank below every present value, including real zero; no missing score is fabricated. Store the literal criteria, subject scales/selectors and versions in every completed run.

Only actual current Approved submitted revisions with completed approval evidence participate. Admission captures the full source atomically under its owning transaction lock; Ranking retains/revalidates its immutable copy, uses the Phase 08 engine independently per class, records academically ineligible preferences with explanations and excludes those choices from proposals. Capacity-constrained applicant-proposing deferred acceptance, strict per-class priority and final invariant checks govern all assignments. No universal score sorting exists.

Execution creates Pending/Running then Completed or Failed, with durable history/logs and transactional all-or-nothing snapshots/scores/results. A campaign-wide SQL session lock serializes execution/publication across replicas. Same request UUID/content returns its existing run; a new UUID creates a new stage version. Interrupted Pending/Running work is marked Failed after acquiring its released lease; nothing is implicitly resumed/published. Publication is a separate Administrator command with UTC lower bound, rowVersion and full frozen-input replay/score/result comparison. Only the latest successfully Completed version can publish; publication is atomic/audited and Candidate queries expose only owned Published outcomes.

**FirstStageOnly-v1:** allocate only stage sequence 1. Before publication each new version recomputes original capacity; unpublished matches reserve nothing. After publication all assignments are conservatively reserved: reject every further execution/replacement publication for that campaign and every later-stage allocation. No confirmation/enrollment/withdrawal/carry-over workflow is invented. Implement and audit occupancy provenance before relaxing this guard. This is the documented restriction explicitly permitted by the Phase 09 scope. Admission archival retains history and timing-based closure; it neither asserts publication nor releases published seats. Existing frozen source replays and Ranking history remain valid. No public aggregate/candidate list is exposed. [Exact contracts, invariants, worked example and complexity](architecture/ranking-algorithm.md).

## Implemented Phase 08 scoring rules

Ranking BLL implements four genuine DI-resolved strategies: WeightedExams (raw weighted academic results), NormalizedWeightedExams (fixed-weight normalized average), ExamAndGrade (raw exams plus normalized grade points), and SpecializedProgram (normalized entrance exam points plus raw exams and an entrance threshold). Admission owns immutable formula families, subjects and class assignments; it calls Ranking's authoritative validator on content creation/update and campaign activation. The Phase 08 request raises the earlier two-strategy minimum to at least three; four are implemented. Exact formulas, examples, routes and classes are in the [score Strategy contract](architecture/score-strategy.md), ADR-018 and the actual class diagram.

Every definition pins its content version, strategy implementation version and FinalOnly-v1 numeric policy. Use decimal, no explicit intermediate rounding, then one final rounding to 0–4 places with configured ToEven/AwayFromZero. Compare and persist that canonical total in Phase 09. Raw/mixed/specialized maximum must equal the rounded theoretical maximum; normalized maximum is the canonical output scale. Required missing/invalid inputs have no total. Optional omitted terms remain explicit null breakdown entries, and normalized denominators retain all configured weights. Below an academic threshold gives a valid score with IsEligible=false; AcademicInputsOnly never implies approval or allocation eligibility. No arbitrary code or fallback formula is accepted.

Administrator previews may use unsaved definitions; Candidate previews use only owned selected classes/current editable data or the actual saved submission. CommissionMember previews use submitted revisions within the existing staff scope. Changing a family creates a new row; older class assignments stay pinned. Older mathematically inconsistent metadata is preserved and produces validation errors, never silently rewritten. Create a corrected version/new campaign for frozen assignments. Phase 09 now implements ranking execution, persisted scores, immutable snapshots and separate publication, and adopts the project comparator under its explicit fallback instruction.

## Implemented Phase 07 commission rules

[Commission contracts and use cases](COMMISSION_REVIEWS.md) and ADR-017 implement the previously reserved review transitions. CommissionMember scope is all saved submitted applications in activated campaigns; archived history is readable, mutation requires active campaign/review time. No school/campaign assignments exist. Candidate/Administrator cannot use reviewer permissions. Start claims a submission to its reviewer; only that reviewer decides with both expected SQL rowVersions. No implicit takeover/reassignment exists.

UnderReview → Approved revalidates frozen evidence and file hashes; UnderReview → ReturnedForCorrection requires a meaningful mandatory comment and an open correction window. Current candidate edits do not change submitted reviewer evidence. All review rows/comments/snapshots/history survive correction/resubmission; owning candidates read comments but cannot edit/delete them. The real return/correction/resubmit/approval journey closes Phase 06's cross-phase gate, as recorded in progress. Ranking eligibility is private/scoped, active matching stage after availability, Approved plus actual completed approval of the current submission only. It is live preflight data; Phase 09 uses a separate complete immutable source for actual ranking/run/publication.

## Implemented Phase 06 candidate rules

[Candidate contracts](CANDIDATE_APPLICATIONS.md) and ADR-016 define the current Admission candidate backend. They supersede the earlier direct Submitted → Approved/Returned target transitions: review must pass through UnderReview and the return state is ReturnedForCorrection. Exactly one profile/campaign application, a globally unique immutable SQL sequence registration number assigned at draft creation (gaps allowed), current rowVersion and server UTC gates are enforced. Drafts are editable before application close; returned content only during [review open, correction deadline). No candidate mutation of Submitted/UnderReview/Approved is permitted through any content endpoint.

Submission requires valid live Identity names/email, birth date, city/address, previous school, at least one active same-campaign preference, every configured formula/eligibility result within its decimal scale, and a private EducationCertificate object. EducationCertificate and the ten-file/5 MiB limits are project policies, not legal requirements. Missing scores never become zero. An atomic submit/resubmit writes content snapshot/history/audit; identical requestId/command/source-rowVersion retries do not duplicate submissions. Profile edits cannot rewrite frozen personal information. Files stay private, validated, hashed and conservatively retained/reconciled as specified in the contract. Staff retrieval/review transitions and the real return-to-approval round trip are implemented and verified in Phase 07. Ranking outcomes remain separate from application approval.

## Implemented Phase 05 configuration and time rules

[Admission administration contracts](ADMISSION_ADMINISTRATION.md) and ADR-015 define the current backend. All seven admin resources require Administrator in API/BLL, validated references, rowVersion and a local entity/audit transaction. Names/codes/ranges/unique scopes are validated; deletion is not exposed. Programs belong to schools and composite database FKs prevent mismatched classes. Subjects include configurable exam/grade scales; optional class eligibility points to a subject plus a minimum on that scale.

Campaigns start Draft. Activation requires a complete valid active graph and contiguous stages from 1, no later than the first opening. Activation freezes configuration, including class capacity/formula assignments, to protect future submitted/published history; structural changes need a new campaign. Draft may archive directly; Active may archive only after configured publication timing gates. Archive never deletes history or claims that ranking was executed/published. Actual execution/publication belongs to Ranking under ADR-019; archival never releases its published places.

Stage UTC chronology is application open < close <= review open < correction deadline <= review close <= ranking availability <= publication timing. Submission is [open,close), correction [review open,correction deadline), review [review open,review close); ranking/publication timing are inclusive lower bounds. TimeProvider is authoritative. Phase 06/07 must additionally enforce ownership, completeness and application state; these time flags alone grant no operation. Display Europe/Sofia; do not accept unqualified/local timestamp inputs. PublicationTimeReached does not expose results.

Formula versions are append-only content, with distinct primary IDs within a DefinitionId family; existing classes never move to a new version automatically. Ordered subject components and coefficients are validated decimal data. Subject code/range/type freeze once referenced. Phase 08 supersedes the original two-key metadata-only/required-only schema with the implemented registry, validated mathematics and explicit optional-input policy above. Complete frozen metadata must be included in Phase 09 snapshots. Phase 09 adopts the configured five-level project comparator in ADR-019; configuration changes cannot rewrite it in preserved runs.

Public operational endpoints expose only active campaigns and configuration offered by active classes, with dates and configured seat capacities. They contain no candidate/profile/document/audit data or rowVersion. An unassigned formula/school and draft/archived campaign are not public. The old explicitly labeled demo alias remains separate. These are configuration features, not completed Candidate, Commission or Ranking workflows.

These rules define the Stage 2 target. They are project-specific requirements, not a claim of compliance with official Bulgarian admission legislation. Observed gaps and proposed choices remain visible in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md).

## Roles, registration, and access

Exactly three primary roles exist: **Candidate**, **CommissionMember**, **Administrator**. A public registration request cannot select a role, create a commission account, or grant administrative access. Successful registration must complete the Identity account/Candidate membership and an Admission-owned candidate admission profile before reporting success or allowing candidate authentication. Phase 02 supersedes the earlier Identity-owned-profile plan: provisioning uses recoverable authenticated REST with a stable immutable subject and idempotent admission profile creation (ADR-012). It is not a cross-database atomic transaction. Failed or partially completed provisioning must remain inactive and recoverable; Phase 04 implements and tests durable retry/recovery; see [authentication contracts](AUTHENTICATION.md). Admission owns academic/application details and the profile linked to the Identity subject by value.

Candidate operations are restricted to the authenticated candidate's own records. Commission members review submitted records within their authorized campaign scope, if campaign assignment is introduced. Administrators manage campaign configuration, commission accounts and rankings. Administrative status does not automatically grant unrelated candidate/reviewer actions. Use explicit authorization policies for any additional permitted operation. UI visibility is never the enforcement boundary.

Legacy Applicant and Committee roles map to Candidate and CommissionMember through a migration with regression tests; Administrator keeps its name. Do not create two competing permanent role vocabularies or invalidate existing accounts silently.

## Campaigns and applications

- Administrators manage campaigns/stages, schools/programs/classes, subjects, capacities, formulas and commission accounts. Validate references, uniqueness and allowed ranges server-side. Published history must not change when configuration changes.
- Preserve the existing invariant of at most one application per candidate per campaign, enforced in BLL and by a database unique constraint. This extends the baseline to multiple schools through campaign classes, not duplicate applications for each school.
- Candidate drafts contain required personal data, exam results, documents and ordered class preferences. Preferences must refer to valid classes in the same campaign, have no duplicates and have contiguous priorities starting at 1. Reordering is atomic and protected against concurrent edits.
- Assign a globally unique immutable SQL bigint sequence registration number at draft creation (ADR-016); gaps are allowed. Corrections/resubmissions retain the number for deterministic tie-breaking. Do not substitute a mutable display position.
- Submission requires complete valid data, required accepted document uploads and at least one valid preference, during the permitted campaign/stage period. Backend time is authoritative. Store timestamps in UTC and display Europe/Sofia.
- Draft/ReturnedForCorrection are editable by the owner in their respective documented windows. Submitted/UnderReview/Approved content is locked. Correcting a return requires resubmission and a new review; it never reapproves the application.
- Do not silently allow post-deadline corrections. The exact window boundary convention, any separate correction deadline, required document types, exam/grade ranges and missing-value handling must be recorded before the corresponding workflow is marked complete.

Required workflow:

| From | Action and actor | To | Preconditions |
| --- | --- | --- | --- |
| No application | Create, Candidate | Draft | Own profile and valid campaign; no duplicate |
| Draft | Submit, Candidate | Submitted | Complete valid input and open submission period |
| Submitted | Start review, CommissionMember (Phase 07) | UnderReview | Authorized review period/version |
| UnderReview | Return, CommissionMember (Phase 07) | ReturnedForCorrection | Mandatory nonblank reason, recorded reviewer/time |
| ReturnedForCorrection | Correct and resubmit, Candidate | Submitted | Valid corrected data and permitted correction period |
| UnderReview | Approve, CommissionMember (Phase 07) | Approved | Required data/documents verified; recorded reviewer/time |

The baseline also has Rejected/document/enrollment enum values. Their existence is not evidence of implemented transitions. Do not invent a rejection, withdrawal, approval-reversal, or next-stage process; decide compatibility and any required transitions in Phase 01 and later ADRs. Review decisions must use concurrency checks and maintain an audit history instead of overwriting all previous comments.

## Documents and review

Validate upload size, allowed content types/signatures and safe filenames; generate storage keys and enforce authorized retrieval. Do not trust the extension or client MIME type alone. Keep files private, outside public static directories and Git. Define replacement/version behavior so review cannot approve an obsolete document version. Never expose another candidate's documents through guessable IDs or storage paths.

Commission members must inspect submitted applications and their documents, then approve or return them. Returns always carry a meaningful comment visible to the candidate. Unresolved required document problems prevent approval. Review status and the application version must be consistent. Only **Approved** applications from the authoritative frozen input set can participate in ranking.

## Configurable scoring and Strategy Pattern

Each class selects a versioned formula consisting of a registered strategy key/version and validated declarative parameters. Different classes may use different formulas. The implemented IScoreCalculationStrategy and four distinct concrete Ranking BLL classes are selected through DI and ScoreStrategyResolver. No central calculation switch is used. New strategies require an implementation and registration; parameter changes need no recompilation. Tests demonstrate different class scores and extension without changing the calculator.

Admission validates owned references and delegates mathematical validation to Ranking; Ranking revalidates and computes using the documented decimal policy. Never use eval, dynamic scripts, arbitrary C#/SQL expressions, or administrator-provided executable code. Reject unknown strategies, missing required components and invalid coefficients instead of silently assigning a default score. Phase 09 uses this same calculator/policy for actual snapshots, execution, persistence, comparisons and publication replay.

## Ranking algorithm

Use **applicant-proposing deferred acceptance**, with a strict class-specific comparator. A global candidate sort by a single score is forbidden because each class can calculate a different score.

1. Obtain and persist a consistent versioned input snapshot of eligible Approved applications, their ordered preferences and academic components, class capacities, formula versions, and the approved equal-score policy.
2. Start with every eligible applicant unmatched and every class holding an empty provisional set. Each unmatched applicant proposes to the next untried class on their preference list.
3. That class considers its current holders plus the new proposal, compares them using its own calculated scores and the deterministic comparator, and retains up to its capacity.
4. A rejected or displaced applicant proposes to the next untried preference. Repeat until nobody unmatched has an untried preference. Each applicant proposes to each listed class at most once.
5. Persist final matches and unmatched outcomes against the immutable run/snapshot. A candidate has at most one match, capacities are never exceeded, and no preference outside the submitted list can be assigned.

Provisional holdings are internal algorithm state, not published admissions. Validate termination, deterministic replay, capacity limits, eligibility and absence of blocking candidate/class pairs under the selected comparator. Processing order must not alter the final assignment when the preferences/comparators are strict.

### Adopted equal-score project policy (Phase 09)

No existing approved detailed comparator was found in the repository. [Research.md](Research.md) proposes an extra exam criterion followed by a stable identifier but explicitly leaves the details unresolved. The explicit Phase 09 fallback instruction adopts the following **project-specific policy**, recorded in ADR-019:

1. Higher calculated score for the class.
2. Higher Mathematics exam score.
3. Higher Bulgarian Language exam score.
4. Higher configured admission grade component.
5. Lower immutable application registration number.

Use this lexicographic order, not a weighted combination of tie-breakers. Each run configures a Grade subject per class and distinct Mathematics/Bulgarian ExamScore subjects; freeze their scales. Missing optional tie values rank below every present value and then continue to the next criterion. Full mathematical equality uses the recorded decimal precision/rounding policy, not a floating-point epsilon. Do not implement lotteries or undocumented fallback rules. If a previously approved policy is discovered, preserve it, record the evidence and record a new policy version in an ADR before changing future behavior; preserved runs must retain their exact prior meaning.

## Execution, publication, and history

Administrator-triggered execution creates a new run with input snapshot/version, formula/strategy and comparator versions, timestamps, actor, status, and results. A failed/incomplete run cannot be published. Concurrent or repeated commands require defined idempotency/concurrency behavior. New runs never overwrite historical runs or mutate their input snapshots.

Publication is a separate authorized operation against a completed validated run. Candidate result queries must return only published results and enforce ownership. Publication visibility of aggregate or public lists must be decided explicitly; never disclose candidate personal data by default. Record who published which run and when. FirstStageOnly-v1 currently forbids replacement publication and all further executions after publication; any future relaxation must retain all prior outcomes and audited occupancy provenance.

Phase 09 adopts FirstStageOnly-v1 as described above: later stages and reruns after publication are rejected, preserving seats/history until an audited occupancy/enrollment/carry-over workflow is implemented. No multi-stage allocation or implicit release is claimed.

## Implemented Phase 04 account rules

The new Identity Service has exactly Candidate, CommissionMember and Administrator. Registration accepts no role and rejects unknown request fields. Pending Admission profile creation returns 503 and blocks session issuance until confirmed; retries are idempotent and a durable-state recovery worker runs every 30 seconds. Identity UserProfile stores basic names; Admission owns the academic profile.

Administrators can create commission accounts, page/filter/view safe account data, activate/deactivate accounts and replace CommissionMember/Administrator roles. Candidate accounts cannot be converted to privileged roles. The last active, registration-complete administrator cannot be deactivated or demoted, including serialized concurrent mutations. Every status/role/password change revokes all account sessions. No account-delete API exists.

Refresh values rotate; reusing an old value revokes that session family. Concurrent refresh requires a single-flight client; there is no grace window. Logout invalidates the session immediately across services. Password reset is single-use/30 minutes and has no guaranteed email delivery without configured SMTP; private development outbox files are not delivered emails. Access claims, profile completion and deactivation are backend decisions, never client-supplied identity/roles. [AUTHENTICATION.md](AUTHENTICATION.md) defines transport, validation, recovery and delivery limits.

Stage 1 roles/cookies/database remain preserved in the legacy host. Canonical-role reconciliation in the new Identity database is tested without resetting hashes; importing actual source users/profiles and switching the login host remains an explicit backed-up cutover operation, not an automatic side effect of Phase 04.
