# Phase 14 integration and QA report

Run on 2026-12-15 and 2026-12-16 on Windows, with LocalDB for the .NET integration suite and Linux containers under Docker Desktop for infrastructure verification. [Security review](SECURITY_REVIEW.md), [visual review](VISUAL_REVIEW.md) and [traceability](../REQUIREMENTS_TRACEABILITY.md) provide the supporting audit.

| Command/check | Outcome |
| --- | --- |
| `. ./tools/Use-LocalDotNet.ps1`, `dotnet restore EduApply.sln` | Exit 0 using SDK 10.0.405. |
| `dotnet build EduApply.sln -c Release --no-restore -v quiet` | Exit 0. Zero warnings and errors. |
| `dotnet test EduApply.sln -c Release --no-build --no-restore --filter 'FullyQualifiedName!~AllHostsStartAndDistinguishLivenessFromReadiness' --logger 'console;verbosity=normal'` | Exit 0 on isolated rerun. 156 passed, 0 failed, 0 skipped (60 Ranking, 17 Admission, 1 Identity, 78 integration). An earlier run had 55 integration failures during LocalDB connection timeouts. `EDUAPPLY_TEST_SQL_SERVER` used Windows-integrated LocalDB with a 10-second connection timeout and disposable test databases. |
| `dotnet test tests/EduApply.Integration.Tests -c Release --no-build --no-restore --filter FullyQualifiedName~AllHostsStartAndDistinguishLivenessFromReadiness -v quiet` | Exit 0. One additional test passed with no live native upstreams. Total backend result across both successful runs is 157 passed. |
| `npm --prefix src/frontend ci --no-fund --no-audit` | Exit 0 after stopping the workspace Vite process that held a Windows native dependency open. Installed 361 locked packages. |
| `npm --prefix src/frontend run typecheck`, `npm --prefix src/frontend run lint`, `npm --prefix src/frontend test`, `npm --prefix src/frontend run build` | Exit 0 for each, including after the ranking journal localization. 24 tests across seven Vitest files. Vite reported 49.27 seconds for the initial build during concurrent QA and 1.21 seconds for the final build. |
| `npm --prefix src/frontend run e2e` | Exit 0. Six foundation Chromium tests covering four viewport widths, access/404 states and modal keyboard focus passed. |
| `npm --prefix src/frontend run e2e` with `EDUAPPLY_FRONTEND_HTTPS=1` and `EDUAPPLY_FRONTEND_E2E_INTEGRATION=1` | Exit 0. The complete three-role HTTPS browser workflow passed again in 4.9 minutes after journal localization. The Administrator configured the campaign and formula, the Candidate registered and submitted, the Commission member inspected the decoded private document and approved, the Administrator executed and published, and the Candidate saw the assigned first preference with a score of 91. |
| `npm --prefix src/frontend run e2e -- --grep 'commission returns'` with `EDUAPPLY_FRONTEND_HTTPS=1` and `EDUAPPLY_FRONTEND_E2E_COMMISSION=1` | Exit 0. One real browser workflow passed in 2.4 minutes using the built frontend. It exercised submission, a stale claim, mandatory return comments, Candidate correction and resubmission, Commission approval and retained history. |
| `npm audit` in src/frontend and `dotnet list EduApply.sln package --include-transitive --vulnerable` | npm reported zero vulnerabilities. NuGet reported no known vulnerable packages from its configured sources. |
| `docker compose -p eduapply-phase14 config --quiet` | Passed. |
| `docker compose -p eduapply-phase14 -f docker-compose.yml -f docker-compose.production.yml config --quiet` and the corresponding `docker-compose.ssms.yml` override check | Both passed. The Production syntax check supplied `MSSQL_PRODUCTION_PID=Standard` without starting containers. The expected missing-edition error occurred before supplying the value. |
| `docker compose -p eduapply-phase14 up --build -d` | First reachable engine attempt exposed a missing SQL image digest. Registry-resolved pins restored image pulls without changing .NET versions. A retry exposed an occupied default frontend HTTP port. The isolated project was built and started with FRONTEND_PORT=8470 and HTTPS on 8443. |
| `docker compose -p eduapply-phase14 up -d --wait --wait-timeout 180` | Exit 0 after starting the failed Docker Desktop engine again. Eight long-running containers healthy and all three migration jobs exited 0. The isolated project's existing volumes were retained. |
| `docker compose -p eduapply-phase14 up -d --no-deps --build --wait --wait-timeout 120 frontend` and the trusted HTTPS `/health` probe | Exit 0 after the final localization change. The rebuilt frontend reported healthy. All eight project services were healthy afterward. |
| `python tools/verify_phase14_sql.py` | Exit 0 on rerun. Identity has 11 tables, 9 restricted FKs, 4 unique secondary indexes and 2 migrations. Admission has 19, 23, 26 and 6. Ranking has 8, 8, 6 and 2. Every user table has a PK. Admission has 10 native rowversion columns, Ranking 1. Stored scores are Admission `decimal(10,4)` and Ranking `decimal(18,4)`. The check verified owner-only SQL networks and confirmed that runtime principals cannot create tables or write EF migration history. |
| `python -u tools/seed_phase14_demo.py` with the opt-in Compose target and fixture key `compose-v4` | Exit 0. Two stages, three strategies, seven Candidate profiles, four approved applications, three assignments and one unassigned approved application. A second run with the same key confirmed the previously published run without changes. |
| `python -u tools/verify_phase14_compose.py` with `EDUAPPLY_DEMO_TARGET=compose`, `EDUAPPLY_DEMO_KEY=compose-v4` and `EDUAPPLY_RESTART_QA_COMPOSE=1` | Exit 0. All eight project services restarted and readiness returned. A fresh Candidate login recovered the same application row version and registration, own published result and exact attachment SHA-256. Anonymous attachment access returned 401 and the public internal-route probe returned 404. |
| `dotnet test tests/EduApply.Ranking.Tests -c Release --no-restore --filter FullyQualifiedName~RankingLoadInvariantTests --logger 'console;verbosity=detailed'` | 1 passed. A warmed engine run used 1,200 candidates, 16 classes and 7,200 preferences. The measured engine-only execution took 99.47 ms and made 6,122 proposals and 601 displacements. The test also checks deterministic permutations, uniqueness, class capacities and absence of blocking preferences. This is a local synthetic measurement, excluding SQL, HTTPS and browser time. |

