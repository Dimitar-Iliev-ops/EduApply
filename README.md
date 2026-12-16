# EduApply

EduApply is a Bulgarian-language school admissions platform. Candidates submit academic results, private documents and ordered preferences. Commission members review submitted evidence and approve or return applications. Administrators configure campaigns, formulas and classes, then execute and publish rankings.

![System architecture](docs/diagrams/rendered/system-architecture.png)

| Component | Responsibility |
| --- | --- |
| Identity Service | Accounts, roles, active sessions, refresh rotation and Candidate provisioning |
| Admission Service | Campaigns, classes, formulas, applications, private documents, reviews and immutable ranking inputs |
| Ranking Service | Class-specific scoring, deferred acceptance, ranking history and publication |
| YARP and React | Public API routing, same-origin HTTPS and three role workspaces |

Each backend has API → BLL → DAL projects and its own SQL Server database. Business services exchange authenticated REST calls through typed clients.

## Stack and repository

.NET 10 and C#, ASP.NET Core Web API and Identity, EF Core Code First, SQL Server, JWT, YARP and xUnit. The frontend uses React, strict TypeScript, Vite, React Router, Tailwind CSS, shadcn/ui, Lucide React, TanStack Query, React Hook Form, Zod, dnd-kit and Recharts. The test tools include Vitest, React Testing Library and Playwright.

- `src/services` contains the Identity, Admission and Ranking projects.
- `src/gateway` and `src/shared` contain YARP and HTTP/security defaults.
- `src/frontend` contains the React features, shared components and browser tests.
- `tests`, `tools` and `docs` contain verification, development setup and submission material.
- `src/EduApply.Web`, `src/EduApply.Data`, `src/EduApply.Services` and `src/EduApply.Models` preserve the Stage 1 MVC application.

## Docker Compose

Use PowerShell 7 and a running Linux-container engine with Docker Compose. Allocate memory and disk for three SQL Server instances and the application containers. The initializers write ignored configuration, per-owner SQL credentials and development security material.

```powershell
./tools/Initialize-Environment.ps1
./tools/Initialize-Security.ps1
docker compose config --quiet
docker compose up --build --detach
docker compose ps --all
```

If port 8080 is occupied, set `$env:FRONTEND_PORT='8470'` before startup. The browser uses HTTPS on port 8443. Trust the specific development certificate at `.local/security/frontend/tls.crt` locally.

| Surface | Local address |
| --- | --- |
| Frontend | [https://localhost:8443/](https://localhost:8443/) |
| API Gateway diagnostics | [http://127.0.0.1:8081/health/ready](http://127.0.0.1:8081/health/ready) |
| Swagger UI | [https://localhost:8443/swagger/index.html](https://localhost:8443/swagger/index.html) |
| Development OpenAPI | [Identity](https://localhost:8443/docs/identity/openapi.json), [Admission](https://localhost:8443/docs/admission/openapi.json), [Ranking](https://localhost:8443/docs/ranking/openapi.json) |

The migration jobs apply EF Core migrations and initialize runtime database principals. Keep the three SQL volumes, private document volume and Identity key volume across restarts. See [infrastructure](docs/INFRASTRUCTURE.md).

## Optional development data

Public registration always creates a Candidate. Provision the Development Administrator through the Identity migration job with private local settings. The optional fictional fixture uses an ignored JSON account file containing the local Administrator's `email` and `password`. Use the isolated `eduapply-phase14` Compose project and the private file described in the [QA setup and seed instructions](docs/qa/TEST_REPORT.md).

```powershell
$env:EDUAPPLY_DEMO_ENABLE='1'
$env:EDUAPPLY_DEMO_TARGET='compose'
$env:EDUAPPLY_DEMO_ADMIN_FILE=(Resolve-Path .local/security/phase14-compose-admin.json).Path
python -u tools/seed_phase14_demo.py
```

The example path is the operator's private account file. The fixture uses actual stage windows and takes several minutes. Repeating a completed key is read-only. [Development account setup](docs/AUTHENTICATION.md).

## Native development and testing

Use .NET SDK 10.0.405 (or global.json-compatible patch), SQL Server LocalDB, Node 24, npm and Python 3. Initialize the security material, then run each owner in a dedicated shell with `tools/Use-AuthenticationEnvironment.ps1`. The native gateway uses HTTPS port 7210. The authenticated Vite preview uses `EDUAPPLY_FRONTEND_HTTPS=1` on port 5174. The owner commands and initial migration procedure are in the [delivery report](docs/STAGE_2_DELIVERY_REPORT.md).

```powershell
dotnet restore EduApply.sln
dotnet build EduApply.sln -c Release
dotnet test EduApply.sln -c Release --no-build
npm --prefix src/frontend ci
npm --prefix src/frontend run typecheck
npm --prefix src/frontend run lint
npm --prefix src/frontend test
npm --prefix src/frontend run build
npm --prefix src/frontend exec -- playwright install chromium
npm --prefix src/frontend run e2e
python tools/verify_documentation.py
```

Set `EDUAPPLY_TEST_SQL_SERVER` to an isolated SQL Server test connection before the backend suite. The absent-upstream readiness check needs free default ports or unreachable test-only upstreams. [Testing environment and exact commands](docs/STAGE_2_DELIVERY_REPORT.md).

## Scoring and ranking

Ranking resolves one of four scoring strategies by the formula key and version. The same calculator serves previews and ranking. Applicant-proposing deferred acceptance uses class-specific scores and capacity. Higher-priority proposals may displace the lowest-priority holder. Execution freezes the approved source and preserves calculations. Publication is a separate operation. Candidates see their own published result. [Strategy contract](docs/architecture/score-strategy.md) · [Ranking contract](docs/architecture/ranking-algorithm.md).

The Stage 2 implementation allocates seats only for the first stage. Enrollment, notifications, later-stage carry-over, production SMTP and a production security and backup rollout remain outside the verified delivery. Stage 1 data is retained. Any source import requires a separately reviewed migration. The equal-score policy is specific to the project.

## Submission documentation

- [Увод](docs/Introduction.md) · [Глава 1](docs/Research.md) · [Глава 2](docs/chapter-2.md)
- [Chapter 2 Word](docs/exports/chapter-2.docx) · [Chapter 2 PDF](docs/exports/chapter-2.pdf) · [Консултация](docs/CONSULTATION_GUIDE_BG.md)
- [Delivery report](docs/STAGE_2_DELIVERY_REPORT.md) · [Requirements traceability](docs/REQUIREMENTS_TRACEABILITY.md) · [QA report](docs/qa/TEST_REPORT.md)
- [Architecture decisions](docs/ARCHITECTURE_DECISIONS.md) · [Stage 1 runbook](docs/Verification.md) · [Implementation progress](docs/IMPLEMENTATION_PROGRESS.md)
