# EduApply

## React frontend foundation

Phase 10 adds the Bulgarian public catalog, account screens and signed-in role dashboards. Use `npm --prefix src/frontend ci` and `npm --prefix src/frontend run dev` for the public entry. For real accounts, use the native HTTPS preview at `https://localhost:5174` and run the existing gateway and services. Setup, route and verification details are in [Frontend guidelines](docs/FRONTEND_GUIDELINES.md).

## Ranking and publication backend

Phase 09 implements [immutable approved snapshots, real class-specific deferred acceptance, versioned runs/statistics/history, atomic publication and own published outcomes](docs/architecture/ranking-algorithm.md). The user-requested project comparator is adopted in ADR-019; it is not an official admission regulation. FirstStageOnly-v1 blocks later stages and further execution after publication to preserve reserved places until enrollment/carry-over exists. Run `./tools/Initialize-RankingSecurity.ps1` with affected hosts stopped, build, then `python -X utf8 -u tools/verify_phase9.py` for real HTTPS/YARP/three-SQL-owner verification; it waits for actual UTC gates and retains synthetic evidence. The SQL-enabled automated suite passes 155 tests. Role React screens/Chapter 2 and unavailable Docker runtime acceptance remain later work.

## Configurable score Strategy engine

Phase 08 implements four distinct Ranking BLL strategies, versioned class-specific configuration and real administrator, own Candidate and saved Commission previews. See the [formulas, exact examples, API contracts and class diagram](docs/architecture/score-strategy.md). Run `./tools/Initialize-ScoringSecurity.ps1` with affected services stopped for an existing setup (base security initialization also invokes it), build, then `python -u tools/verify_phase8.py` for actual trusted HTTPS/YARP/SQL/Ranking verification. It retains synthetic development data. At Phase 08 completion the SQL-enabled suite had 111 passing tests. Invalid older formula maxima are preserved and reported; corrected versions/new campaigns are required for frozen assignments. Ranking execution/persistence/publication, role React screens and final Chapter 2 remain later phases.

## Commission review backend

Phase 07 implements [review queues, saved evidence/private files, claimed approvals/returns, persistent correction feedback, real dashboard counts and internal approved eligibility](docs/COMMISSION_REVIEWS.md). Candidate → return → correction → resubmission → approval is a real API workflow. CommissionMember is required; Administrator has no implicit review override. Run ./tools/Initialize-ReviewSecurity.ps1 on existing private setup, then `python -u tools/verify_phase7.py` after a build; its roughly four-minute native test waits for real review/ranking boundaries and retains synthetic dev data. Role UI, genuine scoring, ranking snapshots/publication and Docker runtime remain later work.

## Candidate application backend

Phase 06 implements the [Candidate application backend](docs/CANDIDATE_APPLICATIONS.md): own profile/drafts, configurable exam/grade results, ordered preferences, protected multipart documents, validation/history and atomic deadline-checked submission/resubmission. Use Development gateway Swagger with a real Candidate bearer token. After building and initializing local security, `python -u tools/verify_phase6.py` migrates owned development databases and verifies actual HTTPS/SQL/file persistence; synthetic data is retained. Commission review integration remains Phase 07 and Candidate React screens remain Phase 11.

## Stage 2 engineering baseline

Stage 2 submission deadline: **December 18, 2026** (Europe/Sofia). Before implementing any phase, read [AGENTS.md](AGENTS.md) and its linked engineering documents. Start with [project requirements](docs/PROJECT_REQUIREMENTS.md), [development plan](docs/DEVELOPMENT_PLAN.md), and [implementation progress](docs/IMPLEMENTATION_PROGRESS.md).

