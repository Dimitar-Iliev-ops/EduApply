# Ranking execution, deferred acceptance and publication — Phase 09

[Business rules](../BUSINESS_RULES.md), ADR-019 and [executed evidence](../IMPLEMENTATION_PROGRESS.md) define the adopted project policy. These are school-project decisions, not official Bulgarian admission regulations or a claim of supervisor approval. The Phase 09 instruction explicitly says to use the proposed deterministic policy when no previously approved policy exists; none was found. This supersedes its earlier proposed-only status.

## Ownership and immutable source input

Admission owns applications, actual review evidence, private documents, configuration and source snapshots. Ranking owns its copies, scores, allocations, runs, execution logs and publication. Identity continues to own accounts/live sessions. No business service references a peer project/context/database. Ranking uses its independent typed RankingSnapshotClient over authenticated HTTPS to POST /internal/v1/ranking-inputs; optional scoped GET /internal/v1/ranking-inputs/{id} retrieves the exact saved envelope. Gateway /internal remains 404. The dedicated admission.ranking.snapshot credential is separate from eligibility and score-preview credentials.

RankingRequest contains campaignId, stageId, a nonempty UUID requestId, Mathematics/Bulgarian exam subject IDs and one grade subject ID per active class. Admission validates these against active owned subjects and their types/scales. These explicit semantic selectors avoid guessing subjects from localized labels/codes. The administrator must select the actual relevant academic subjects. Tie-only results that were not recorded are optional under the missing-value rule below; Candidate input entry still uses the configured formula/eligibility subject catalog.

RankingSourceSnapshots.CreateAsync holds Admission's existing **exclusive transaction-owned configuration application lock** for the complete capture. All supported configuration/Candidate/review writes use the same lock. It verifies active locked campaign, matching first stage and reached ranking time; loads all active classes with complete formulas/scales/capacities and all current Approved applications with actual Completed/Approved review of their current submitted revision. Draft/Submitted/UnderReview/Returned states and a raw Approved flag without real review are excluded. Saved evidence and protected file hashes are revalidated; inconsistent evidence fails the complete request rather than returning a partial cohort. No file bytes, names, birth/address, email or credentials enter the Ranking payload. An external immutable Identity subject value is necessary for later ownership checks.

The capture includes campaign/stage names and identifiers, the complete UTC application/review/correction/ranking/publication schedule, FirstStageOnly-v1 policy, academic results, approval/submission/application revisions, immutable registration numbers, ordered preferences with formula IDs/versions, all active class capacities/full definitions, and the complete comparator policy/selected subject scales. Structured lists are ordered before serialization. Admission persists one exact UTF-8 PayloadJson, SHA-256 hash and snapshot UUID/schema version 1 inside the same transaction, plus non-sensitive audit. RequestId and a normalized request hash make retries stable and conflicting reuse a conflict. An explicit replay returns the original snapshot, including after later source changes; it is not a new live export. A new request UUID captures new input.

Ranking verifies the exact raw payload hash, envelope version, campaign/stage and tie-selector identities, numeric/formula policies, timestamps, all candidates/classes/preferences and explicit bounds. Its own UTC clock must also have reached ranking availability; a captured timestamp more than five seconds ahead is rejected. Payload schema version 1 is separate from immutable formula content/strategy/numeric versions and the run's increasing stage version. Ranking retains the exact source payload/hash/UUID and its own per-candidate/class rows; it never assembles a run from separately changing eligibility pages. The Phase 07 live eligibility endpoint remains a preflight query with isSnapshot=false.

Bound one capture to 200 active classes, 2,000 approved candidates, 20,000 preferences and 20 MiB raw UTF-8 JSON. Oversized captures fail explicitly, without truncating or allocating a partial cohort. Each Candidate has 1–100 distinct contiguous preferences. These are conservative synchronous-operation limits, not a throughput claim. Private-file hashing under the owning lock is intentionally conservative and needs load measurement before larger deployments.

## Per-class scores and exact comparator

DeferredAcceptanceEngine calls the **same IScoreCalculationService from Phase 08** independently for every selected class. Full preserved formula/subject/implementation/policy definitions are supplied, not a universal applicant score. Validate every class formula even for an empty cohort. Unknown classes, mismatched formula versions, invalid scales, missing mandatory results and malformed input fail execution. Academically ineligible preferences retain their actual valid score/breakdown and eligibility issues but are excluded from proposals. NoEligiblePreferences and PreferencesExhausted distinguish unmatched outcomes. Admission already rejects a below-class minimum at submission/approval; specialized entrance qualification is additionally enforced by its real strategy, so an approved applicant may skip that ineligible preference and receive a later class. Corrupt approved evidence fails source capture rather than being silently repaired.

