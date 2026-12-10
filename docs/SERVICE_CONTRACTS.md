# Service contracts and engineering conventions

Phase 05 current contract: [admission administration/public catalog](ADMISSION_ADMINISTRATION.md) now implements SQL-backed configuration CRUD, immutable formula versions, controlled-clock dates, audit and rowVersion. Safe public versioned campaign/school/program/class/subject/formula lists/details are operational; the labeled demo remains only on its compatibility alias. Identity account APIs are unchanged. Reserved scoring/snapshot DTOs below remain future consumer scaffolds and must be aligned with these structured definitions before Phase 08/09 producer implementation.

Current Phase 04 authentication/provisioning/session endpoints are implemented and verified with owning SQL databases. [AUTHENTICATION.md](AUTHENTICATION.md) is authoritative for their actual contracts, HTTPS, cookies/CSRF, roles, credential scopes, recovery and operational limits. Earlier Phase 02/03 endpoint absence and deny-all-auth statements below are historical where explicitly identified; scoring/ranking producers remain future work.


Established Phase 02, updated Phase 03 (2026-12-09). These are compiled consumer contracts, not completed business endpoints. Business server behavior remains Phases 04–09. Phase 03 adds gateway forwarding, controlled EF initialization and Development Swagger UI to the demo/health/OpenAPI baseline. Unimplemented internal routes remain 404, including at the gateway. Infrastructure operations and verification limits are in [INFRASTRUCTURE.md](INFRASTRUCTURE.md).

## Structure and ownership

Each service has its own API, BLL and DAL project under `src/services/{service}`. API → BLL → DAL; API/BLL may reference the small `EduApply.ServiceDefaults` technical project, which references no business project and performs no database access. DAL has no project reference. No service imports another service's contracts assembly or persistence; consumer DTOs live in that consumer's BLL, one type per file. Update producer OpenAPI/contract tests when adding a server endpoint rather than assuming independent DTOs remain compatible automatically.

Identity owns accounts/roles/authentication/basic account information. Admission owns candidate admission profiles and the admission domain. Ranking owns scoring execution, snapshots, runs/allocations/history/publication. No endpoint performs a peer database query. The legacy MVC host is a transitional regression application with its original combined schema, not a fourth target business service.

## Typed internal client contracts

All relative paths below are rooted at a configured HTTPS origin. They are reserved `/internal/v1/` contracts and must require audience/scope validation when implemented. The gateway rejects internal paths, forwards explicit public routes and fails closed on protected namespaces until JWT integration.

| Consumer client (BLL) | Owner and method/path | Request / response | Future server rule |
| --- | --- | --- | --- |
| Identity: CandidateProfileProvisioningClient | Admission: PUT `/internal/v1/candidate-profiles/{subjectId}` | ProvisionCandidateProfileRequest → CandidateProfileResponse | Subject is immutable Identity ID; unique subject constraint; same request returns same profile; conflicting payload returns 409. Provisioning only, not a general profile-update bypass |
| Admission: IdentityLookupClient | Identity: GET `/internal/v1/identities/{subjectId}` | IdentityLookupResponse (subject, active state, roles) | Constrained service scope and minimal necessary identity; never a public user-directory endpoint |
| Ranking: AdmissionInputsClient | Admission: POST `/internal/v1/ranking-inputs` | SnapshotCreationRequest (campaign, stage, expected revision), Idempotency-Key UUID → SnapshotDescriptor | Persist one consistent approved-only frozen set/version/hash; stable request key must deduplicate identical commands and reject conflicting reuse |
| Ranking: AdmissionInputsClient | Admission: GET `/internal/v1/ranking-inputs/{snapshotId}/applications` | AdmissionDataResponse with ApprovedApplicationInput/PreferenceInput | Same snapshot/version, ordered distinct preferences and registration number; not independently changing application pages |
| Ranking: AdmissionInputsClient | Admission: GET `/internal/v1/ranking-inputs/{snapshotId}/formulas` | FormulaConfigurationResponse list | Same snapshot's capacities, declarative parameters, strategy/formula versions; no executable expressions |
| Admission: RankingResultsClient | Ranking: POST `/internal/v1/score-previews` | ScorePreviewRequest → ScorePreviewResponse | Pure preview through Ranking's actual strategies; no duplicated Admission calculator, persisted allocation or publication side effect |
| Admission: RankingResultsClient | Ranking: GET `/internal/v1/published-results/{resultId}` | PublishedRankingResultResponse | Published results only; constrained caller scope plus business authorization as applicable; no draft result leakage |

Subject path segments are escaped. Preview validation/calculation, snapshot consistency/hash verification, run/publication semantics and producer contracts remain later-phase acceptance items; these clients do not pretend to implement them. Current tests validate typed serialization, stable request ID, cancellation and no automatic retry after a failed POST.

## Configuration and resilience

