# Commission review and eligibility contracts — Phase 07

## Phase 12 Commission workspace

| Route | Purpose |
| --- | --- |
| `/commission` | Five cohort totals, a status distribution, recent submissions and recent review activity |
| `/commission/applications` | Searchable and sortable server-paged queue with campaign, stage, status and submission-day filters |
| `/commission/review` | The same queue scoped to submitted applications awaiting review |
| `/commission/applications/:id` | Saved Candidate evidence, Ranking score previews, private documents, decisions and complete application history |
| `/commission/history` | Latest 20 review records in the selected campaign and stage with links to each complete application history |
| `/commission/profile` | Current staff account identity and access to password recovery |

`GET /api/commission/scope-options` lists campaign/stage pairs from the same authorized submitted cohort. Archived applications remain filterable. Queue rows include owning campaign/stage names and the document count from the exact submitted snapshot. Detail responses include names for the campaign/stage and school/program labels for its submitted classes. Admission reads these labels from its own configuration. Ranking still computes all scores. Reviewer attribution uses the Identity subject supplied by the existing contract and labels the current reviewer as “Вие”.

Queue filters, sort and page are kept in the URL. The detail link carries the queue URL so returning preserves context. Submission day filters use explicitly labeled UTC dates, while displayed timestamps use Europe/Sofia. Tablet and desktop use a scrollable semantic table and smaller screens use application cards. The details workspace groups identity, academic evidence, files and history, with a separate decision panel.

Document previews fetch the selected submitted revision through the authorized endpoint. Blob URLs are revoked on selection change or unmount and bytes stay outside Query caches. The current review workspace displays the latest submission evidence alongside the full decision history. Downloads use the same authorized bytes. The browser may restrict embedded PDF viewing and download remains available.

Buttons honor server capabilities. Approval and return use both concurrency versions. The return dialog requires a meaningful comment and the server repeats validation. A conflict refreshes the visible detail, queue and dashboard and asks the reviewer to check the latest state. Data mutations never retry automatically. See [verification](IMPLEMENTATION_PROGRESS.md) for executed tests.

## Phase 09 approved snapshots and allocation handoff

Ranking now consumes an actual immutable source captured by Admission under the same owning transaction lock as review/configuration/Candidate writes. Only current Approved submissions with an actual completed approval review are included; all other statuses and unsupported raw Approved flags are excluded. Saved evidence and file hashes are checked before complete export. This replaces live preflight pages as execution input while retaining the existing eligibility endpoint for diagnostics. Review approval remains separate from allocation/publication; CommissionMember has no ranking management/publish permission. [Snapshot/algorithm/publication contract](architecture/ranking-algorithm.md) freezes all versions and protects own-only published outcomes.

## Phase 08 actual score preview

GET /api/commission/applications/{id}/score-preview accepts optional selected classId and positive submissionRevision. CommissionMember within the existing submitted-campaign scope receives the actual saved submission's per-class Ranking calculation/breakdown/version/academic issues. It never uses an unsubmitted Candidate correction. The response includes observed application revision/rowVersion and saved submission revision; Administrator has no reviewer override. Admission enforces scope and prepares owned inputs, then uses the dedicated ranking.scores.preview typed HTTPS client. AcademicInputsOnly eligibility never substitutes for approval or Phase 09 ranking eligibility. [Exact routes, numeric policy and class structure](architecture/score-strategy.md); metadata-only scorePreviewInputs remain available as review evidence, not a second calculator.

Admission API → BLL → DAL implements the review workflow over [Candidate submissions](CANDIDATE_APPLICATIONS.md) and [configured stages](ADMISSION_ADMINISTRATION.md). Identity owns commission accounts/live sessions. ADR-017 records the scope, ownership and evidence decisions; [progress](IMPLEMENTATION_PROGRESS.md) records executed verification. No scoring engine, ranking run/publication or Commission React UI is delivered here.

## Authorization and access scope

Only CommissionMember may use commission endpoints or invoke their BLL operations. Candidate and Administrator are denied; Administrator manages accounts/configuration, with no implicit review override. Live JWT/session validation remains mandatory at gateway and service. Internal eligibility has a separate technical credential, not a business role.