Every CalculatedScore retains canonical decimal(18,4) score, preference position, optional decimal(10,4) Mathematics/Bulgarian/grade values, academic eligibility and the complete ScoreCalculationResult JSON (unrounded/canonical total, components/coefficient/omissions, formula/strategy/FinalOnly-v1 versions and explanation). Use [FinalOnly-v1](score-strategy.md): no explicit intermediate rounding, one final round with the pinned output precision/midpoint mode. Compare canonical values, never epsilon or an alternative unrounded total. SQL scale 4 preserves the numeric value; the JSON retains its intended display precision.

One RankingPriorityComparer is shared by the engine, invariant verification, replay and tests. Positive means the first preference has higher class priority. The preserved ScoreMathBulgarianGradeRegistration-v1 policy contains the literal ordered criteria:

1. TotalScoreDescending: higher canonical score for this class.
2. MathematicsDescending: higher raw result for the configured Mathematics exam.
3. BulgarianDescending: higher raw result for the configured Bulgarian Language exam.
4. ClassGradeDescending: higher raw result for this class's configured grade subject.
5. RegistrationNumberAscending: lower immutable application registration number.

Null optional tie values rank below every present value, including a real valid zero. Two null values tie and move to the next criterion. No recorded zero is invented. Provided tie values must be within the frozen configured scale and have at most four fractional places. Required formula/class eligibility inputs still cannot be missing. Mathematics/Bulgarian must be distinct ExamScore subjects; each class has one Grade selector. Immutable unique positive registration numbers guarantee strict ordering of different candidates without lotteries or dependence on source iteration order. Changing policy meaning requires a new policy version and preserved implementation, not editing v1 silently.

## Actual engine structures and pseudocode

The pure BLL engine has no controller, database, HTTP or clock dependency. It receives a validated immutable-input value and returns RankingEvaluation: per-preference scores, assignments/unassigned reasons and proposal/displacement counts. It precomputes class-specific scores and eligible ordered choices, then uses a FIFO Queue<int>, one next-preference index per candidate, a dictionary of current assignments and a SortedSet<RankedPreference> per class using RankingPriorityComparer. SortedSet.Min is the lowest-priority current holder.

```text
validate the complete source input and calculate every selected class score
remove academically ineligible preferences from proposal choices, retaining explanations
queue candidates in ascending immutable registration order
next[candidate] = 0; assignments = empty; class holders = empty sorted sets
while queue has an unassigned candidate:
    while candidate has an untried eligible preference:
        offer = choices[candidate][next[candidate]++]
        if capacity is zero: continue
        if holders are full:
            worst = holders.Min
            if offer priority <= worst priority: continue
            remove worst from holders and assignments
            enqueue displaced worst candidate
        add offer to holders and assignments
        break
return assigned choices or an explicit unmatched reason for every approved candidate
verify all capacity, membership, uniqueness and no-blocking-preference invariants
```

A rejected applicant immediately tries its next choice; a displaced applicant resumes at its already advanced index. Each eligible preference is proposed to at most once. Every acceptance goes to a submitted preference, no candidate holds two places, and a full class replaces only its lowest-priority holder with a strictly higher-priority offer. Termination follows because the finite total of next indexes increases on every proposal. Strict class priorities and candidate preferences yield the applicant-proposing stable outcome; the initial registration sort makes traces deterministic too. RankingInvariantVerifier checks one outcome per candidate, capacity, eligible preference membership/position, proposal bound and absence of a blocking eligible pair before persistence.

### Worked executed test

| Applicant | Ordered preferences | Score for A (capacity 1) | Score for B (capacity 1) |
| --- | --- | --- | --- |
| Candidate 1, registration 1 | A then B | 400 | 450 |
| Candidate 2, registration 2 | A then B | 420 | 390 |

Candidate 1 first occupies A. Candidate 2 proposes to A with higher class priority and displaces Candidate 1. Candidate 1 next proposes to B and is accepted. Final result: **Candidate 2 → A; Candidate 1 → B**, three proposals and one displacement. RankingFixtureData uses actual WeightedExams for A and NormalizedWeightedExams for B, with complete structured definitions; these are real calculator outputs. Additional tests cover all five tie levels, missing optional ties, exhausted/ineligible preferences, zero capacity, empty input, unapproved/missing/invalid input and ten seeded input permutations with independent capacity/uniqueness/no-blocking assertions.

### Complexity of the implementation

Let C be candidates, K classes, E recorded preferences, P the maximum preferences per candidate, R the maximum recorded results per candidate, L the maximum formula components and U the maximum available class capacity. The **allocation loop** takes O(C + E log(U+1)) time and O(C + K + E) auxiliary space including prepared choices/holders. Queue initialization also sorts by registration in O(C log C); each preference index advances once, and SortedSet insertion/removal/minimum are logarithmic in held capacity.