Each service independently binds optional `Database:ConnectionString` and `Database:CommandTimeoutSeconds` (1–60; default 10). Missing configuration permits liveness/OpenAPI/demo startup, but SQL readiness is 503. There is no implicit LocalDB/peer connection or committed credential. Explicit Phase 03 --migrate jobs own EF initialization; regular API startup never migrates/seeds. Readiness requires reachable storage and no pending migrations, not business workflow completion. Container deployment remains runtime-unverified without Docker.

For each used upstream, configure `InternalApis:{Identity|Admission|Ranking}:BaseAddress`, `TimeoutSeconds` (1–60; default 10) and `BearerToken` outside Git. Environment equivalents use double underscores. BaseAddress must be an HTTPS origin with no path/query/fragment/userinfo. Credentials are mandatory when a client is resolved; absence/HTTP origin fails with OptionsValidationException before network access. No clients are invoked merely to start a scaffold host.

Phase 04 implements per-caller/recipient random opaque credentials; recipients hold hashes and scopes, with a separate InternalService authentication scheme. This replaces the earlier prospective short-lived-token plan (ADR-014). Admission provisioning, Identity lookup and live session validation are implemented; other business producers remain later phases. Do not copy fixture credentials into configuration. Optional ServerCertificateSha256 pins support development self-signed HTTPS with hostname/date checks; normal trusted TLS is accepted. Internal clients disable environment proxies as well as redirects/cookies.

All methods propagate CancellationToken. HttpClient has a finite request timeout and pooled connection lifetime of five minutes. Automatic redirects/cookies are disabled, Authorization is redacted from HTTP logs, and correlation ID propagates to the upstream. There are **no automatic retries**: callers cannot accidentally duplicate POST/snapshot/provisioning operations on partial failure. Non-success HTTP responses throw HttpRequestException, network cancellation stays cancellation, and empty JSON is rejected. Phase-specific retry policies require explicit idempotency/replay tests; a stable header alone is not proof the producer deduplicates requests.

## HTTP presentation conventions

- BLL/DAL expose Add{Service}Business/Add{Service}Persistence registration extensions. API calls BLL registration, not DbContext or persistence operations. Controllers remain thin; request/DTO/interface/implementation types have separate files.
- New public business routes use `/api/v1/{service}/...`; internal contract major version is `/internal/v1/...`. Do not add a versioning package solely for path conventions. Breaking changes require a new version and compatibility plan.
- `AddServiceDefaults` registers controllers, DataAnnotations/ApiController validation, safe ProblemDetails, exception handling, health and OpenAPI. `UseServiceDefaults` wires the HTTP middleware/endpoints. Unexpected errors return a generic 500; automatic invalid-model responses are ValidationProblemDetails. No internal exception detail is sent to callers.
- `X-Correlation-ID` accepts at most 64 ASCII alphanumerics, hyphens or underscores; otherwise generate a fresh ID. Include it in response headers and ProblemDetails extensions. Request logs include structured method/path/status and correlation scope, never bodies/tokens/documents.
- Shared pagination is technical only: PageRequest defaults page 1/size 20, permits positive pages/size 1–100; PageResponse<T> contains items/page/pageSize/totalCount. BLL handles pagination with overflow-safe offsets. SQL-backed implementations must apply deterministic ordering and database pagination in DAL.
- `/health` is JSON process status, `/health/live` is process liveness, `/health/ready` is dependency readiness. SQL readiness is 503 without reachable migrated storage; gateway readiness checks all three upstreams. These are not admission workflow health.
- Development exposes `/openapi/v1.json` and `/swagger/index.html`; gateway serves owner documents under `/docs/{owner}/openapi.json`. Production excludes them. Legacy catalog/application health/read aliases stay on Admission, and ranking health on Ranking. IsDemo=true remains explicit; no real campaign administration is claimed. Gateway protected routes require validated JWT/live-session state in Phase 04; owner APIs/BLL enforce their own permissions. Arbitrary bearer text grants nothing. Sensitive actions require HTTPS.

## Registration consistency change from Phase 00

The Phase 02 request explicitly assigns candidate admission profiles to Admission, superseding the earlier plan for an Identity-owned CandidateProfile in ADR-003. Identity stores only account identity; Admission's CandidateAdmissionProfile has a unique IdentitySubjectId value and no Identity navigation/FK. No source database/Applicant data was moved now.

Phase 04 implements recoverable REST provisioning: retain durable provisioning state and a stable subject/key, do not report registration success or permit candidate authentication before account/role/profile are complete, retry/reconcile partial failures idempotently, and expose an actionable failure without granting an incomplete account access. This is a distributed consistency process, not an atomic transaction across databases. The SQL-backed HTTP tests verify recovery, duplicate/concurrent provisioning, no incomplete login and successful completion; see AUTHENTICATION.md. No Kafka or distributed transaction infrastructure is implied.
