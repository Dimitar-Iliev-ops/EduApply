# Score calculation and Strategy Pattern — Phase 08

Phase 09 now uses this same calculator over preserved definitions for actual deferred acceptance, stores canonical decimal(18,4) scores/full breakdowns, and replays them before publication. [ranking-algorithm.md](ranking-algorithm.md) and ADR-019 supersede the historical Phase 08 future-execution/persistence statements below. No separate preview/ranking formula or numeric policy was introduced; optional academic eligibility still differs from actual approval/allocation eligibility.

Ranking BLL owns all mathematics. Admission owns subjects, immutable formula versions, classes, recorded academic inputs and access rules; it sends structured values through a scoped typed HTTPS client. React does not calculate scores. Read [business rules](../BUSINESS_RULES.md), [administration](../ADMISSION_ADMINISTRATION.md), [Candidate](../CANDIDATE_APPLICATIONS.md), [Commission](../COMMISSION_REVIEWS.md), ADR-018 and [executed evidence](../IMPLEMENTATION_PROGRESS.md).

## Actual class structure and extension

`IScoreCalculationStrategy` receives a `ValidatedScoreFormula` and `CandidateScoreContext`; it validates its specific configuration, describes its formula, declares its theoretical maximum and calculates a `ScoreStrategyEvaluation`. Four production implementations are registered by `ScoringRegistration.AddScoreCalculation`:

| Actual class | Configured key / implementation version | Genuine behavior |
| --- | --- | --- |
| WeightedExamScoreStrategy | WeightedExams / 1 | Sum coefficient × raw academic result; accepts ExamScore and Grade for compatibility with the reserved existing key |
| NormalizedWeightedScoreStrategy | NormalizedWeightedExams / 1 | Normalize every scale to 0..1, take a fixed-weight average and multiply by the configured output maximum |
| ExamAndGradeScoreStrategy | ExamAndGrade / 1 | Raw weighted exams plus normalized grade fractions multiplied by their configured point weights |
| SpecializedProgramScoreStrategy | SpecializedProgram / 1 | Scale a mandatory entrance exam to 0..100 before weighting, retain other exam values raw, and enforce an entrance qualification minimum |

`ScoreStrategyResolver` builds a dictionary keyed by exact strategy key and implementation version from DI's IEnumerable<IScoreCalculationStrategy>. It rejects duplicate registrations; an unsupported key/version returns a clear validation error. There is no central calculation switch. `ScoreCalculationService` performs shared schema/input validation, resolves the strategy, invokes it, applies common class eligibility and rounds the final total. `ScoringMath` supplies bounded shared normalization/term/breakdown helpers; `ScoreRoundingPolicy` owns the single numeric policy. The concrete classes hold different rules rather than differently named copies of one algorithm.

`ScorePreviewService` enforces the technical scope and delegates to that same `IScoreCalculationService`. It performs no alternative preview calculation. The future Phase 09 run implementation must consume that calculator over its frozen input definitions; no ranking executor is invented here. Direct calculator versus HTTP/adapter consistency tests verify the available entry points, not a nonexistent allocation run.

Adding a strategy over the existing structured data requires a new implementation and DI registration. The resolver/calculator, Admission validation and SQL key constraint do not need another branch/allowlist edit. The test-only `QuadraticTestStrategy` demonstrates this without becoming a production strategy. Different parameters/classes need no recompilation. Changing an implemented algorithm requires a new strategy implementation version and formula family version while retaining old implementations; never silently change v1 behavior.

Source: [interface](../../src/services/Ranking/EduApply.Ranking.BLL/Scoring/IScoreCalculationStrategy.cs), [resolver](../../src/services/Ranking/EduApply.Ranking.BLL/Scoring/ScoreStrategyResolver.cs), [calculator](../../src/services/Ranking/EduApply.Ranking.BLL/Scoring/ScoreCalculationService.cs), [registration](../../src/services/Ranking/EduApply.Ranking.BLL/Scoring/ScoringRegistration.cs), [actual class diagram](../diagrams/strategy-class-diagram.puml).

## Formula data and exact project examples

Definitions contain formula ID/family/version when saved, name, strategy key/version, pinned policy version, maximum, output decimal places/midpoint mode, ordered components, and optional entrance subject/minimum. Components carry subject ID/code/name/type/minimum/maximum, positive coefficient and required flag. Admission loads these scales from its own configured subjects; Candidate/Commission cannot supply counterfactual formulas or another applicant's data. No C#/JavaScript/SQL expressions, scripts, reflection-based class loading or expression evaluation is accepted.

Let norm(x) = (x - configured subject minimum) / (configured maximum - configured minimum). All inputs must be on that scale. For a Grade subject, the ExamAndGrade coefficient is the maximum grade point contribution; for an exam, it is the ordinary raw-score multiplier.

