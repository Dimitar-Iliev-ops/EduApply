# Candidate application contracts — Phase 06

## Phase 09 owned published outcomes

GET /api/rankings/me through YARP/Ranking returns only the live Candidate subject's Published outcomes, frozen tie policy and own selected-class score breakdowns. No request parameter can select another applicant; all unpublished run/admin result endpoints are denied. Ranking outcomes remain separate from Admission's Approved state and never overwrite its review history. The adopted comparator and missing optional tie rule are preserved per run. FirstStageOnly-v1 reserves published places and blocks subsequent-stage/rerun allocation until a safe enrollment/carry-over workflow exists. [Exact ranking contract](architecture/ranking-algorithm.md); Candidate React/result screens remain Phase 11.

## Phase 08 actual score preview

Candidate GET /api/applications/{id}/score-preview (optional selected classId) returns real per-class Ranking calculations, breakdowns, formula/strategy/policy versions, academic eligibility and the observed application revision/rowVersion/inputSource. Ownership is enforced in API/BLL; another Candidate gets 404. Draft/ReturnedForCorrection uses current recorded results/preferences; Submitted/UnderReview/Approved uses its saved submission. Optional missing formula inputs are allowed and remain explicit omissions; class eligibility and mandatory components are still required. Required JSON numeric score fields cannot default silently to zero. A preview is read-only and does not imply edit/submission permission or allocation eligibility. Unsaved counterfactual formulas are Administrator-only. [Exact contract/numeric semantics](architecture/score-strategy.md); no frontend page or published result is delivered here.

Phase 07 integration update: [Commission review contracts](COMMISSION_REVIEWS.md) now implement the formerly reserved staff transitions, saved-revision private file access and retained review history. GET own /api/applications/{id}/reviews exposes persistent comments. The real return/correction/resubmission/approval journey is verified in Phase 07 progress, closing the cross-phase gate. Historical statements below preserve Phase 06's delivered scope; no ranking snapshot/Strategy/UI completion is implied.

Implemented in Admission API → BLL → DAL; Identity remains the account owner. Read alongside [administration configuration](ADMISSION_ADMINISTRATION.md), [authentication](AUTHENTICATION.md), [business rules](BUSINESS_RULES.md), ADR-016 and [verification evidence](IMPLEMENTATION_PROGRESS.md). No Candidate React screens, reviewer operations, score calculation or ranking are claimed here.

## Ownership and personal information

Every operation requires a live Candidate bearer session at the gateway and service, plus BLL role/ownership checks. Application queries filter the immutable Identity subject through CandidateProfiles; another candidate receives 404. Administrator/CommissionMember have no implicit Candidate access. Identity's existing scoped HTTPS lookup supplies current first/last names, email and optional phone; those account fields cannot be written through Admission requests. CandidateAdmissionProfile remains the existing CLR name/table, extended rather than duplicated. Its legacy FullName is a provisioning compatibility value, not the current editable account name.

GET initializes an absent own profile idempotently using the existing unique-subject provisioning path. PUT requires rowVersion, dateOfBirth (1900 through server UTC today), nonblank city (100) and addressLine (250). IdentitySubjectId is never accepted from the candidate. A submission captures these personal values and the then-current account information. Later profile edits do not rewrite that submission snapshot.

## Application and academic rules