The entire engine additionally validates/sorts lists and calculates scores. The current Phase 08 calculator's required-input/subject matching uses bounded linear scans, giving an upper bound **O(C log C + K L log L + E (R + L² + log P + log(U+1)))** time, plus input/result serialization size. L <=32 and P <=100; score preparation is not claimed to be free. Stored breakdowns require O(E L), and preserved source data O(C R + E + K L); space also includes those values. Invariant verification builds lookup/holder dictionaries/sets and checks every eligible preference, within the allocation bound plus stored scores. Publication reruns this same engine and uses dictionary-based score comparison, not a quadratic scan. Database/network/private-document I/O and JSON byte/hash costs are separate from these in-memory bounds; no load benchmark is claimed.

## Persistence and execution lifecycle

RankingDb's additive 20261210143730_RankingExecution migration creates seven owner-local tables: RankingRuns, InputSnapshots (RankingInputSnapshot entity), RankingCandidateSnapshots, RankingClassSnapshots, CalculatedScores, RankingResults and ExecutionLogs (RankingExecutionLog entity). Composite candidate/class/score foreign keys keep results within the same run; primary/unique keys enforce one candidate outcome, unique registration/subject per run, unique stage version and request UUID. A filtered unique campaign index permits only one published run per campaign. Restrict deletion protects history. EF write guards reject update/delete of copied inputs/candidates/classes/scores/results/logs; no update/delete API exists for these records. Admission's additive 20261210143725_RankingSourceSnapshots migration adds its own source snapshot table and append-only guard. Original migrations/data remain intact.

Execution is synchronous and cancelable. RankingStore holds a SQL **session-owned exclusive application lock per campaign**, with zero wait, across the complete source fetch/calculation/persistence. It works across process replicas and also serializes publication. A second simultaneous operation gets 409; no in-memory-only semaphore substitutes for it. The connection/session stays open until finally releases the lock. Locks have a database/server scope and are not held in Admission while invoking Ranking's calculator.

A new accepted request writes Pending then Running and append-only lifecycle logs. Results are prepared in memory. One local SQL transaction adds the exact source snapshot, candidate/class rows, all scores and outcomes and changes Running → Completed with counts in the execution log. A failure rolls back the complete data set and durably marks the run Failed with a safe code/log; it publishes nothing. If storage itself is unavailable that failure record cannot be guaranteed until recovery. After process interruption SQL eventually releases the dead session lock; the next operation that acquires that campaign lease marks abandoned Pending/Running records Failed (execution_interrupted) before creating another version. No other active worker can own that lease concurrently. No implicit background resume or automatic POST retry is introduced.

Same request UUID and normalized content returns the same run, including Failed status; conflicting reuse gets 409. A new UUID creates an increasing version and retains all old runs. After publication all further executions for that campaign are blocked. A failed later version does not supersede an earlier Completed version; only the latest successfully Completed run may publish. Initial SQL/network outages return safe failures without a live-data or demo fallback.

## Publication, stage policy and privacy

POST publish requires live Administrator, a Completed run, its current eight-byte rowVersion and the preserved publication UTC lower bound. Before publication the service re-hashes/deserializes the preserved payload, reruns the real engine and compares every persisted assignment, canonical score, tie value, eligibility and detailed breakdown. A mismatch prevents publication. Under the same campaign lease, one SQL transaction changes status to Published and writes publisher/time/audit log; the filtered unique index additionally prevents competing publications. Repeating publication of an already Published run is a read-only idempotent return. A candidate cannot inspect administrator result/history/snapshot endpoints.

FirstStageOnly-v1 deliberately restricts allocations to stage sequence 1. Before publication, new versions recompute the full original capacity; unpublished provisional matches do not reserve seats. Once published, those assignments are treated conservatively as reserved: no rerun, replacement publication or later-stage execution can release/reuse them. There is no enrollment/confirmation/withdrawal/carry-over subsystem yet. Later stages are rejected rather than pretending all original seats are free. The Phase 09 request explicitly permits documented stage restrictions when that workflow is absent. Optional Stage 1 enrollment/notification academic extensions remain preserved future scope, with no email delivery or extra service implied. To support stages later, implement audited confirmation/reservation/withdrawal ownership and freeze prior occupancy/capacity provenance before relaxing this guard.

Admission campaign archival retains the existing timing-based close/history operation; it does not assert publication, revoke published allocations or release capacity. New source capture requires an active campaign; replay of an already captured immutable snapshot remains available. Frozen Ranking history/own published results survive source archival/configuration changes. No public aggregate/candidate list is provided. Administrator aggregates come from actual persisted results; Candidate queries reveal only the authenticated subject's published outcome and own per-class score breakdowns. No request parameter can select another subject.