## Development demonstration

The opt-in `tools/seed_phase14_demo.py` invokes only Development HTTPS APIs on the fixed local native or Compose endpoint. It requires the caller to supply an administrator account file in ignored private configuration. Run with `EDUAPPLY_DEMO_ENABLE=1`, an optional `EDUAPPLY_DEMO_KEY`, and `EDUAPPLY_DEMO_TARGET=native` or `compose`. Child accounts receive random credentials that stay under protected ignored storage. It never runs as part of production startup. A completed key reports its existing run on repeat. An interrupted key requires explicit review rather than silently creating a second graph.

For Compose, start the `eduapply-phase14` project and supply `EDUAPPLY_DEMO_ADMIN_FILE` as a path to an ignored JSON file containing `email` and `password` for its development Administrator. Run `python -u tools/seed_phase14_demo.py`. With the same target and key, set `EDUAPPLY_RESTART_QA_COMPOSE=1` and run `python -u tools/verify_phase14_compose.py` to perform the controlled restart of that project. The scripts use the fixture TLS material installed by the existing [infrastructure setup](../INFRASTRUCTURE.md).

The fixture specifies two stages, three strategies, two schools and programs, three different class capacities and seven fictional candidates. Its approved cohort exercises overlapping preferences, ties and displacement. It separately retains Draft, Submitted and ReturnedForCorrection records. The second stage intentionally cannot allocate seats under FirstStageOnly-v1.

After the restart, the Administrator API returned seven proposals, two displacements and stored score breakdowns from all three configured strategies for the published demo run.

## Browser checks

Start the native HTTPS services and gateway as described in [authentication](../AUTHENTICATION.md). Build the frontend before running the live `EDUAPPLY_FRONTEND_E2E_INTEGRATION=1` or `EDUAPPLY_FRONTEND_E2E_COMMISSION=1` profile with `EDUAPPLY_FRONTEND_HTTPS=1`. These profiles run the production build through Vite preview and use real server time rather than changing deadlines. The foundation suite uses the dev server and isolates UI fixtures.

## Runtime verification boundaries

The isolated Compose project uses its own volumes. No existing database volumes were removed. Container evidence, LocalDB test evidence and browser artifacts are distinct. Phase 15 academic delivery is outside this phase.

Earlier Playwright runs hit machine or dev-server timeouts. A trace from the production preview also caught a race between following the Commission queue link and setting the campaign filter on the dashboard while the queue was loading. The test now waits for the queue search field before using its filters. An early demo attempt reached the server after its synthetic submission window ended and received HTTP 409. The fixture now gives preparation and submission more time. Real application deadlines remain enforced.

## Frontend bundle measurement

The ranking route chunk decreased from 438.49 kB raw / 124.87 kB gzip to 22.32 kB raw / 6.69 kB gzip in the final build. The 416.65 kB raw / 118.74 kB gzip shared chart chunk now loads when the chart renders. The build figures describe emitted files. Browser load timing was not benchmarked.

## Query review

Administrator application and audit lists use paged owner queries with bounded filters. Ranking run and result pages apply storage-side filters and stable ordering, and load score/candidate details for the requested result page in sets. Candidate ranking history still performs related reads per published run. Ranking statistics read the full result set, and publication intentionally replays the immutable input. These paths can be profiled with a multi-campaign SQL workload. The synthetic allocation timing measures the engine only and provides no SQL latency evidence.