- One application per candidate/campaign, enforced by SQL uniqueness and the serialized write transaction. No delete/recreate or implicit next-stage carry-over exists.
- Creation accepts an active campaign and its earliest sequence stage whose application closing instant has not passed. A draft can be prepared before opening. The stage/campaign/profile cannot be reassigned through edits.
- SQL bigint sequence ApplicationRegistrationNumbers assigns a positive globally unique number at draft creation. It is immutable, including on correction, and protected against post-save EF changes. Gaps after failed/rolled-back work are permitted; ordering is deterministic, not a count of successful submissions.
- previousSchoolName is required for submission, maximum 150 characters; additionalInformation is optional, maximum 1000. No unnecessary national identifier is collected.
- Replace exam-results accepts at most 3300 distinct configured active campaign inputs, encompassing up to 100 preferences × (32 formula inputs + eligibility input). Validate each decimal against its subject's exam/grade scale and at most four fractional places. Missing values remain missing. Empty results/preferences are allowed while preparing a draft.
- Every selected formula component and any eligibility input is required at submission. Current Phase 05 formula schemas allow required components only. Eligibility minimums must be met. Configurable Grade subjects use their own scales, not an assumed exam scale.
- Replace preferences accepts 0–100 distinct active classes from the same campaign, with active school/program/formula. The complete classIds array determines positions 1..N; first is highest priority. Add/remove use the same replacement operation. Delete-old/insert-new runs inside one local transaction, so swaps do not collide with unique position/class indexes or expose an intermediate committed list.
- ApplicationScorePreviewInput and ICandidateApplications.PreviewInputAsync prepare owned application/revision/class/formula family/version and academic input data for Phase 08. There is no fake calculator or public preview score endpoint.

## State, deadlines and concurrency

| From | To | Actor / implementation |
| --- | --- | --- |
| No record | Draft | Candidate create; initial history entry |
| Draft | Submitted | Candidate submit; complete data; [application open, close) |
| Submitted | UnderReview | Commission operation implemented in Phase 07 |
| UnderReview | Approved | Commission operation implemented in Phase 07 |
| UnderReview | ReturnedForCorrection | Implemented in Phase 07; mandatory recorded comment |
| ReturnedForCorrection | Submitted | Candidate resubmit; complete corrected data; [review open, correction deadline) |

Draft content edits require active campaign and now < application close, including preparation before opening. Returned content edits require active campaign and the correction window. Submitted/UnderReview/Approved are locked across details/results/preferences/upload/removal/submit/resubmit. Ranked/NotRanked are future published ranking outcomes, never replacements for approval status. Actor, UTC time, reason, from/to and application revision are retained in status history.

All mutations require the current base64 SQL rowVersion (except create). Any child change increments the root Revision and rowVersion. Candidate/profile/configuration writes share the owning SQL application lock and transaction established in Phase 05; this deliberately prioritizes consistency over write throughput. No other database participates. Submitted content, immutable personal/results/preferences/document metadata snapshot, history and audit commit atomically.

Submit/resubmit additionally require nonempty UUID requestId. A persisted snapshot records command and source rowVersion. Retrying the identical request returns the current owned application without another submission/history entry; it does not promise a byte-identical historical HTTP response. Reusing the key with a different command/version gives 409; a fresh key with stale rowVersion gives 409. This is safe across concurrent requests. Ownership/session validation still applies to retries after a period closes. Snapshot revisions are append-only through the exposed operations; they are application submission evidence, not Phase 09 ranking input snapshots.

## Protected documents

Project-specific submission policy: exactly one current EducationCertificate is required; SupportingDocument is optional. This is an engineering policy, not an assertion about Bulgarian law. At most ten current documents, each 1 byte–5 MiB. The multipart request limit is 6 MiB to allow overhead. Categories are case-sensitive API values.

Accept .pdf/application/pdf, .png/image/png and .jpg or .jpeg/image/jpeg only when extension, MIME and feasible signature checks agree: PDF header/EOF, PNG signature/IHDR/IEND, JPEG start/end markers. These checks do not claim antivirus scanning, full semantic parsing or content disarm. Treat accepted documents as untrusted. Filenames are plain, bounded to 150 characters and reject paths, traversal, colon and control characters. Only generated GUID storage keys form paths; responses never reveal physical paths/keys.

AdmissionDb holds metadata, SHA-256, length and soft-removal state; bytes live outside web roots in Documents__RootPath. No static file hosting exists. Native development uses the restricted .local/security/candidate-documents directory. Compose already mounts the private Admission volume at /var/lib/eduapply/documents; the image prepares APP_UID ownership and the storage implementation uses owner-only Unix modes. Container permissions/restart behavior remain unverified until Docker is available.