The Stage 2 documents define the target Identity/Admission/Ranking services, YARP gateway, React frontend and three owned SQL Server databases. The Bulgarian Stage 1 and starter documentation below describes the preserved baseline, not completed Stage 2 functionality. Phase 02 adds the service layers, typed contracts and tests while preserving the original MVC application. The runtime support constraint and required upgrade planning are recorded in [ADR-008](docs/ARCHITECTURE_DECISIONS.md#adr-008--runtime-preservation-and-support-conflict).

## Admission configuration backend

Phase 05 adds real administrator campaign/stage/school/program/class/subject/formula APIs and public SQL-backed catalog reads. Formula edits create versions; activated campaign configuration is protected and stage windows use explicit UTC/server time. See [endpoint contracts, rules and ER source](docs/ADMISSION_ADMINISTRATION.md). After a validated build/security setup, `python -u tools/verify_phase5.py` applies owned development migrations and verifies the actual HTTPS gateway flow. It retains synthetic local verification data. Admin React screens and review/scoring/ranking workflows remain later phases; the current frontend still uses its labeled demo alias.

## Identity and infrastructure startup

The database, Compose and gateway foundation is implemented. **The Docker engine is unavailable here**, so image builds, runtime isolation/health and volume restart persistence remain unverified. Local SQL migration and gateway/runtime checks passed; no running container stack is claimed.

Required: a running Linux x64 Docker engine with Compose and enough memory for three SQL Server instances plus APIs. From the repository root:

```powershell
./tools/Initialize-Environment.ps1
./tools/Initialize-Security.ps1
docker compose config --quiet
python tools/verify_compose.py
docker compose up --build --detach
docker compose ps --all
```

The initializer generates ignored local credentials or preserves an existing .env without displaying its values. After successful startup, open https://localhost:8443/ (React/same-origin API), https://localhost:8443/swagger/index.html (Development only), or http://localhost:8081/health/ready. Three one-shot EF jobs initialize IdentityDb, AdmissionDb and RankingDb before their APIs start; runtime APIs receive no migration credential. Five named volumes retain SQL, protected document storage and encrypted Identity keys. Development TLS certificates require deliberate local trust; HTTP frontend redirects to HTTPS. SQL ports are unpublished by default.

See [environment, migrations, URLs, logs, SSMS, safe shutdown and troubleshooting](docs/INFRASTRUCTURE.md). Normal stop/down retains volumes; do not remove volumes for routine restart. Validated project changes are committed and pushed after every phase under the user's standing authorization.

## Native development and regression startup

These native commands preserve the Stage 1 regression host and run the APIs without Compose. The Phase 03 section above is the full infrastructure startup path.

Use SDK **10.0.405**, Node 24 and the existing npm lockfile. A repository-local SDK can be selected in PowerShell with `. ./tools/Use-LocalDotNet.ps1`; otherwise install the version in global.json. The ignored local SDK is not committed.

```powershell
. ./tools/Use-LocalDotNet.ps1
dotnet restore EduApply.sln
dotnet tool restore
dotnet build EduApply.sln --no-restore
dotnet test EduApply.sln --no-build --no-restore
npm --prefix src/frontend ci
npm --prefix src/frontend run build
```

Run each service in a separate terminal with the local launch profile:

```powershell
dotnet run --project src/services/Identity/EduApply.Identity.API --launch-profile local
dotnet run --project src/services/Admission/EduApply.Admission.API --launch-profile local
dotnet run --project src/services/Ranking/EduApply.Ranking.API --launch-profile local
dotnet run --project src/gateway/EduApply.Gateway --launch-profile local
npm --prefix src/frontend run dev
```

Ports: Identity 5211, Admission 5201, Ranking 5203, gateway 5210, React 5173. APIs provide `/health/live`, `/health/ready`, Development `/openapi/v1.json` and Swagger UI. Readiness is 503 without configured/migrated reachable databases; gateway readiness also checks its upstreams. Regular API startup does not migrate; explicit Phase 03 migration jobs do. Demo catalog aliases are preserved. Phase 04 implements registration/provisioning recovery, JWT/refresh/password flows and administrator account management. YARP validates protected access and rejects internal paths; admission workflows and ranking remain later phases. The HTTP demo commands above do not enable browser authentication.

For authenticated native development, first run `./tools/Initialize-Security.ps1`; in separate shells dot-source `tools/Use-AuthenticationEnvironment.ps1 -Service identity` (or admission/ranking/gateway) and run the owner's API with `--no-launch-profile`. HTTPS ports are 7211/7201/7203/7210. `python -u tools/verify_phase4.py` applies owned development migrations and verifies actual TLS/YARP/SQL authentication plus Identity restart/session persistence. It retains synthetic test accounts. Read [API contracts and security operations](docs/AUTHENTICATION.md) for CSRF/cookies, initialization, recovery, password reset and key handling. No password-reset email delivery is claimed without configured SMTP; default is disabled or private native development outbox.

The preserved MVC application still uses its existing LocalDB/User Secrets configuration. With that original fixture available, `python tools/verify_phase2.py` runs actual service/frontend hosts and Stage 1 smoke checks without seed/schema/application writes. See [service contracts](docs/SERVICE_CONTRACTS.md), [architecture](docs/ARCHITECTURE.md) and [progress](docs/IMPLEMENTATION_PROGRESS.md) for boundaries and evidence.

Дипломен проект на Димитър Иванов Илиев: **Система за онлайн кандидатстване и класиране при прием в училище**.

Първоначален обхват: етап 1, срок **16.11.2026**. Приложението е скелет с Identity, многослойна структура и MS SQL Server база. Наличните модули за заявления, желания, проверка, класиране и записване са начални защитени страници.

## React и микросървиси

Добавена е начална структура с три самостоятелни .NET API услуги и React + TypeScript интерфейс във `src/frontend/`. Каталогът показва примерни данни. За стартиране и описание на незавършените модули вижте [началната микросървисна структура](docs/Microservices-starter.md).

## Документация

- [Увод](docs/Introduction.md) — актуалност, обект, предмет, цел и задачи.
- [Глава 1: проучване](docs/Research.md) — три системи, сравнение, предимства, ограничения, избор и източници.
- [Концепция и бележки за скелета](docs/Concept.md).
- [Контролен списък за 16.11](docs/Stage-1-checklist.md).
- [Проверки на първия етап](docs/Verification.md).

## Технологии и структура

.NET 10, ASP.NET Core MVC/Razor, Identity, EF Core Code First и MS SQL Server. SDK версията е зададена в `global.json`. Изисква се SDK 10.0.405 или по-нова корекция от същата feature лента.

```text
src/EduApply.Web       Контролери, изгледи, Identity UI, стартиране
src/EduApply.Services  Услуги и бизнес логика
src/EduApply.Data      Entities, DbContext, конфигурации, миграции, seed
src/EduApply.Models    ViewModels / DTOs
docs/                 Документация за първи етап
tools/                Помощни инструменти за локална разработка
```

## Стартиране с Windows и SQL Server LocalDB

Необходими са .NET 10 SDK и SQL Server Express LocalDB. Наличието на .NET SDK не инсталира SQL Server. Изпълнете от основната папка:

```powershell
dotnet restore EduApply.sln
dotnet tool restore
dotnet build EduApply.sln --no-restore
./tools/Initialize-Development.ps1
dotnet run --no-build --project src/EduApply.Web --launch-profile https
```

Приложението е на https://localhost:7143. Ако сертификатът още не е доверен, използвайте `dotnet dev-certs https --trust` на собствената си машина.

Помощният скрипт създава базата **EduApplyStage1**, прилага `InitialCreate` и зарежда начални данни. При нужда задайте друго свободно име с `-DatabaseName EduApplyStage1Review`. Скриптът пази настройките и отделни случайни пароли в User Secrets на Web проекта. Не променяйте connection string към чужда база.

| Роля | Демо имейл | Ключ на локалната парола |
|---|---|---|
| Кандидат | applicant@eduapply.example | Seed:Passwords:Applicant |
| Комисия | committee@eduapply.example | Seed:Passwords:Committee |
| Администратор | admin@eduapply.example | Seed:Passwords:Administrator |

За да видите паролите **само локално**, изпълнете `dotnet user-secrets list --project src/EduApply.Web`. Не публикувайте изхода. Не използвайте демо акаунтите или тези настройки за реален прием.

## Друг MS SQL Server

Задайте собствения connection string извън репото:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection-string>" --project src/EduApply.Web
```

Миграциите се прилагат чрез `dotnet ef database update --project src/EduApply.Data --startup-project src/EduApply.Web`. За демо seed задайте трите `Seed:Passwords:*` ключа, `Seed:Enabled=true` и изпълнете в Development:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --no-build --project src/EduApply.Web -- --initialize-database
```

При нормално стартиране приложението не променя автоматично схемата. Production отказва демо инициализация. За бъдещо внедряване трябва да се зададат реалните `AllowedHosts`, съхранение на производствени тайни и отделен процес за миграции.

## Проверка

```powershell
dotnet build EduApply.sln --no-restore
dotnet ef migrations has-pending-model-changes --no-build --project src/EduApply.Data --startup-project src/EduApply.Web
```

Функционалните тестове и измерването на покритието на алгоритъма са в следващите етапи. Няма заявени 65% покритие, работещо класиране или публично внедряване за етап 1. Достъпът на консултанта и рецензента е потвърден от собственика на репото.
