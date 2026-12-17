# EduApply final stabilization audit

Phase 16 started from the pushed Stage 2 baseline `a3168ec`. The [Stage 2 delivery report](../STAGE_2_DELIVERY_REPORT.md) and [Chapter 2](../chapter-2.md) describe that verified baseline.

## Defect register

| ID | Severity | Reproduction and root cause | Fix and regression coverage |
| --- | --- | --- | --- |
| STAB-01 | Medium | Create a Candidate draft and immediately return to the application list. The still-fresh cached list can omit the draft. | Seed the owned detail with the returned row version and invalidate the user's paged lists. The combined Chromium workflow checks the exact new registration number. |
| STAB-02 | Low | Open an editable Candidate application at `?step=2.5`. The numeric bounds allowed a value with no matching panel. | Default nonintegers to the first step. The combined workflow checks the malformed URL within an active session. |
| STAB-03 | Medium | Submit after the time window closes or attempt another draft for the same campaign. The server refuses the action and the client shows an indistinct conflict. | Recognize the actual server error codes and show Bulgarian deadline and duplicate-specific feedback. Vitest covers both mappings, and SQL integration covers server enforcement. |
| STAB-04 | Medium | Open a fixed, centered confirmation dialog on a short mobile viewport. It can extend outside the viewport. | Bound height and enable vertical scrolling. Chromium checks clipping and focus at 390 × 170. |
| STAB-05 | Medium | Validate Ranking input with a null grade-selector entry. Validation dereferenced entries while checking distinct class identifiers. | Reject null entries with `invalid_grade_tie_configuration` before using them. A Ranking unit test verifies the exact error. |
| STAB-06 | Low | Load Administrator ranking statistics. SQL result rows were loaded separately for totals and occupancy. | Reuse the loaded immutable result rows. Ranking SQL workflows and the Administrator ranking view cover the preserved response. |
| STAB-07 | Medium | Run the backend suite while the native services are healthy. The unavailable-upstream readiness check can receive 200 because it uses the developer's ambient proxy destinations. | Use a test-owned loopback server returning 503. The positive routing test retains its 200 check. The full SQL-backed suite passed without readiness-specific process overrides. |

Seven defects addressed, five Medium and two Low. No confirmed Critical or High defects were found in exercised flows. The audit required no database migration or destructive data change.

## Fresh verification

| Command | Outcome |
| --- | --- |
| `dotnet restore EduApply.sln` and `dotnet build EduApply.sln -c Release --no-restore -v quiet` | Exit 0. Final Release build had zero warnings and errors. |
| `dotnet test EduApply.sln -c Release --no-build --no-restore --logger 'console;verbosity=normal'` with `EDUAPPLY_TEST_SQL_SERVER` set to isolated LocalDB | 162 passed, 0 failed, 0 skipped. Breakdown is 17 Admission, 1 Identity, 65 Ranking and 79 integration. |
| `npm --prefix src/frontend run typecheck`, `run lint`, `test`, `run build` | Exit 0. 25 Vitest/Testing Library tests. Production Vite build succeeded. |
| `npm --prefix src/frontend run e2e` | 10 foundation tests passed. Seven public widths from 375 to 1920 px, access states, keyboard focus and the short viewport dialog passed. |
| `npm --prefix src/frontend audit` and `dotnet list EduApply.sln package --include-transitive --vulnerable` | Neither registry audit reported known vulnerabilities in the installed dependency graph. Production operating controls have separate verification requirements. |
| `docker compose -p eduapply-phase14 config --quiet`; `python tools/verify_phase14_sql.py`; HTTPS Swagger probes | Configuration and metadata checks passed on the isolated stack. Identity, Admission and Ranking had 2, 6 and 2 migrations respectively. Owner networks and runtime restrictions passed. The three development OpenAPI probes returned 200. |
| `docker compose -p eduapply-phase14 up --build -d --wait --wait-timeout 180` | Fresh rebuild and start passed on 2026-12-17 after recovery. All eight long-running services became healthy and all three migration jobs exited 0. Recent logs were inspected for each container. |
| `python tools/verify_phase16_data.py` | Exit 0. Ten read-only checks returned zero violations across profiles and roles, application uniqueness, ordered preferences, exam ranges, class capacity and persisted ranking outcomes. |
| `npm --prefix src/frontend run e2e` with `EDUAPPLY_FRONTEND_E2E_INTEGRATION=1` and `EDUAPPLY_FRONTEND_E2E_COMPOSE=1` | Exit 0. The complete Docker-hosted browser workflow passed in 6.2 minutes. It verified registration, drafts and private preview, return with a comment, correction, resubmission, approval, ranking inspection, publication and the Candidate's assigned first preference. |
| `npm --prefix src/frontend run e2e` with `EDUAPPLY_FRONTEND_HTTPS=1` and `EDUAPPLY_FRONTEND_E2E_CANDIDATE=1` | Exit 0. Three Candidate/browser checks passed in 6.5 minutes, including the live candidate journey with pointer and keyboard ordering, persisted draft, private files and published assignment. |
| `python -u tools/verify_phase14_compose.py` with the Phase 16 browser fixture | Exit 0. All eight containers recovered. A fresh login returned the same registration number, row version, application and review histories, published result and exact attachment bytes. The ten data-integrity checks passed again afterward. |