Upload validates/buffers within the size bound, writes a new staging object and atomically renames it, then commits metadata after rechecking ownership/editability/version. On an ambiguous SQL failure the object remains for reconciliation, avoiding accidental deletion of a committed upload. An hourly worker removes objects/staging older than 24 hours only if no retained metadata references them. Recent/in-flight objects and current metadata are kept. Removal hides metadata immediately; a never-submitted draft document becomes purgeable after 24 hours. Once any submission exists, removed content is retained conservatively for history; no production retention/deletion policy is invented. SQL/volume backups must be coordinated; external file loss/corruption gives an error rather than serving different bytes. Download checks length/hash; submission checks required objects exist.

Owning candidates can download/preview current files while locked. Removed files return 404. Default response is attachment; preview=true is inline with CSP sandbox/default-src none. Both are authenticated, no-store, nosniff. Appropriately scoped staff retrieval and historical reviewer access are implemented by Phase 07 commission endpoints, with no broad Administrator access. Never log document bytes, personal payloads, credentials or uploaded filenames.

## HTTP contract

All paths also have /api/v1/admission aliases. Responses use dedicated DTOs; errors use ProblemDetails/ValidationProblemDetails with code, traceId and correlationId. Unknown request fields are rejected. Numeric route IDs are SQL application IDs; documentId is a public GUID, never a storage filename.

| Method / path | Request | Successful result |
| --- | --- | --- |
| GET /api/candidates/me | — | CandidateProfileResponse, account fields plus admission profile/rowVersion |
| PUT /api/candidates/me | dateOfBirth, city, addressLine, rowVersion | Updated profile |
| GET /api/applications/me | page, pageSize | Own paged ApplicationSummaryResponse records |
| POST /api/applications | campaignId, stageId | 201 ApplicationResponse and Location |
| GET /api/applications/{id} | — | ApplicationResponse |
| PUT /api/applications/{id} | previousSchoolName, additionalInformation?, rowVersion | Updated application |
| PUT /api/applications/{id}/exam-results | results:[{subjectId,score}], rowVersion | Updated application |
| PUT /api/applications/{id}/preferences | classIds:[highest,...], rowVersion | Updated application |
| POST /api/applications/{id}/documents | multipart file, category, rowVersion | Updated application with document metadata |
| GET /api/applications/{id}/documents/{documentId} | preview=true optional | Authorized bytes |
| DELETE /api/applications/{id}/documents/{documentId} | JSON rowVersion | Updated application |
| GET /api/applications/{id}/history | — | Ordered history records |
| GET /api/applications/{id}/validation | — | isComplete, canSubmitNow, canResubmitNow, issues, rowVersion |
| POST /api/applications/{id}/submit | rowVersion, requestId | Submitted application with lastSubmission |
| POST /api/applications/{id}/resubmit | rowVersion, requestId | New submitted revision with lastSubmission |

ApplicationResponse contains application summary, previousSchoolName, additionalInformation, examResults, preferences, current documents and lastSubmission (revision/time/frozen payload). Summaries expose immutable registrationNumber, status, revision/submissionRevision, stage/campaign IDs, timestamps and rowVersion. Validation completeness is separate from permission/timing; always honor canSubmitNow/canResubmitNow. Issues give code/field/message; API text is English and future UI must map to Bulgarian.

## Swagger verification and remaining gates

Start the secured native services or configured Compose stack and open gateway /swagger in Development; Admission schema is /docs/admission/openapi.json. Obtain a real Candidate token through register/login, use Swagger's Bearer authorization, get/update own profile, create draft, replace results/preferences, upload through multipart, inspect validation, and submit with the latest rowVersion and a UUID. Public catalog supplies campaign/stage/class/subject IDs. Identity owns commission/admin login; Candidate role is mandatory for these operations.

The executable SQL suite and tools/verify_phase6.py exercise the real HTTP contract (including multipart/OpenAPI) without mocks for mandatory operations. The native tool applies only owned dev migrations, retains synthetic data and restarts Admission to check persisted bytes/snapshot. SQL tests seed returned status as an explicitly labeled future-review fixture. The actual submitted → review → return → correction → resubmission → approval integration was open at Phase 06 completion and is now verified in Phase 07. Docker runtime, scanning/retention operations, frontend E2E and Phase 08/09 scoring/ranking remain explicit later gates.