No school/campaign assignments exist. The adopted scope is **all submitted applications in activated campaigns**, across schools/campaigns. Scope includes archived campaign history for reading, but mutation requires an active campaign and its review window. Draft campaigns, drafts and applications without a saved current submission are outside scope and return 404 for detail/document/history. Campaign/stage filters narrow this scope and never grant access. This is a deliberate project policy, not an assignment subsystem disguised as filtering. Any later restricted commission assignments must update every queue/detail/file/dashboard/decision query and tests together.

Starting review claims one submitted revision for the authenticated reviewer. All authorized CommissionMembers may inspect its submitted evidence/history; only its assigned reviewer can decide it. No client-supplied reviewer identity is accepted. No implicit takeover/reassignment exists. If an assigned account is deactivated, live authentication fails closed; a separately designed and audited recovery/reassignment operation is required before another reviewer can decide. There is no Administrator bypass.

## Review data, evidence and history

ApplicationReview stores owning application, submission revision, external reviewer ID, InProgress/Completed status, nullable Approved/ReturnedForCorrection decision, comment, started/completed UTC timestamps and SQL rowVersion. Unique application/submission revision permits one review per submitted revision. A composite FK references that application's exact submission snapshot; Restrict relationships preserve evidence. Start creates a new review, completion updates only that in-progress record, and corrected resubmission receives a new review. Earlier decisions/comments are never rewritten by the exposed API.

Details serialize the **last submitted snapshot**, including personal information, exam/grade results, ordered preferences and document metadata, rather than a candidate's current editable correction/profile. Current application summary/status/revision and history appear separately. CandidateName is a persisted SQL-computed projection of snapshot name fields for server-side queue search/sort; it is not another editable identity source. No passwords, stamps, refresh tokens or Identity security state are exposed or fetched for this view.

Details include scorePreviewInputs built from saved academic inputs and pinned class/formula definitions through the shared Phase 08 input factory. These are inputs, not score totals/breakdowns; actual strategies and calculated breakdowns remain Phase 08. Candidate submit, approval and eligibility share one completeness validator. Approval revalidates the frozen personal/academic/preference/document metadata and reads/hash-checks every submitted document before committing.

GET own /api/applications/{id}/reviews lets the Candidate read all own review records; existing history also contains the mandatory return comment. Candidates cannot update/delete review comments or change the reviewer through any request. Candidate ownership applies independently of commission permissions.

## Controlled transitions, time and conflicts

| Operation | Transition | Required conditions |
| --- | --- | --- |
| start-review | Submitted → UnderReview | Active campaign; [review open, review close); expected application rowVersion; saved submission; no review for that revision |
| approve | UnderReview → Approved | Assigned CommissionMember; same current in-progress review/submission; both expected rowVersions; review window; valid frozen evidence and intact files |
| return | UnderReview → ReturnedForCorrection | Same reviewer/concurrency rules; both review and correction windows open; meaningful mandatory comment |
| resubmit (Candidate API) | ReturnedForCorrection → Submitted | Owned editable correction; complete current data; [review open, correction deadline); new immutable submitted revision |

Open bounds are inclusive and closing bounds exclusive, using server TimeProvider/UTC. Return closes at correction deadline even if review remains open, avoiding a return the candidate cannot correct. Approval/start may continue until review close. Exactly-at-close requests fail. No reject/withdraw/reversal/carry-over behavior is invented. Approved content remains locked; Ranked/NotRanked remain future published outcome states.

Return comments are trimmed, 10–1000 characters with at least three letters/digits; whitespace/punctuation-only text is rejected. Approval comments are optional, maximum 1000. Disallowed control characters are rejected; normal newlines/tabs are plain text. These are project validation rules, not a semantic or legal certification.

Each decision requires application rowVersion and reviewRowVersion, checks reviewer ownership and the explicit state machine inside the same owning SQL transaction, then writes root revision/status, review, status history and non-sensitive audit together. Another reviewer cannot silently replace a claim/decision. Stale versions, repeated approval/start or invalid transitions return 409. There is no automatic command replay: on an uncertain response, GET current detail/history and review the persisted decision. Candidate submission requestId replay behavior is unchanged.

