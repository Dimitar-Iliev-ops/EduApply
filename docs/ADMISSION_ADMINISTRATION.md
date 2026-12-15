# Admission administration and public catalog

## Phase 13 read models

[Administrator portal](ADMINISTRATOR_PORTAL.md) documents `/api/admin/reports` for aggregates, safe application metadata and filtered Admission audit entries. All data comes from Admission-owned storage and the service enforces Administrator authorization.

## Phase 09 ranking handoff and preserved capacities

Ranking captures complete locked configuration/academic inputs through Admission's new transactional immutable source endpoint, with selected Math/Bulgarian/per-class Grade tie subjects and exact scales. Real per-class strategies, SQL Ranking history/statistics and separate publication are delivered in [ranking-algorithm.md](architecture/ranking-algorithm.md). FirstStageOnly-v1 rejects later stages and all new executions after publication, so published seats remain reserved. No enrollment/confirmation or invented remaining-seat calculation is added to public catalog capacity. Campaign archival retains its timing-based closure/history semantics; it neither claims publication nor frees seats, and new capture requires active state. Existing frozen source replays/Ranking history remain valid after archival. This explicitly resolves the earlier generic Phase 09 archival-handoff gate without adding cross-service database reads or a distributed publication transaction.

Phase 07 update: [Commission review/eligibility](COMMISSION_REVIEWS.md) consumes these time/activation/formula rules. CommissionMember-only review uses the review window; returns additionally require correction time. Administrator configuration privileges do not grant reviewer decisions. Private approved eligibility is preflight after ranking availability, not result execution/publication.

Phase 06 update: [Candidate application contracts](CANDIDATE_APPLICATIONS.md) now implement submission/eligibility/private documents and immutable application revisions using this configuration. Reviewer handlers, genuine scoring and Ranking snapshots/publication remain later phases. The configuration-only claims below describe Phase 05 scope.

Phase 05, 2026-12-10. This is the implemented configuration backend. It does not implement candidate submissions, reviews, score calculation, ranking, snapshots or result publication. Identity retains administrator/commission account management. [Progress](IMPLEMENTATION_PROGRESS.md) records actual commands/evidence; ADR-015 records the conservative history policy.

## API routes and permissions

All administrator endpoints require a valid live Administrator JWT, HTTPS and the Administrator permission in BLL as well as API. User/role/actor identity comes from the authenticated principal, never request fields. Cookies do not authenticate these bearer-only operations. Unknown request properties are rejected. No delete endpoint exists.

For **campaigns, stages, schools, programs, classes, subjects, formulas**, the following are available through both `/api/admin/{resource}` and `/api/v1/admission/admin/{resource}`:

| Method | Path | Behavior |
| --- | --- | --- |
| GET | collection | Filtered, sorted SQL-backed page |
| GET | /{id} | Safe dedicated response; 404 if missing |
| POST | collection | Create; 201 plus Location |
| PUT | /{id} | Full configuration replacement with rowVersion; 200 |

Additional operations:

| Method/path | Body / behavior |
| --- | --- |
| POST /api/admin/campaigns/{id}/activate | `{ rowVersion }`; validate complete future configuration, activate and freeze |
| POST /api/admin/campaigns/{id}/archive | `{ rowVersion }`; archive without deleting history |
| PUT /api/admin/formulas/{id}/status | `{ rowVersion, isActive }`; status only, preserve definition contents |
| PUT /api/admin/formulas/{id} | Always creates and returns a new row/ID/version in the same DefinitionId family; never rewrites the old definition |

All mutable-resource responses include a Base64 eight-byte SQL rowVersion. Updates/lifecycle changes require the last observed value; stale revisions return 409, malformed revisions 400. Formula content updates must start from the latest family version; concurrent creates have one winner and one conflict. Classes keep their existing ScoreFormulaId until explicitly reassigned while still draft. Clients must use the returned formula ID, not assume PUT retained the original ID.

GET collection queries: page defaults 1, pageSize defaults 20 (1–100), search max 150 characters, sortBy defaults name, descending defaults false. Sorts id/name work everywhere; code also works for schools/programs/classes/subjects, sequence for stages. Stable ID ordering breaks equal sort values. Overflow-safe database pagination does not materialize the full dataset.

| Resource | Additional administrator filters |
| --- | --- |
| campaigns | status: Draft, Active, Archived |
| stages | campaignId |
| schools | active |
| programs | schoolId, active |
| classes | campaignId, schoolId, active |
| subjects | active |
| formulas | definitionId, active; lists version rows, not merged families |

Unsupported filter/sort combinations are rejected. Search uses names and relevant codes/city/specialty/study profile. 400 covers invalid configuration, precision, chronology and unsupported schema; 401/403 cover authentication/permission; 404 missing references/resources; 409 covers duplicate codes/sequences, stale edits, frozen history and incompatible deactivation. Responses use ProblemDetails/ValidationProblemDetails and correlation IDs. Swagger/OpenAPI describes the real requests/responses and CRUD/lifecycle routes in Development.

## Entity and request contracts

