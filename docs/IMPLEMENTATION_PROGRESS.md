# EduApply implementation progress

Last updated: 2026-12-09 (Europe/Sofia). Stage 2 submission deadline: **2026-12-18**. This file records facts and outstanding work, not planned features as completed functionality.

## Baseline and inspection

- Initial Git branch: `microservices-starter`; HEAD: `d895092` (`Add React frontend and starter admission microservices`). The working tree was clean before Phase 00. No pre-existing AGENTS.md was found in the repository or inspected parent directories.
- Stage 1 is completed as documented in [Stage-1-checklist.md](Stage-1-checklist.md) and [Verification.md](Verification.md). Their 2026-11-03 checks are historical evidence, not rerun results.
- Seven .NET projects: Web/Services/Data/Models plus standalone Catalog/Applications/Ranking API starters. net8.0; SDK 8.0.425/latestPatch; EF/Identity packages and dotnet-ef 8.0.31. One existing combined Identity/admission DbContext and InitialCreate migration. No three-service API/BLL/DAL implementation yet.
- MVC cookie Identity and database-backed campaign reads exist. Application/preferences/documents/ranking/enrollment/administration pages are protected placeholders. Public Identity registration currently creates neither a Candidate role nor its profile. Legacy roles are Applicant, Committee and Administrator.
- Starter Catalog serves one explicitly labeled in-memory demo campaign. Applications and Ranking expose process health only. Frontend uses direct Vite proxy routes, not YARP; no authentication/business workflows there.
- Frontend manifest: React/React DOM ^19.3.1, TypeScript ~6.0.0, Vite ^8.3.6, plugin-react ^6.1.2. Lockfile resolves React 19.3.1, TypeScript 6.0.3, Vite 8.3.8, plugin-react 6.3.0. Explicit TypeScript strict mode is absent. Required Router/Tailwind/shadcn/query/forms/validation/dnd/charts/test libraries are not yet present.
- Existing green/teal styling and EduApply identity are preserved. No Compose, Dockerfiles, gateway, xUnit/Vitest/Playwright suite or completed Chapter 2 was found. Existing tools include local database setup and a Stage 1 HTTPS/Identity smoke script.
- Local tools observed: .NET SDKs 8.0.425 and 10.0.401; selected SDK 8.0.425; Node v24.20.0; npm 11.19.0; Docker CLI 29.8.2. CLI presence does not verify Docker daemon readiness, container resource capacity or SQL connectivity.
- Tracked-path check found no .env files, uploads, database files, node_modules, bin or obj paths. Local secret values were not read or printed. Builds generated only ignored outputs.

## Phase status register

Every row records status, actual features, evidence, decisions, unresolved issues and commits. Detailed acceptance criteria live in [DEVELOPMENT_PLAN.md](DEVELOPMENT_PLAN.md). Future phases remain Not started even when the baseline contains related skeletons.

| Phase | Status | Implemented features | Testing evidence | Decisions | Unresolved issues | Relevant commits |
| --- | --- | --- | --- | --- | --- | --- |
| 00 — Project initialization | Complete | AGENTS.md and eight engineering documents; README navigation; preliminary baseline inventory | Both baseline builds, documentation validator, manual consistency review and staged Git checks passed; documentation committed | ADR-001–009; tie policy proposed, version set pending | No Phase 00 blockers; implementation constraints below carry into Phase 01 | `6960bdf` — `docs: establish stage two engineering requirements`; completion record: `docs: record phase zero validation and completion` |
| 01 — Repository analysis | Not started | None in this phase; Phase 00 inspection is input only | Not run | ADR-001/008 migration constraints | Detailed inventory, compatibility/scope decisions, schedule risk | None |
| 02 — Multi-service and three-layer architecture | Not started | None; baseline projects are not target layers | Not run | ADR-001/002/008 | Service extraction, reference graph, supported-runtime upgrade | None |
| 03 — Databases, Docker Compose and API Gateway | Not started | None; legacy migration remains baseline only | Not run | ADR-002/007 | Owned schemas, migration setup, YARP, isolation/persistence/readiness | None |
| 04 — Identity and authentication | Not started | None; legacy cookie Identity remains baseline | Not run | ADR-003/004 | Canonical roles/profiles, JWT/refresh, token transport, migration | None |
| 05 — Administration backend | Not started | None; legacy page is a placeholder | Not run | ADR-001/005 | Validated CRUD, periods, formulas, commission management | None |
| 06 — Candidate backend | Not started | None; legacy models/pages are baseline | Not run | ADR-003/004 | Ownership, uploads, windows, numbering, preferences, corrections | None |
| 07 — Commission backend | Not started | None; legacy page is a placeholder | Not run | ADR-003/004 | Review transitions/comments, audit/concurrency, correction integration | None |
| 08 — Strategy Pattern | Not started | None; stored legacy StrategyKey is not Strategy implementation | Not run | ADR-005 | Concrete strategies, schema, precision/grade rules | None |
| 09 — Ranking Service | Not started | None; starter has health only | Not run | ADR-004/006 | Policy approval, frozen inputs, deferred acceptance, publication/history | None |
| 10 — Frontend foundation | Not started | None in this phase; React demo remains baseline | Not run | ADR-009; Phase 04 security decision pending | Strict mode, required libraries, gateway/auth client, accessible layouts | None |
| 11 — Candidate frontend | Not started | None | Not run | ADR-003/009 | API-backed candidate journey and responsive/E2E acceptance | None |
| 12 — Commission frontend | Not started | None | Not run | ADR-003/009 | Queue, private document review and decision workflows | None |
| 13 — Administrator frontend | Not started | None | Not run | ADR-005/006/009 | Real configuration/statistics, run/publication/history flows | None |
| 14 — Integration and quality assurance | Not started | None; historical Stage 1 checks are separate | Not run | All applicable ADRs | End-to-end, security, SQL/infrastructure, ranking and UI evidence | None |
| 15 — Chapter 2 and final delivery | Not started | None; Stage 1 notes are not Chapter 2 | Not run | Actual delivered ADRs required | Bulgarian chapter, actual ER/UML/code, final delivery evidence | None |