## Public API contract

All routes below are through YARP to Ranking, with equivalent /api/v1/ranking/rankings aliases. Responses are no-store. User JWTs use the existing live Identity session/role checks. JSON unknown fields are rejected, errors use ProblemDetails, and stored dates are UTC for later Europe/Sofia UI display.

| Method/path | Permission and request | Response |
| --- | --- | --- |
| POST /api/rankings/validate | Administrator; RankingRequest | IsReady, source ID/hash, real eligible candidates/places/preferences or issue codes; source capture is immutable, no RankingRun/publication |
| POST /api/rankings/execute | Administrator; same request schema with stable requestId | Run status/version/rowVersion; a recorded execution failure returns a Failed run, not fabricated success |
| GET /api/rankings | Administrator; page/pageSize, campaignId, stageId, status | Paged persisted run history, newest first |
| GET /api/rankings/{id} | Administrator | Run metadata, preserved exact input/policy/hash/source identity and execution log |
| GET /api/rankings/{id}/results | Administrator; paging, classId, assigned, registrationNumber, preferencePosition, minimumAssignedScore, up to 200 repeated classIds | Paged final outcomes with all own per-class scores/breakdowns; score filter applies to the assigned class |
| GET /api/rankings/{id}/classes | Administrator | Preserved configuration/capacity, actual occupancy/remaining places and min/max academically eligible selected scores |
| GET /api/rankings/{id}/statistics | Administrator; Completed/Published only | Approved cohort/places/assigned/unassigned, class occupancy and preference distribution (null for unmatched) |
| POST /api/rankings/{id}/publish | Administrator; `{rowVersion}` | Atomic Published run with actor/time and new rowVersion; no publication before timing/replay checks |
| GET /api/rankings/me | Candidate only; page/pageSize and optional campaignId | Only owned Published outcomes, frozen tie policy and own scores; unpublished/other applicants absent |

EligibleCandidateCount means the validated approved source cohort, including an explicit unmatched outcome if no preference is academically eligible; it does not promise a seat. Pages are positive, pageSize 1–100, overflow offsets return an actual empty page with correct count. Unknown IDs return 404, role violations 401/403, malformed filters/configuration 400, execution/publication locks/state/stale versions 409 and unavailable storage/source 503 where detectable before a recorded execution. Readiness reports invalid mathematics or rejected source readiness as IsReady=false with issues. Execute records source/math/persistence failures as Failed with failureCode and no result rows. Inspect status rather than interpreting HTTP 200 as a Completed allocation. Failed/Pending/Running statistics cannot masquerade as zero successful allocations. Scope and ownership are enforced in BLL as well as API; the internal credential is not a fourth business role.

## Verification and delivery boundary

Actual source classes: [engine](../../src/services/Ranking/EduApply.Ranking.BLL/Execution/DeferredAcceptanceEngine.cs), [comparator](../../src/services/Ranking/EduApply.Ranking.BLL/Execution/RankingPriorityComparer.cs), [invariants](../../src/services/Ranking/EduApply.Ranking.BLL/Execution/RankingInvariantVerifier.cs), [management](../../src/services/Ranking/EduApply.Ranking.BLL/Management/RankingManagement.cs), [store](../../src/services/Ranking/EduApply.Ranking.DAL/Execution/RankingStore.cs), [Admission capture](../../src/services/Admission/EduApply.Admission.BLL/RankingInputs/RankingSourceSnapshots.cs), [flowchart](../diagrams/ranking-flowchart.mmd), [Ranking ER](../diagrams/ranking-er.mmd).

Unit/property-style and real three-owner SQL/HTTP tests verify the worked example, five comparator levels, invariants, current approval evidence, snapshot/hash/configuration validation, concurrency, atomic rollback, interrupted-worker recovery, immutable versions/history, replay/tamper rejection, UTC deadlines, publication denial and own-only published outcomes. Native verify_phase9.py reuses the real Candidate/review/correction path, waits for actual UTC gates, then verifies YARP/TLS/three SQL owners, scores, run versions/statistics/history/publication/ownership and a Ranking restart. Exact commands/results/corrections are recorded in progress. Native tests retain clearly synthetic development data; disposable SQL tests clean only their generated databases.

Docker engine/image/Nginx/SQL-auth/network/volume runtime acceptance remains separate and unverified where unavailable. Role React screens, final Bulgarian Chapter 2, source-user cutover, production scanning/retention/backups and optional enrollment/notification delivery are not completed by this phase. Stop after Phase 09; no Phase 10 starts automatically.
