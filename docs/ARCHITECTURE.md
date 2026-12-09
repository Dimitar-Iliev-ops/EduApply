# EduApply architecture

## Observed baseline (2026-12-09)

| Location | Observed responsibility and limitations |
| --- | --- |
| `EduApply.sln`, `Directory.Build.props`, `global.json` | Seven projects, net8.0, nullable enabled, warnings as errors; SDK pinned to 8.0.425 with latestPatch |
| `src/EduApply.Web` | MVC/Razor and standard cookie-based Identity UI, DI/startup and protected placeholder modules |
| `src/EduApply.Services` | Campaign reads through ICampaignService/CampaignService, returning view models |
| `src/EduApply.Data` | One Identity-derived AdmissionDbContext with all legacy entities, EF SQL Server configuration, InitialCreate migration and explicit development seed |
| `src/EduApply.Models` | View models/DTOs grouped in PageModels.cs |
| `src/Microservices/EduApply.Catalog.Api` | In-memory demo campaign endpoint and process health endpoint; no database |
| `src/Microservices/EduApply.Applications.Api` | Process health endpoint only |
| `src/Microservices/EduApply.Ranking.Api` | Process health endpoint only |
| `frontend/` | React/Vite TypeScript demo with fetch-based catalog and service status; direct Vite proxy to three starter APIs |

The legacy Web project references Services; Services references Data and Models. This is not yet the required per-service API/BLL/DAL layout. Multiple entities and DTOs share files. Identity uses Applicant/Committee/Administrator. Public registration does not currently provision a candidate role/profile. There is no implemented scoring strategy, allocation algorithm, YARP gateway, Compose topology, or automated xUnit/Vitest/Playwright suite. TypeScript configuration does not explicitly enable strict mode or inherit it from the root configuration.

The historical schema combines identity, admission, ranking, enrollment, and notifications in one database. It cannot be reused as a shared database for the new services. Historical setup and verification are in [Concept.md](Concept.md), [Verification.md](Verification.md), and [Microservices-starter.md](Microservices-starter.md).

## Required target (not implemented in Phase 00)

```mermaid
flowchart LR
    F[React + TypeScript] --> G[YARP API Gateway]
    G --> I[Identity API → BLL → DAL]
    G --> A[Admission API → BLL → DAL]
    G --> R[Ranking API → BLL → DAL]
    I --> ID[(Identity SQL Server database)]
    A --> AD[(Admission SQL Server database)]
    R --> RD[(Ranking SQL Server database)]
    R -->|Authenticated typed REST: frozen inputs| A
```

The diagram shows logical boundaries, not existing deployment. Identity issues credentials used by the gateway and services; token verification is configured per recipient. Business services authenticate internal requests independently of gateway checks.

| Owner | Authoritative data and behavior |
| --- | --- |
| Identity | ASP.NET Core Identity accounts/roles, credentials, refresh-token records, technical service credentials as required, minimal account-linked CandidateProfile, administrator-managed commission accounts |
| Admission | Campaigns, stages, schools, programs, classes, capacities, subject definitions, versioned formula configuration, application personal-data snapshots, exam results, document metadata/private storage access, ordered preferences, reviews and immutable registration numbers |
| Ranking | Strategy implementations, class-specific score computation, ranking input snapshots, run metadata, allocations/unmatched outcomes, publication records, historical results |
| YARP gateway | Public routing, forwarding of authorized requests, correlation and ingress policies; no business database, ranking algorithm, or duplicated business logic |
| React frontend | Bulgarian role-specific workflows; authenticated API client and accessible presentation; no authoritative scoring, role, period, or ownership decisions |

Minimal candidate profile provisioning belongs to Identity so account, Candidate role membership, and profile creation can commit in one local transaction. Admission owns application-specific personal and academic data, referring to the immutable Identity subject/profile identifier by value. No cross-database FK or direct profile-table query is allowed (ADR-003).

Formula configuration belongs to Admission; scoring strategy code and execution belong to Ranking BLL. Admission accepts only supported strategy keys and validated parameters using a versioned supported-strategy contract; how that schema is distributed is finalized in Phase 08 without cross-service persistence references. Ranking revalidates every snapshot and pins the formula/strategy versions for reproducibility.

Enrollment/notifications exist only as legacy models/placeholders. Their preservation/migration and any Stage 2 workflow scope must be decided in Phase 01. Do not introduce a fourth business service or database implicitly.

## Project layout and dependency rules

Planned naming (final moves are performed in Phase 02):