The actual Admission database structure is recorded in [the ER source](diagrams/admission-er.mmd). All ten owned entities, including the existing profile, have separate DAL files/configurations. Identity subject/actor IDs remain values without cross-service database foreign keys.

| Resource | Create fields and constraints |
| --- | --- |
| campaign | name (1–150 nonblank), academicYearStart (2000–2200), optional admissionInformation (max 2000). Always starts Draft. Academic year start 2027 describes 2027/2028; no official calendar dates are inferred |
| stage | campaignId, name, sequence (1–100), seven explicit UTC schedule fields below. Sequence unique per campaign; no overlapping stage timelines in sequence order |
| school | code, name, city (1–100), optional description, isActive (default true). Code globally unique |
| program | schoolId, code, name, optional description/specialty/studyProfile (150 each for the latter two), isActive. Code unique per school |
| class | campaignId, schoolId, programId, code, name, optional description, capacity (1–1000), scoreFormulaId, isActive, optional eligibilitySubjectId/minimumEligibilityScore pair |
| subject | code, name, minimumScore, maximumScore, resultType (ExamScore or Grade), isActive. Code globally unique; 0 <= minimum < maximum <= 1000 |
| formula | name, optional description, strategyKey, strategyVersion (default 1), policyVersion (default FinalOnly-v1), maximumScore, decimalPlaces, roundingMode, isActive, components; paired entranceSubjectId/minimumEntranceScore for SpecializedProgram |

Names max 150, descriptions max 2000. Codes trim/uppercase to 1–32 ASCII letters/digits/dot/underscore/hyphen with a letter/digit first. Class codes are unique across a campaign; prefix them with a school code if schools otherwise use the same local labels. No existing Stage 1 names or records were overwritten.

A program belongs to a school. A composite `(ProgramId, SchoolId)` foreign key prevents classes linking a program to the wrong school even outside API validation. The campaign, school, program, formula and optional eligibility subject are ordinary owning-database references with Restrict deletion. Eligibility threshold must lie within that configured subject's scale; both fields must be supplied together. This avoids hardcoding one set of exams or a universal grade scale. Eligibility enforcement on actual applications belongs to Phase 06/09.

No destructive deletion is exposed. Deactivate schools/programs/classes/subjects through a full PUT with isActive=false and a valid rowVersion. A school with active programs, a program with active classes, or a required subject/formula cannot be deactivated into an inconsistent graph. Active classes require active parents, formula and inputs. References belonging to an activated campaign remain conservatively protected even after archival; create a new campaign/version for structural changes.

## Exact stage timeline and transitions

Required UTC fields satisfy:

```text
ApplicationsOpenUtc < ApplicationsCloseUtc <= ReviewOpenUtc
ReviewOpenUtc < CorrectionDeadlineUtc <= ReviewCloseUtc
ReviewCloseUtc <= RankingAvailableUtc <= PublicationNotBeforeUtc
```

Requests must contain an explicit UTC ISO timestamp ending in Z or +00:00. Offset local times and unqualified timestamps are rejected rather than interpreted using the host timezone. Stored dates use DateTimeOffset UTC; browser/academic presentation must convert to Europe/Sofia, including DST. Date years are bounded to 2000–2200.

| Time gate | Exact convention |
| --- | --- |
| submission | ApplicationsOpenUtc <= now < ApplicationsCloseUtc |
| correction/resubmission | ReviewOpenUtc <= now < CorrectionDeadlineUtc, plus ReturnedForCorrection/ownership/completeness checks in Phase 06 |
| review | ReviewOpenUtc <= now < ReviewCloseUtc, plus submitted/version checks in Phase 07 |
| ranking availability | now >= RankingAvailableUtc; no execution is implemented here |
| publication timing | now >= PublicationNotBeforeUtc is only a timing condition, never a published-result flag |

Correction closes no later than review, allowing corrected submissions to be reviewed. Adjacent stages may touch when previous publication timing equals the next opening; they may not overlap or violate sequence order. Activation requires contiguous sequences starting at 1. Stage reordering while draft may use a temporary unused sequence; there is no batch reorder endpoint.

`StageSchedule` uses an injected TimeProvider. Its derived states are Scheduled → ApplicationsOpen → AwaitingReview → ReviewOpen → AwaitingRanking → RankingAvailable → PublicationTimeReached, skipping zero-length waiting intervals. Inactive/archived campaign windows return Inactive with all flags false. These flags describe time only, not a caller's permission or an application's eligibility/status. No administrator status assignment bypasses the clock.

Campaign lifecycle is Draft → Active → Archived, or Draft → Archived. Activate requires at least one valid active class, contiguous valid stages and now <= the first opening. Active campaigns may archive only once all configured PublicationNotBeforeUtc gates are reached; this is not proof ranking results were published. Phase 09 must add actual run/publication lifecycle checks before its completion. There is no reactivation or reopening route.

Activation sets ConfigurationLockedUtc and freezes campaign metadata, stages and class structure/capacities/formula assignments. Associated school/program configuration is also protected. This stricter Phase 05 rule prevents administrative changes invalidating future submitted applications or published assignments without pretending to query a nonexistent Ranking database. Later relaxation requires explicit tested snapshot/revision semantics. TimeProvider is a backend dependency, never a client-provided clock.