The initial Compose rebuild failed resolving the NuGet host. A retry built images, but the Windows drive reached zero free bytes during container recreation and Docker returned HTTP 502. A Candidate browser check also hit the full disk when writing screenshots. Temporary diagram tooling was relocated to the D drive. Database volumes were retained. An initial combined browser attempt exhausted the development IP rate limit after a test-only reload. The test now checks the malformed URL without an extra login or refresh.

## Browser and restart procedure

Set `EDUAPPLY_FRONTEND_E2E_INTEGRATION=1` and `EDUAPPLY_FRONTEND_E2E_COMPOSE=1`, then run `npm --prefix src/frontend run e2e`. The fixture uses the existing private Development Administrator configuration and creates a fictional campaign, reviewer and Candidate. It uses real stage windows. The test exercises the same application's return, resubmission, approval and eventual publication. Screenshots are ignored under `.local/phase16/screenshots` and traces are ignored under `.local/phase16/playwright-results`.

After the Compose browser test completes, set `EDUAPPLY_DEMO_TARGET=compose`, `EDUAPPLY_DEMO_KEY=compose-browser-v16` and `EDUAPPLY_RESTART_QA_COMPOSE=1`. Run `python -u tools/verify_phase14_compose.py` to check the exact browser-created application, published result and document across an isolated restart. Browser-test evidence outside Git contains only synthetic accounts and stays in the existing protected fixture directory.

## Ranking performance

`dotnet test tests/EduApply.Ranking.Tests -c Release --no-build --no-restore --filter FullyQualifiedName~RankingLoadInvariantTests --logger 'console;verbosity=detailed'` passed all five tests. The fixed-seed fixture uses 16 classes, six preferences per candidate, repeated score buckets and independent capacity, eligible-preference, no-blocking and repeatability checks. These are engine-only timings.

| Candidates | Recorded preferences | Time | Result |
| ---: | ---: | ---: | --- |
| 100 | 600 | 18.73 ms | 131 proposals, 0 displacements |
| 1,000 | 6,000 | 177.71 ms | 4,915 proposals, 542 displacements |
| 2,000 | 12,000 | 326.39 ms | 10,914 proposals, 730 displacements |
| 5,000 | 30,000 | 0.05 ms | Rejected as `input_limit` |
| 10,000 | 60,000 | 1.44 ms | Rejected as `input_limit` |

The accepted input bound stays at 2,000 approved candidates and 20,000 preferences. The two rejection timings measure validation. The comparator, Strategy mathematics and FirstStageOnly-v1 remain in force.

## Stage 2 submission scope

The supervisor brief asks for a demonstrable Candidate and Commission process, class-specific scoring and ranking, basic administration, public Candidate registration, a Bulgarian Chapter 2, small Git commits, published work and a consultation. The [delivery report](../STAGE_2_DELIVERY_REPORT.md) documents the verified school-demonstration baseline. [Chapter 2](../chapter-2.md) covers architecture, all three database ER models, role UML diagrams, the tested ranking example, tie policy, technology choices and Strategy rationale. Submit links to the delivery branch and its Chapter 2 export. The [consultation guide](../CONSULTATION_GUIDE_BG.md) includes an unsent message draft. A consultation date and formal submission must be confirmed by the student.

Deployment work includes production SMTP, operational backups, certificate/key rotation and document scanning and retention. Later-stage seat carry-over, enrollment and notifications remain outside the approved first-stage implementation. The browser audit captured 140 screenshots across seven widths. It covered representative critical screens and controls. Exhaustive manual coverage of all controls was outside the measured evidence.