Queue/count/details/dashboard/eligibility batches use a shared SQL application lock on the same owning resource as exclusive configuration/candidate/review writes, keeping their split-query evidence/counts consistent. This conservative protocol and file hashing have unbenchmarked throughput costs; later QA must measure them before relaxing integrity. It is not a distributed transaction. No cross-service database access occurs.

## Queue and real dashboard

GET applications supports page (1+), pageSize (1–100), campaignId, stageId, status (Submitted/UnderReview/Approved/ReturnedForCorrection), submittedFromUtc inclusive, submittedToUtc exclusive, candidateName substring (141), registrationNumber exact positive bigint, reviewerId exact (450), and search (100; saved name or decimal registration text). Reviewer filtering refers to the current submitted revision's reviewer, not any historical assignment. Date offsets must be UTC; from must precede to. Unknown status/sort values and invalid bounds are rejected.

Allowlisted sortBy: submittedUtc (default), registrationNumber, candidateName, status; descending defaults true. Each sort adds application ID as deterministic tie-breaker. SQL parameters and database filtering/counting/paging are used; large offsets return an empty page without integer overflow. An empty selected campaign/filter is an empty result, not additional authorization. Returned-row names remain from the last submission while corrections are in progress.

GET dashboard accepts optional campaignId/stageId and recentLimit (1–20, default 10). totalSubmittedApplications counts the submitted cohort once per application, including returned/approved; pendingReviews is current Submitted, with separate UnderReview/Approved/ReturnedForCorrection counts. These four counts sum to total. Recent activity lists review records ordered by completed-or-started time then review ID, one latest activity per review; full started/decision transitions remain in application history. No draft or invented statistics are returned. Response carries scope text and observedUtc.

## Private staff documents

GET applications/{id}/documents/{documentId} uses the same commission scope and protected object reader as Candidate downloads. Default revision is the current last submitted revision; optional positive submissionRevision selects an actual historical submission. The document must be listed in that snapshot and its stored metadata/bytes must match the saved hash/length. An unsubmitted replacement is 404. A soft-removed historical object remains readable if that submitted revision references it. Candidate removal still hides it from ordinary Candidate current-file queries.

Responses are no-store, nosniff, attachment by default; preview=true is sandboxed inline. No physical paths/storage keys or public static URLs exist. Missing/corrupt content fails without exposing substitute bytes. File-size/signature/scanning/retention limits remain those of Phase 06; staff retrieval is not evidence of antivirus scanning or verified container volume permissions.

## HTTP surface

Bearer-only business routes have equivalent /api/v1/admission/commission aliases. Unknown JSON fields are rejected. Responses use dedicated DTOs; errors use ProblemDetails/ValidationProblemDetails with stable code, trace/correlation fields.

| Method / path | Request | Result |
| --- | --- | --- |
| GET /api/commission/dashboard | Campaign/stage/recentLimit query | Scope, observed time, real totals and recent activity |
| GET /api/commission/applications | Queue filters above | PageResponse of saved-name/current-state summaries |
| GET /api/commission/applications/{id} | — | Application summary, saved submission, all reviews/history, preview inputs and canStartReview/canApprove/canReturn |
| POST /api/commission/applications/{id}/start-review | rowVersion | Updated detail and assigned in-progress review |
| POST /api/commission/applications/{id}/approve | rowVersion, reviewRowVersion, comment? | Updated Approved detail |
| POST /api/commission/applications/{id}/return | rowVersion, reviewRowVersion, comment | Updated ReturnedForCorrection detail |
| GET /api/commission/applications/{id}/reviews | — | All immutable prior review decisions and current review |
| GET /api/commission/applications/{id}/documents/{documentId} | submissionRevision?, preview? | Authenticated saved document bytes |
| GET /api/applications/{id}/reviews | Candidate bearer, own ID | Own review comments/history records |
| GET /internal/v1/ranking-eligibility | campaignId, stageId, page, pageSize | Authenticated live approved-eligibility page |

## Internal eligibility boundary