## Formula definitions and reproducibility

Definitions are structured data, never executable expressions. Phase 08 supplies four registered strategies: WeightedExams, NormalizedWeightedExams, ExamAndGrade and SpecializedProgram. Strategy implementation and FinalOnly-v1 policy versions are pinned with each immutable formula family/content version. The exact mathematics, maxima, example payloads, scales and rounding are specified in [score-strategy.md](architecture/score-strategy.md); Ranking owns validation/calculation, Admission owns configuration and subject references.

Every version has its own row/ID. There are 1–32 distinct ordered components with positive coefficients <=100 and an isRequired flag; at least one must be required. Missing optional terms remain omitted (fixed configured denominator for normalized-average), never recorded zeros. Required results and class eligibility remain mandatory for submission. Subjects carry ExamScore/Grade type and immutable referenced scales. SpecializedProgram requires a designated mandatory exam and a paired raw-scale entrance minimum; other strategies reject those extra parameters.

Create/update resolves active owned subjects and calls Ranking mathematical validation before saving. Campaign activation revalidates every distinct assigned formula. Outages fail closed without unchecked saves; metadata reads/status-only operations do not pretend to calculate. MaximumScore must match the canonical theoretical maximum (or normalized output scale), not an arbitrary ceiling. Inputs/weights/thresholds have at most four fractional places; output is rounded once at the end to 0–4 places with ToEven/AwayFromZero. SQL stores inputs/weights/thresholds as decimal(10,4) and maximum as decimal(12,4).

Formula edits create a new family version; class assignments do not move automatically. Referenced subject codes/scales/types stay immutable. Migration 20261210140031_ScoreStrategyConfiguration preserves old content/assignments and reports inconsistent old maxima through preview errors. Correct them through a new version/new campaign when assignments are frozen, never silent historical rewrites. Admin POST /api/admin/formulas/preview supports unsaved examples; GET /api/admin/formulas/strategies reports actual registered keys/versions. Candidate/staff previews apply the ownership/saved-input rules in the score contract. Phase 09 must freeze full definitions, capacities and subject/strategy/policy versions and use the same calculator for real execution/persistence; reserved snapshot DTOs still need alignment before their producer implementation.

## Public information and privacy

Anonymous GET collection/detail endpoints exist under `/api/v1/admission/{campaigns,schools,programs,classes,subjects,formulas}`. They use SQL-backed dedicated public responses and the same bounded paging/search/sort controls, with optional campaignId/schoolId filters. Draft/archived campaigns and unreferenced/inactive configuration are excluded. Schools/programs/formulas/subjects are public only when offered through a visible active campaign/class. Direct hidden IDs return 404.

Campaign responses include stage dates/window flags. Classes include school/program names, configured capacity, optional eligibility and the pinned human-readable formula name/description/subject labels/scales/coefficients/rounding. Capacity is configured seat count; it is not an invented remaining-seat statistic. Actual remaining places depend on future ranking/enrollment decisions. There is no applicant identity/profile/document/audit/rowVersion in public DTOs.

`/api/catalog/campaigns` remains the explicitly labeled in-memory demo route for the unchanged React preview. The versioned campaign route now means real operational data and never falls back to demo values; missing database configuration returns 503. With an empty configured AdmissionDb it returns an empty page. The future frontend must integrate operational contracts deliberately, not treat sample data as real admissions.

## Transactions, concurrency and audit

All configuration writes take one owning SQL application lock and a local transaction. This serializes the small administrative write workload and makes activation/reference/version checks atomic. SQL rowVersion rejects stale clients and database constraints reject duplicates/wrong references. The entity write and AuditLog commit together; failed operations do not leave partial configuration or a success audit. There is no generic repository or shared persistence across services.

Audit records contain JWT actor ID, operation, resource type/ID, TimeProvider UTC timestamp, correlation ID and provided field names. They avoid request values/descriptions, tokens, passwords and candidate data. Existing records are not updated by any API. The global configuration lock is an intentional simplicity/throughput tradeoff; future snapshot/submission integration must respect its consistency boundary or introduce a tested revision protocol.

## Verification and limits

`dotnet test` with EDUAPPLY_TEST_SQL_SERVER uses real SQL Server and actual authenticated Identity/Admission HTTP pipelines. Unit tests cover exact stage boundaries and Sofia DST conversion. `python -u tools/verify_phase5.py` migrates owned development databases and verifies actual TLS/YARP admin CRUD/public filters/formula versions/history guards/OpenAPI. Its optional synthetic administrator has a random password stored only in ignored ACL-protected .local/security, and synthetic configuration remains in development databases as persistence evidence. No Stage 1 data is imported or changed.

Docker execution, non-root container volume/SQL-auth/network behavior and Nginx remain unverified while the Docker engine is unavailable. The admin React pages remain Phase 13. Candidate/review workflows, actual scoring strategies, snapshots/ranking/publication, enrollment effects and the proposed equal-score policy remain their recorded later-phase gates. Stop after Phase 05; do not infer completion of those workflows from configuration APIs.