## Phase 00 evidence

Executed 2026-12-09 using the current working tree and existing restored dependencies:

| Check | Result and limitation |
| --- | --- |
| Repository file inventory, README/all existing docs, solution/project references, backend/frontend/tooling inspection | Completed; baseline facts and target gaps recorded above and in architecture |
| `git status --short`, branch and recent log inspection | Initial working tree clean on microservices-starter at d895092 |
| `dotnet build EduApply.sln --no-restore` | Passed; seven projects built; 0 warnings, 0 errors; selected SDK 8.0.425 |
| `npm --prefix frontend run build` | Passed; TypeScript build and Vite 8.3.8 production build; no target UI workflows implied |
| Runtime lifecycle verification | Microsoft sources checked; .NET 8 support ended 2026-11-10; ADR-008 records justified upgrade work |
| Inline Python documentation validator (`python -` with a PowerShell here-string) | Passed: nine required files, all local Markdown links/anchors, balanced code fences, 16 phase plans/register rows, AGENTS reading links and core requirement coverage; manual consistency review also completed |
| `git diff --check` | Passed; Git reported only automatic LF/CRLF normalization notices |
| `git diff --cached --check` and exact staged-file comparison | Passed; only the nine required files and README were staged; no application, dependency or schema changes |
| Local documentation commit and `git status --short` | `6960bdf` created successfully with the requested subject; working tree clean immediately afterward; this completion-only update is committed separately |

No clean restore, database migration, live Identity smoke, API browser journey, container startup, test coverage measurement or target business-suite execution was performed in Phase 00. No application, dependency, schema, seed, runtime pin or user-secret changes were made.

Phase 00 acceptance is satisfied. Phase 01 is ready to start with the baseline and unresolved constraints below; it remains Not started. No remote push was performed. The completion record uses its commit subject because a commit cannot contain its own final hash; resolve it from Git history when needed.

## Unresolved constraints and assumptions

1. **Runtime support:** preserve net8.0 in this documentation phase, but it is unsupported by the deadline; Phase 01 must validate an exact supported version set and Phase 02 must implement the justified upgrade (ADR-008).
2. **Migration:** Catalog and Applications starters converge into Admission; legacy combined data/Identity roles/routes require an explicit plan and regression tests. No data migration or replacement claim is made now.
3. **Policy:** no approved detailed tie-break rule was found; Mathematics/Bulgarian/grade/registration order remains proposed. Grade definition/scale, decimal precision/rounding and missing components remain unresolved.
4. **Workflow:** decide correction windows and exact time boundaries, registration-number scope/allocation, required documents/ranges and stage carry-over/enrollment effects before accepting dependent workflows.
5. **Security/storage:** token transport, private upload limits/retention, publication visibility, service credentials and consistent snapshot/idempotency details need implementation-phase decisions/tests.
6. **Legacy scope:** enrollment and notifications are existing models/placeholders; preserve them and decide required Stage 2 behavior in Phase 01 without silently expanding service count.
7. **Branding/language:** existing green/teal identity is present, so preserve it. Historical Bulgarian academic/setup content remains; new engineering documents are English.
8. **Schedule/environment:** deadline is 2026-12-18; time of day unspecified. Remaining phases are substantial. Detailed estimates/resource and SQL/Docker runtime validation belong to Phase 01; CLI/build success does not establish runtime readiness.

## Required entry for every phase update

Record phase/date/status; implemented behavior with paths/contracts; exact validation commands/results/environment; ADRs or policy approvals; unresolved issues/next actions; implementation commit hashes. Use a commit subject for the commit containing the entry itself, then resolve the hash afterward or in the next update. Never fabricate a self-referential commit hash. A later phase may close an earlier integration gate, but update both records before declaring completion.