The internal endpoint requires InternalService authentication and admission.eligibility.read, checked again in BLL. Only Ranking receives the dedicated random caller/recipient credential; Admission stores its SHA-256. Identity provisioning credentials and business JWTs cannot use it. YARP/Nginx do not route /internal. Ranking has an independent typed AdmissionEligibilityClient with consumer-owned DTOs; no shared business assembly or SQL access.

The requested stage must belong to the requested active, configuration-locked campaign and rankingAvailableUtc must have been reached. Query only Approved applications with a saved current submission and a Completed/Approved review of that exact revision. Every other state and a manually changed Approved flag without review evidence are excluded. Selected evidence is revalidated and document bytes checked; inconsistency fails the whole page (409/503), never returning a partial approved set. Archive/wrong-stage/early requests cannot rank. Account activation remains Identity's access-control concern; no undocumented live-account/enrollment/carry-over policy is invented as an Admission criterion.

Items contain application/registration/revision/approval time and frozen academic/preference data, excluding personal/contact/security information. Ordering is registration number; pageSize 1–100. observedUtc and isSnapshot=false explicitly mark a **live preflight query**. Different requests may observe different sets. Phase 09 must create/retain one consistent approved input snapshot with configuration/capacities/versions/hash before running allocation; it must never assemble these changing pages into a claimed frozen run. No ranking snapshot/run/publication endpoint is implemented by this phase.

Run tools/Initialize-Security.ps1 for fresh setup or tools/Initialize-ReviewSecurity.ps1 for an existing setup while affected services are stopped. The extension adds only the new scoped Ranking client/Admission hash, preserves old signing/session/provisioning material and ACLs, checks idempotent matching configuration, and rejects custom/partial client configuration rather than overwriting it. It reads private settings only to configure the actual service and prints no values. Partial setup after a process/power failure must be inspected privately before restarting; production secret provisioning/rotation remains deliberate operations work.

## Implemented use-case descriptions

1. **UC07-01 Inspect submitted evidence:** CommissionMember filters the authorized queue, opens a submitted record, reads saved personal/exam/preference data/history and downloads only files referenced by the chosen submitted revision. Draft/unsubmitted-file guesses return 404; another business role is denied.
2. **UC07-02 Claim and approve:** During review time, reviewer starts with the loaded application version, receives the claimed review/version, inspects evidence and approves using both versions. Evidence validation/hash failures leave the in-progress review unchanged; success atomically records approval/history/audit. A competing claim/decision conflicts.
3. **UC07-03 Return and correct:** Assigned reviewer returns with a meaningful comment before correction close. Owning Candidate reads the persistent reason, edits permitted data/files and resubmits using the existing requestId protocol. Old review/files/snapshot remain; staff cannot see unsubmitted corrections. A new review of the new saved revision may then approve.
4. **UC07-04 Monitor workload:** CommissionMember selects campaign/stage and receives actual cohort/status totals and recent review activity under the same access scope. There is no Administrator shortcut or fake chart data.
5. **UC07-05 Check ranking eligibility:** Ranking calls the private scoped endpoint after availability, receives only validated approved revisions without personal information, and treats the result as preflight data until Phase 09 freezes a real run input set. Invalid scope/credentials/stage/time/evidence fails closed.

The SQL HTTP tests and native trusted HTTPS/YARP verification exercise these use cases with synthetic accounts/data, including a complete real Candidate → reviewer return → correction → resubmission → approval journey. This closes Phase 06's cross-phase review integration gate once progress records the passing results. Browser UI/E2E, scoring/ranking, final Bulgarian Chapter 2 and unavailable Docker runtime verification remain later evidence.

## Development Swagger authorization

Development OpenAPI now declares a Bearer HTTP/JWT scheme on protected business operations and a distinct InternalService opaque-credential scheme on scoped private operations; anonymous public reads remain anonymous. Use the existing HTTPS gateway Swagger UI and paste an issued access JWT without a Bearer prefix into Authorize for Candidate/Commission actions. No credentials are prefilled or committed. Internal routes still require direct internal HTTPS/scopes and are rejected by the public gateway; metadata grants no permissions. The final schema/native checks and SQL suite are recorded in progress. This metadata correction does not change the existing authentication/authorization protocol or enable Production documentation.
