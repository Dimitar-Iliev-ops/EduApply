# EduApply Stage 2 project requirements

Phase 09 supplies the [Ranking backend](architecture/ranking-algorithm.md): consistent immutable approved source snapshots, per-class Strategy scores, deterministic applicant-proposing deferred acceptance, durable versioned history/statistics and separate authorized atomic publication with own-only Candidate results. Its explicit fallback instruction adopts the five-level project comparator (ADR-019), superseding the earlier proposal gate without claiming supervisor/legal approval. FirstStageOnly-v1 rejects unsupported subsequent stages and all reruns after publication; no occupied place is silently released. Optional enrollment/notice delivery, role UI and final Chapter 2 remain separate scope; earlier phase delta paragraphs below are historical where superseded.

Phase 08 supplies the [implemented score Strategy engine](architecture/score-strategy.md): four genuine strategies (the requested minimum is three), immutable formula/implementation/policy versions, mathematical validation and backend unsaved Admin/own Candidate/authorized Commission previews. FinalOnly-v1 fixes decimal, final rounding, required/optional and academic eligibility semantics. Ranking runs, score persistence/publication, frontend integration and Chapter 2 remain separate acceptance gates. Earlier phase paragraphs below are historical deltas superseded by this implementation and Phase 07's completed review integration.

Phase 07 adds the real [Commission review/eligibility backend](COMMISSION_REVIEWS.md): submitted queue/details/private historical documents, exclusive reviewer claims, versioned approval/mandatory return comments, retained reviews/history, actual scoped dashboard aggregates and private approved-only preflight eligibility. Administrator has no implicit reviewer permission; no campaign/school assignments exist, so the documented scope covers activated-campaign submitted evidence. Strategies/ranking/publication, role React screens and final Chapter 2 remain later phases.

Phase 06 implementation delta: the [candidate backend contract](CANDIDATE_APPLICATIONS.md) records real profile/application/academic/preference/private-file/submission APIs, explicit personal/document policy and atomic immutable submission revisions. Reviewer operations, genuine scoring, ranking/publication and role React screens remain their planned phases. The commission return/correction/approval integration gate remains open until Phase 07; see progress and traceability rather than treating backend delivery as completed UI or final platform acceptance.

Phase 05 implemented admission configuration contracts, conservative activated-campaign history protection, UTC stage gates and versioned formula metadata are specified in [ADMISSION_ADMINISTRATION.md](ADMISSION_ADMINISTRATION.md) and ADR-015. They do not imply calculation, application or publication workflow completion.

Established: 2026-12-09. Stage 2 submission deadline: **2026-12-18**, Europe/Sofia. The deadline time is not specified; do not assume one. Stage 1 is the completed baseline, not evidence that the final platform is implemented.

## Scope and document authority

Phase 00 establishes engineering instructions and documentation only. Subsequent implementation follows [DEVELOPMENT_PLAN.md](DEVELOPMENT_PLAN.md), with evidence in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md). Read all documents linked from [AGENTS.md](../AGENTS.md) before implementing a phase.

These documents define the Stage 2 target. Existing README setup instructions and Bulgarian Stage 1 documents remain evidence of their historical implementation. Stage 2 service boundaries supersede earlier suggestions of a single shared database or independently persisted Catalog service. Do not rewrite historical results as if the target already existed. Record changes and conflicts in [ARCHITECTURE_DECISIONS.md](ARCHITECTURE_DECISIONS.md).

Preserve the project name **EduApply**, author attribution, existing visual identity, functioning MVC application, React demo, migrations, and user changes during a planned migration. Do not delete the baseline before replacement behavior is verified.

## Required platform

| Area | Mandatory target |
| --- | --- |
| Business services | Identity Service, Admission Service, Ranking Service |
| Backend layers | Three separate .NET projects per service: API (presentation), BLL (business logic), DAL (data access); API → BLL → DAL; no cycles or cross-service project references |
| Gateway | YARP API Gateway; React accesses public business APIs through it |
| Persistence | Three independent Microsoft SQL Server databases, one per business service; no shared DbContext, cross-database queries, or cross-service foreign keys |
| Communication | Authenticated internal REST through typed HttpClient implementations; no messaging infrastructure without a genuine approved requirement |
| Frontend | React + TypeScript strict mode + Vite |
| Infrastructure | Docker and Docker Compose, environment variables, persistent volumes, health checks, isolated database networks |

Detailed responsibilities and migration constraints are in [ARCHITECTURE.md](ARCHITECTURE.md).

## Mandatory technology stack

- Backend: C#, ASP.NET Core Web API, EF Core Code First, Microsoft SQL Server, ASP.NET Core Identity, JWT authentication and refresh tokens, role-based authorization, dependency injection, async/await, Swagger/OpenAPI, YARP, and xUnit.
- Frontend: React, TypeScript strict mode, Vite, React Router, Tailwind CSS, shadcn/ui, Lucide React, TanStack Query, React Hook Form, Zod, dnd-kit, Recharts where appropriate, Vitest, React Testing Library, and Playwright.
- Infrastructure: Docker/Compose and the isolation, persistence, configuration, and health requirements above.

