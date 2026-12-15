# EduApply engineering instructions

## Before every implementation phase

1. Read [requirements](docs/PROJECT_REQUIREMENTS.md), [architecture](docs/ARCHITECTURE.md), [business rules](docs/BUSINESS_RULES.md), [frontend guidelines](docs/FRONTEND_GUIDELINES.md), [development plan](docs/DEVELOPMENT_PLAN.md), [progress](docs/IMPLEMENTATION_PROGRESS.md), [decisions](docs/ARCHITECTURE_DECISIONS.md), and [testing guidelines](docs/TESTING_GUIDELINES.md).
   Also read the [verified repository audit](docs/REPOSITORY_AUDIT.md) and [requirements traceability](docs/REQUIREMENTS_TRACEABILITY.md); keep their observed statuses/evidence current when implementing mapped requirements. Read [service contracts](docs/SERVICE_CONTRACTS.md) for service boundaries and [admission configuration](docs/ADMISSION_ADMINISTRATION.md) before changing configuration, stage windows, scoring inputs or public catalog behavior.
   Read [candidate application contracts](docs/CANDIDATE_APPLICATIONS.md) before changing profiles, applications, academic results, preferences, files, submission, review integration or snapshot inputs.
   Read [candidate portal integration](docs/CANDIDATE_PORTAL.md) before changing Candidate routes, draft forms, private previews or browser workflow.
   Read [commission review contracts](docs/COMMISSION_REVIEWS.md) before changing review scope/claims, submitted evidence/files, comments, dashboards or ranking eligibility.
2. Inspect Git status and relevant code. Preserve EduApply branding, working behavior, Stage 1 evidence, and user changes. Distinguish observed implementation from planned requirements. Resolve document conflicts explicitly and record decisions; do not silently invent behavior.
   Read [authentication contracts and security operations](docs/AUTHENTICATION.md) before changing authentication, internal credentials or browser session clients.
   Read [infrastructure operations and verification limits](docs/INFRASTRUCTURE.md) before changing service configuration, migrations, containers or gateway behavior.
   Read the [implemented score Strategy contract](docs/architecture/score-strategy.md) before changing formulas, calculation, previews or ranking; reuse its calculator, version and rounding policy.
   Read the [ranking algorithm, snapshot and publication contract](docs/architecture/ranking-algorithm.md) before changing ranking, comparator criteria, capacity, stages, results or publication.
3. Implement only the requested phase and necessary prerequisites. Update its evidence and unresolved issues. Never mark it complete until every acceptance criterion passes.

## Mandatory implementation rules

- Identity, Admission, and Ranking each have separate API, BLL, and DAL .NET projects, with API → BLL → DAL dependencies only. YARP is the gateway. Each service owns one SQL Server database; never query another service's database.
- Use authenticated internal REST and typed HttpClient implementations. No Kafka or other messaging infrastructure without an identified requirement and explicit approval.
- Keep controllers thin, business logic in BLL, and EF entities, DbContext, configurations, and migrations in DAL. Use separate named files for every entity, DTO, request, response, interface, and service implementation. Do not expose EF entities in public responses or add generic repositories without demonstrated value.
- Follow the required stack and version policy. Preserve the existing .NET version unless a necessary upgrade is justified and recorded. ADR-008 records the current support conflict; do not silently ignore it.
- Enforce backend validation, role and ownership checks, ProblemDetails errors, async I/O, UTC storage, Europe/Sofia display, and decimal scores. Never execute administrator-provided code or replace EF migrations with manual SQL initialization.
- Exactly three primary roles: Candidate, CommissionMember, Administrator. Public registration must create a Candidate and profile. Preserve legacy access through an explicit tested migration.
- Use genuine scoring strategies and applicant-proposing deferred acceptance with class-specific scores and capacities. Only approved applications qualify. Separate execution from publication and retain immutable ranking history. Phase 09 adopts the explicit project comparator in ADR-019; preserve its exact criteria/version and FirstStageOnly-v1 reservation restrictions.
- Bulgarian UI; English source, API contracts, technical documentation, and commits; Bulgarian academic documentation. Preserve the existing visual identity and require accessible, responsive, functional UI with real API data.
- Never commit secrets, credentials, candidate documents, .env files, database files, node_modules, bin, or obj. Do not read or print local secret values during routine inspection.

## Validation and Git

- Run checks appropriate to the change; record exact commands, outcomes, and limitations in progress. Never present historical verification as a new test or fabricate coverage.
- Update requirements, architecture/ADRs, progress, and relevant documentation when behavior changes. Keep Chapter 2 aligned with implemented code.
- At every completed phase, make small meaningful commits and push all validated project changes to GitHub under the user's standing authorization. Inspect staged files and remote history first; preserve user changes, never force-push/reset/discard work, and never commit secrets or generated/private data. Report any push blocker honestly. This authorization does not imply merging PRs or deploying.
- Record implementation commit hashes in progress. For the commit containing that progress entry, reference its exact subject and resolve the hash afterward; do not invent a self-referential hash.