```text
src/Services/Identity/EduApply.Identity.Api
src/Services/Identity/EduApply.Identity.BLL
src/Services/Identity/EduApply.Identity.DAL
src/Services/Admission/EduApply.Admission.Api
src/Services/Admission/EduApply.Admission.BLL
src/Services/Admission/EduApply.Admission.DAL
src/Services/Ranking/EduApply.Ranking.Api
src/Services/Ranking/EduApply.Ranking.BLL
src/Services/Ranking/EduApply.Ranking.DAL
src/Gateway/EduApply.Gateway
frontend/
tests/
```

- Each business service has three physically separate .NET projects. API references BLL; BLL references DAL; DAL never references BLL/API. No circular or cross-service project references. Register DAL dependencies through BLL registration extensions so API does not require a direct DAL project reference.
- API handles HTTP contracts, authentication/authorization boundary, mapping, and transport validation. BLL enforces workflows, ownership, permissions, periods, scoring and ranking rules. DAL contains EF entities, DbContext, entity configurations, migrations, and persistence operations. Do not perform EF queries in endpoints/controllers.
- BLL input/output models are persistence-free, with API-specific requests/responses mapped at the boundary. All entity/DTO/request/response/interface/implementation types have their own appropriately named files, including extracted legacy grouped types when migrated.
- Use DI and async I/O with CancellationToken. Use narrow purposeful interfaces and typed models, not speculative frameworks or generic repositories. Business operations use local transactions and concurrency controls.

## REST and consistency

Internal endpoints require validated service credentials with constrained audience/scopes; a trusted network alone is insufficient. Use typed HttpClient implementations, configured URLs/timeouts, cancellation, correlation IDs, and bounded failure handling. Do not blindly retry mutating operations. Return ProblemDetails without secrets or stack traces, and document contracts in OpenAPI. Do not accept client-supplied identity/role claims as authority.

Ranking obtains an internally authenticated, versioned Admission snapshot containing only approved eligible applications and the corresponding ordered preferences, capacities, academic components, and formula definitions. Admission must produce a consistent snapshot; Ranking must never assemble changing pages into a supposedly fixed input set. Ranking persists the snapshot and its version/hash before computation. Freeze and version semantics, request idempotency, and concurrent-edit checks are designed/tested in Phases 06–09.

Use subject and domain IDs by value across services, never shared EF entities or database navigation properties. New cross-service operations require explicit retry/idempotency and partial-failure semantics, not an assumed distributed transaction. No Kafka or other messaging without an identified and explicitly approved requirement.

## Database and infrastructure standards

- Exactly three independent SQL Server databases with distinct service credentials, DbContexts, EF migrations, and persistent storage. The baseline LocalDB remains a development legacy option, not the target infrastructure.
- Compose target: one SQL Server container per business service and a private database network per service/SQL pair. Only that service and its migration job join the corresponding database network; gateway/frontend and peer services do not. Services may communicate on an application network; SQL containers do not join it. No public SQL port by default. This is the chosen isolation topology (ADR-007).
- Environment variables configure services; secrets are supplied locally/deployment-side and never committed. Non-secret configuration examples use placeholders. Exclude .env variants, database data/backups, private uploads, generated outputs and dependency directories before creating them.
- Health checks distinguish process liveness from dependency readiness. Readiness verifies the owning database; it must not claim the entire workflow is healthy merely because a process responds. Compose startup ordering does not replace bounded retry/recovery handling.
- Apply EF Core migrations through a controlled migration step with least-privilege runtime credentials; do not rely on manual schema initialization scripts. Validate empty-database creation and upgrade paths. Never erase/recreate a user's database as a routine migration.
- Documents use private persistent storage owned by Admission, outside Git and public web roots, with authorized upload/download endpoints. Store safe generated keys and metadata, not trusted user paths. Final limits/type policy/retention require documented decisions before upload implementation.

## Cross-cutting security and data

JWT signature, issuer, audience and lifetime validation, refresh-token rotation/revocation/reuse handling, role checks and resource ownership are enforced server-side. Choose and document browser token transport in Phase 04; persistent browser storage for refresh tokens is not an assumed default. Protect cookie-based mutations against CSRF when applicable, restrict CORS, and enforce HTTPS for deployed communication. Service credentials must not become browser credentials.

Use decimal throughout score computation, explicit EF precision, validated declarative formulas, UTC timestamps, and Europe/Sofia user-facing dates. Audit review, configuration, ranking and publication changes without logging credentials or document contents. Preserve historical snapshots even if source configuration changes. Exact precision/rounding, stage carry-over, publication visibility, and retention decisions remain tracked in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md).
