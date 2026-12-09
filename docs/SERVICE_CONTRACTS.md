# Service contracts and engineering conventions

Phase 02, 2026-12-09. These are compiled consumer contracts and transport conventions, not a claim that the corresponding business endpoints already exist. Server behavior is implemented in Phases 04–09. Currently only demo catalog, health and Development OpenAPI endpoints are served. Unimplemented internal routes return 404, including at the gateway.

## Structure and ownership

Each service has its own API, BLL and DAL project under `src/services/{service}`. API → BLL → DAL; API/BLL may reference the small `EduApply.ServiceDefaults` technical project, which references no business project and performs no database access. DAL has no project reference. No service imports another service's contracts assembly or persistence; consumer DTOs live in that consumer's BLL, one type per file. Update producer OpenAPI/contract tests when adding a server endpoint rather than assuming independent DTOs remain compatible automatically.

Identity owns accounts/roles/authentication/basic account information. Admission owns candidate admission profiles and the admission domain. Ranking owns scoring execution, snapshots, runs/allocations/history/publication. No endpoint performs a peer database query. The legacy MVC host is a transitional regression application with its original combined schema, not a fourth target business service.

## Typed internal client contracts

All relative paths below are rooted at a configured HTTPS origin. They are reserved `/internal/v1/` contracts and must require audience/scope validation when server operations are implemented. The gateway rejects `/internal` paths and has no forwarding routes in Phase 02.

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

Each service independently binds optional `Database:ConnectionString` and `Database:CommandTimeoutSeconds` (1–60; default 10). Missing database configuration permits liveness/OpenAPI/demo startup, but SQL readiness is 503. There is no implicit connection to LocalDB or a peer store, no automatic migration or seed, and no committed connection string. New DAL schemas/migrations and actual isolated database deployment belong to Phase 03. Readiness connectivity is not evidence that a future schema/workflow is complete.

For each used upstream, configure `InternalApis:{Identity|Admission|Ranking}:BaseAddress`, `TimeoutSeconds` (1–60; default 10) and `BearerToken` outside Git. Environment equivalents use double underscores. BaseAddress must be an HTTPS origin with no path/query/fragment/userinfo. Credentials are mandatory when a client is resolved; absence/HTTP origin fails with OptionsValidationException before network access. No clients are invoked merely to start a scaffold host.

`BearerToken` is a transport bootstrap for a scoped service credential; it is not an implemented token issuer, credential-rotation service or authentication policy. Phase 04 must supply trusted short-lived service credentials and audience/scope enforcement, with renewable token acquisition replacing static configuration if required. No unauthenticated internal business endpoint is exposed in the meantime. Do not copy fixture credentials into application configuration.

All methods propagate CancellationToken. HttpClient has a finite request timeout and pooled connection lifetime of five minutes. Automatic redirects/cookies are disabled, Authorization is redacted from HTTP logs, and correlation ID propagates to the upstream. There are **no automatic retries**: callers cannot accidentally duplicate POST/snapshot/provisioning operations on partial failure. Non-success HTTP responses throw HttpRequestException, network cancellation stays cancellation, and empty JSON is rejected. Phase-specific retry policies require explicit idempotency/replay tests; a stable header alone is not proof the producer deduplicates requests.

## HTTP presentation conventions

- BLL/DAL expose Add{Service}Business/Add{Service}Persistence registration extensions. API calls BLL registration, not DbContext or persistence operations. Controllers remain thin; request/DTO/interface/implementation types have separate files.
- New public business routes use `/api/v1/{service}/...`; internal contract major version is `/internal/v1/...`. Do not add a versioning package solely for path conventions. Breaking changes require a new version and compatibility plan.
- `AddServiceDefaults` registers controllers, DataAnnotations/ApiController validation, safe ProblemDetails, exception handling, health and OpenAPI. `UseServiceDefaults` wires the HTTP middleware/endpoints. Unexpected errors return a generic 500; automatic invalid-model responses are ValidationProblemDetails. No internal exception detail is sent to callers.
- `X-Correlation-ID` accepts at most 64 ASCII alphanumerics, hyphens or underscores; otherwise generate a fresh ID. Include it in response headers and ProblemDetails extensions. Request logs include structured method/path/status and correlation scope, never bodies/tokens/documents.
- Shared pagination is technical only: PageRequest defaults page 1/size 20, permits positive pages/size 1–100; PageResponse<T> contains items/page/pageSize/totalCount. BLL handles pagination with overflow-safe offsets. SQL-backed implementations must apply deterministic ordering and database pagination in DAL.
- `/health` is JSON process status, `/health/live` is process liveness, `/health/ready` is dependency readiness. New SQL readiness is 503 without configured reachable storage; gateway readiness is 503 until Phase 03 routes exist. Do not treat these as admission workflow health.
- Development hosts expose `/openapi/v1.json`; production does not. This is the OpenAPI document, not a bundled Swagger browser UI. Legacy URLs `/api/catalog/campaigns`, `/api/catalog/health`, `/api/applications/health` remain aliases on Admission, and `/api/ranking/health` on Ranking. Demo payload is explicitly IsDemo=true; it is not a real campaign administration API.

## Registration consistency change from Phase 00

The Phase 02 request explicitly assigns candidate admission profiles to Admission, superseding the earlier plan for an Identity-owned CandidateProfile in ADR-003. Identity stores only account identity; Admission's CandidateAdmissionProfile has a unique IdentitySubjectId value and no Identity navigation/FK. No source database/Applicant data was moved now.

Phase 04 must implement recoverable REST provisioning: retain durable provisioning state and a stable subject/key, do not report registration success or permit candidate authentication before account/role/profile are complete, retry/reconcile partial failures idempotently, and expose an actionable failure without granting an incomplete account access. This is a distributed consistency process, not an atomic transaction across databases. Exact recovery/compensation/activation behavior requires integration tests before registration completion. No Kafka or distributed transaction infrastructure is implied.