| Example | Configured calculation | Inputs | Exact canonical score / maximum |
| --- | --- | --- | --- |
| Technology | 2 × MATH + 2 × BG + 40 × norm(GRADE) | MATH 80/100; BG 90/100; GRADE 5 on 2..6 | 370 / 440 |
| Language | MATH + 3 × BG + 40 × norm(GRADE) | Same recorded inputs | 380 / 440 |
| Specialized | 2 × (100 × norm(ENTRANCE)) + MATH + BG; ENTRANCE >= 12 | ENTRANCE 16 on 0..20; MATH 80; BG 90 | 330 / 400 |
| Raw weighted compatibility | 2 × MATH + 2 × BG + 40 × raw GRADE | MATH 80; BG 90; GRADE 5 | 540 / 640 |
| Normalized weighted average | 500 × (2 × norm(MATH) + 2 × norm(BG) + 40 × norm(GRADE)) / 44 | Same inputs | 379.55 / 500 |

These are project examples, not official Bulgarian admission regulations. A 0..20 entrance result is converted before weighting; merely renaming a raw weighted formula would yield a different result. ExamAndGrade requires exam and grade components. SpecializedProgram accepts exam components only and requires its designated entrance component to be mandatory, with a threshold on the original raw scale. Weighted/normalized strategies reject entrance-only parameters.

At least one component must be mandatory. Missing mandatory results invalidate the score and leave totalScore null. Missing optional results remain explicit `OmittedOptional` breakdown entries with null input/transformed/contribution values; they never become recorded zero scores. Optional terms are omitted from sums. NormalizedWeightedExams keeps the denominator equal to all configured weights, so omission does not increase a candidate's relative score. A provided zero remains an actual numeric input when the subject scale allows it. JSON score fields are required even when zero is valid, including the Candidate exam-result endpoint.

Duplicate/unsupported input subjects, unsupported result types, non-increasing scales, out-of-range values and more than four fractional input places are rejected. Components number 1–32 with distinct subjects and contiguous unique sequences; coefficients are >0 and <=100, with up to four decimal places. Subject ranges are increasing within 0..1000. Required class eligibility may refer to a separate configured subject, which must also be present. Falling below class/entrance minima yields IsValid=true and a calculable total, but IsEligible=false with explicit Eligibility issues. Missing/invalid data yields no total. EligibilityScope is `AcademicInputsOnly`: neither flag establishes approval, ranking eligibility, allocation or publication.

## Numeric policy, maxima and history