Use compatible, supported stable dependencies. Preserve lockfiles and verify engine requirements, peer dependencies, runtime support, security advisories, builds, and tests when changing packages. Do not select versions solely because they are newest. Preserve the current .NET version unless an upgrade is necessary and justified in an ADR. The current .NET 8 support conflict and planned resolution are recorded in ADR-008; Phase 02 implements the justified net10.0/SDK 10.0.405/EF 10.0.16 upgrade. The complete frontend target stack is required across the frontend phases, not installed speculatively during documentation work.

## Functional requirements

| Role | Required capabilities |
| --- | --- |
| Candidate | Public registration assigns Candidate and creates a corresponding profile; complete application data and exam results; upload documents; add and reorder preferences; submit in permitted periods; correct returned applications; view published results |
| CommissionMember | Review submitted applications and documents; approve or return applications; a return requires a meaningful comment |
| Administrator | Manage campaigns, stages, schools, programs, classes, exam subjects, capacities, scoring formulas, commission accounts, ranking execution, and publication |

These are exactly the three primary business roles. Anonymous catalog access is a public access state, and service authentication is a technical identity, not an additional business role. Existing Applicant/Committee names require an explicit compatibility migration.

Scores must use a genuine Strategy Design Pattern and a configurable formula for each class. Only approved applications enter ranking. Ranking uses applicant-proposing deferred acceptance, ordered preferences, class-specific scores, and capacity limits. Execution and publication are distinct operations. Snapshots and historical results are retained. The adopted project-specific equal-score order and the Phase 09 authorization basis are in [BUSINESS_RULES.md](BUSINESS_RULES.md); it is not an official Bulgarian legal requirement.

## Engineering and product quality

- Separate appropriately named files for every entity, DTO, request, response, service interface, and implementation. Thin controllers; BLL business logic; DAL EF entities, context, configurations, and migrations. Strongly typed public contracts must never expose EF entities.
- Prefer simple, purposeful abstractions. Avoid generic repositories without demonstrated value. All database/network I/O is asynchronous with cancellation where supported.
- Backend validation, consistent ProblemDetails, backend role and resource ownership enforcement, safe document handling, secret exclusion, UTC persisted timestamps, Europe/Sofia presentation, and decimal score arithmetic are mandatory.
- Administrator configuration is validated declarative data, never arbitrary executable code. Database initialization/evolution uses EF migrations, not replacement SQL scripts.
- Bulgarian user interface; English source code, API contracts, technical documentation, and commits. Academic documentation is Bulgarian. Existing Bulgarian academic material is preserved.
- Professional educational SaaS quality: responsive role-specific navigation, reusable components, accessible forms/tables, consistent loading/empty/error states, confirmations, toasts, real dashboard statistics, keyboard access, mobile/tablet/desktop behavior, and purposeful visual feedback. Every visible action must work. No fabricated statistics, fake testimonials, or decorative action buttons.

## Academic delivery

Phase 15 must deliver a Bulgarian chapter titled **Глава 2. Проектиране и технологии** containing:

1. Actual system architecture, three-layer architecture, and service communication.
2. ER diagrams for all three implemented databases and three UML use-case diagrams, one for each primary role.
3. Ranking algorithm, equal-score policy and its project-specific status, including a worked example.
4. Technology selection and justification; genuine Strategy Pattern justification and implementation.
5. Security and access control, relevant diagrams, and real code examples linked to the implementation revision.

The chapter must describe implemented behavior, identify remaining limitations, and avoid invented diagrams, test evidence, official policy claims, or code examples. Its final filename/format will be selected in Phase 15; no completed chapter is claimed in Phase 00.

## Completion and change control

All phase acceptance criteria and applicable tests must pass before completion is recorded. Each phase records status, actual features, evidence, architectural decisions, unresolved issues, and relevant commits. The deadline never justifies removing mandatory requirements or declaring incomplete work finished. Record any schedule risk explicitly. Local commits must be small, meaningful, validated, and honest; never discard user changes or push without explicit authorization.

Phase 04 security and account API contracts are recorded in [AUTHENTICATION.md](AUTHENTICATION.md) and ADR-014. These decisions implement the required authentication stack; later frontend work must use their HTTPS/cookie/CSRF/single-flight protocol. Stage 1 cutover and Docker/SMTP operational evidence remain separate recorded gates.


## Phase 11 delivery mapping

The public/Candidate frontend implementing these requirements is documented in [Candidate portal](CANDIDATE_PORTAL.md), with actual commands and acceptance evidence in [progress](IMPLEMENTATION_PROGRESS.md). Existing service ownership, exact roles, score strategies and FirstStageOnly-v1 remain unchanged. Commission and Administrator workflow screens and the final Bulgarian Chapter 2 remain later deliveries.