Every formula pins `FinalOnly-v1`, plus strategy implementation version 1 for the current strategies. Use .NET decimal throughout (28–29 significant digits; division has decimal's finite representation). Never explicitly round intermediate components. Aggregate first, then call decimal.Round exactly once with the configured DecimalPlaces (0–4) and midpoint mode ToEven or AwayFromZero. Unsupported parameters never silently select another mode. TotalScore is the canonical score for comparisons/persistence; UnroundedTotal and component terms explain it. Phase 09 must compare canonical totals within each class, not floating-point approximations or unrounded alternatives. The equal-score comparator remains separately proposed/unapproved.

Examples: 3.005 rounds to 3.00 with ToEven or 3.01 with AwayFromZero at two places; 3.015 rounds to 3.02 in both. Two unrounded 1.005 contributions yield 2.01, not 2.00. Component Contribution is the weighted transformed term. For NormalizedWeightedExams these terms are weighted fractions; apply the printed global scale and denominator to obtain UnroundedTotal, rather than assuming they are already final score points.

For weighted/mixed/specialized definitions, MaximumScore must equal the canonical rounded theoretical maximum computed from all configured components at their maxima. For normalized definitions it is the positive output scale and must already conform to the output rounding policy. Bounds are >0 through 1000000. Thus a theoretical unrounded maximum 0.01522756 can have canonical maximum 0.02 at two places; an arbitrary over-declared ceiling is rejected. No capping/clamping hides an inconsistent formula. A result outside validated bounds fails.

Admission stores exam/grade scales/results/coefficients/entrance thresholds as decimal(10,4) and formula maximum as decimal(12,4). Output totals have at most four places. `ScoreRoundingPolicy` declares the Phase 09 persistence contract decimal(18,4), with policy/strategy/formula identities retained. No score-result table, persisted ranking score or completed ranking-run consistency is claimed in Phase 08; those must be implemented and verified in Phase 09 with this same calculator/policy.

The additive Admission migration `20261210140031_ScoreStrategyConfiguration` adds strategy/policy versions and nullable entrance fields/FK, replaces the two-key SQL allowlist with structural constraints and permits optional components. Existing rows get implementation 1/policy FinalOnly-v1 without rewriting their formula content, class assignments or submissions. Some earlier development formulas declared maxima such as 200 for a raw 100+6 definition. Their preview now reports maximum_score_mismatch and a null total; they are not silently reinterpreted, reweighted or backfilled. Create a corrected new version; frozen activated campaign assignments require a new campaign under the existing lifecycle policy. Do not rank invalid legacy definitions. Do not downgrade/delete data or run generated Down migrations after using new keys/options without a reviewed backup/forward-repair plan.

## Owned configuration validation and HTTP contracts

Creating/updating formula content builds a new Admission version, resolves owned subjects and calls Ranking's authoritative validator before committing. Campaign activation also validates every distinct assigned formula. A Ranking outage fails closed without saving unchecked configuration. Existing metadata reads do not perform a mathematical fallback. Validation within an Admission write transaction calls a stateless Ranking operation that never calls Admission back or accesses its database; preserve that property to avoid lock cycles.

| Public route through Admission/YARP | Authorization / input | Result |
| --- | --- | --- |
| POST /api/admin/formulas/preview | Administrator; `{ formula: CreateFormulaRequest, version?: positive integer, results:[{subjectId,score}] }` | Real unsaved calculation, human-readable formula, breakdown, identity/version and validation/eligibility issues; no persistence |
| GET /api/admin/formulas/strategies | Administrator | Actual registered keys/implementation versions/names/descriptions |
| GET /api/applications/{id}/score-preview | Candidate owner; optional selected classId | Each recorded selected class's calculation and observed application revision/rowVersion/source |
| GET /api/commission/applications/{id}/score-preview | CommissionMember in the existing submitted-campaign scope; optional classId/submissionRevision | Only an actual saved submission's scores/formulas; never unsubmitted corrections |

Equivalent versioned Admission aliases exist. Existing protected gateway namespaces route these endpoints to Admission; no public path exposes internal Ranking calculation. Administrator has no implicit Candidate/Commission permission. Unknown JSON fields are rejected. Invalid model/reference data uses ProblemDetails (400/404); well-formed mathematical previews return a structured result with IsValid=false/issues/null total. Formula saves reject invalid mathematics with 400; activation rejects it with 409. Missing Ranking transport returns 503, inconsistent response revisions 502. No fake score or local Admission/React formula is used.

Candidate Draft/ReturnedForCorrection previews use their current recorded data; Submitted/UnderReview/Approved use their saved submission. Commission always uses the selected saved revision. Empty preferences yield an actual empty class list without a pretend score. Responses identify InputSource, observed application revision/rowVersion and saved submission revision when applicable. Admission assembles coherent input under its local shared read lock, releases that lock before batch HTTP, and reports the observed version if the application changes while calculation is in flight. Previews change no application status/data/history and do not imply an application is currently editable/submittable or eligible for allocation.

`ScoreCalculationClient` sends at most 100 independent class calculations per batch and verifies returned formula/application/class identities and order. Internal, producer-owned Ranking DTOs and Admission consumer-owned equivalents remain separate projects/files; no shared business assembly or peer database access exists. The formerly reserved flat Parameters/Components preview scaffold had no producer/callers and is replaced by this implemented structured contract.

| Private Ranking route | Required scope |
| --- | --- |
| POST /internal/v1/score-previews | ranking.scores.preview; structured batch of formula/context pairs |
| POST /internal/v1/score-formulas/validate | Same dedicated Admission caller/Ranking recipient credential |
| GET /internal/v1/score-strategies | Same scope; registered descriptors |

`ScorePreviewService` repeats scope checks in BLL. Public /internal remains 404. Business JWTs and the reverse Ranking eligibility credential cannot call these producers. Ranking receives no candidate name/address/birth date/account security data. Private bytes/documents are not sent. Use the existing HTTPS/credential/pinning/no-redirect/no-proxy/no-write-retry/cancellation transport. Score responses are no-store; logs omit request bodies/credentials.

Run Initialize-ScoringSecurity.ps1 with affected services stopped for an existing setup; base Initialize-Security.ps1 invokes both scope extensions on fresh/current setups. It adds only Admission's Ranking client and Ranking's credential hash/scope/pin, preserves old material/ACLs and rejects custom/partial client configuration without overwrite. Native helpers rewrite the new Ranking address to its own TLS port. No certificate/signing/session/provisioning credential is reused or printed. Production credential provisioning/rotation remains deliberate operations work.

## Evidence and next-phase boundaries

Unit examples, precision/maxima/missing/optional/eligibility/schema/version/resolver/extension tests and real Identity/Admission/Ranking HTTP/SQL tests exercise the actual classes. Native `python -u tools/verify_phase8.py` configures genuine per-class formulas, applies owned migrations and verifies trusted HTTPS → YARP → Admission → Ranking, all four unsaved strategies, Candidate/Commission saved previews, exact totals/breakdowns, version preservation, private scope and cross-owner denial. Synthetic data persists; test-owned hosts stop. [Progress](../IMPLEMENTATION_PROGRESS.md) records exact outcomes/failures/corrections and environment limits. No actual allocation/publication/score persistence or frontend E2E is credited here. Docker runtime, final Bulgarian Chapter 2 and approved tie policy remain later gates; stop after Phase 08.
