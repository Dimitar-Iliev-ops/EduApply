# Candidate portal

Phase 11 connects the React frontend to the existing owner APIs through the same-origin HTTPS gateway. Runtime acceptance and exact commands are recorded in [progress](IMPLEMENTATION_PROGRESS.md). Candidate contracts remain authoritative in [CANDIDATE_APPLICATIONS.md](CANDIDATE_APPLICATIONS.md), [AUTHENTICATION.md](AUTHENTICATION.md) and [ranking](architecture/ranking-algorithm.md).

## Pages and contracts

| Route | Behavior and source |
| --- | --- |
| `/` | Actual current campaign deadlines, process guidance and FAQ; Admission public catalog |
| `/campaigns`, `/campaigns/:id` | Searchable paged campaigns, actual stage dates, capacities, formula descriptions and application entry |
| `/programs` | Schools and programs; search and campaign/school filters; complete paged catalog retrieval |
| `/login`, `/register` | Identity authentication, Candidate-only public registration, role redirects and safe return paths |
| `/forgot-password`, `/reset-password` | CSRF-protected recovery request and manually entered reset code; conditional delivery wording, no delivery assertion |
| `/forbidden`, `/unauthorized` | Explicit role-denial page |
| `/candidate`, `/candidate/dashboard` | Personalized dashboard, owned totals, latest progress/history/comments and published outcome |
| `/candidate/profile` | Identity name/contact display; own date of birth, city and address editing |
| `/candidate/applications` | Owned paged history and campaign-based draft creation |
| `/candidate/applications/:id` | Status, immutable registration number, saved/submitted evidence, private documents, reviews and timeline |
| `/candidate/applications/:id/edit` | Five persisted steps, selected through `?step=0` to `?step=4` |
| `/candidate/results` | Only own published outcomes, assignment/preference, preserved scores and formula breakdown |

## Persistence and validation

The wizard saves profile, education details, complete exam-result list, private files and complete ordered preference list through their actual APIs. Every application mutation replaces the cached root rowVersion and invalidates dependent validation, score and history observations. Official scores always come from Admission or preserved Ranking calculations. Missing scores remain absent; zero is a valid explicit result. Input accepts comma or point and at most four decimal places within each configured subject range.

Each save has pending, error and confirmed-success feedback. Dirty forms warn on link navigation and browser unload. Browser Back/Forward is not intercepted by the BrowserRouter; save before using browser history. No private form values or tokens are persisted in localStorage/sessionStorage. Backend drafts survive reload. A conflict leaves the local entry visible with an error; reload and reconcile rather than silently overwrite another revision.

Submission uses server completeness and window flags, a confirmation dialog and a stable UUID per rowVersion/intent for uncertain retries. No authenticated write is automatically replayed. Server responses determine success and lock the submitted evidence. Returned corrections retain the previous submission/reviews and allow editing only during the explicit correction window. Date/time labels use Europe/Sofia; storage and server gates remain UTC. Public window observations and submission validation are periodically refreshed; the backend always makes the final time/ownership decision.

## Preferences and private files

The class workspace uses public campaign configuration, school/program/search filters and two panes, stacked on mobile. dnd-kit pointer/keyboard sorting and explicit up/down/remove controls update local order; one explicit atomic save persists it. Duplicate selection and more than 100 choices are blocked by UI and server. Real per-class score breakdowns are shown for the saved version, never for unsaved order.

Files support drag/drop and native selection, education/supporting categories, matching PDF/PNG/JPEG selection, 5 MiB limit and ten-document limit. The server independently checks bytes, ownership and current revision. Preview fetches authorized bytes and creates a short-lived object URL, aborted/revoked on close or unmount. Images display inline; PDFs use a sandboxed frame with an authorized download alternative for browsers that restrict embedded viewers. There are no public storage URLs. Response GUID validation accepts .NET/SQL GUIDs, including SQL sequential values whose variant does not meet RFC UUID constraints.

## Historical display limits

Owned archived applications and published snapshots remain readable even when the public catalog no longer exposes the campaign. Saved class names, IDs, personal submission evidence and calculation snapshots are retained. The existing Ranking outcome does not freeze school/campaign/stage display names. The portal resolves these from the active public catalog when available and uses explicit IDs/unavailable text otherwise; it never invents historical labels. Adding immutable display metadata is a future additive service-contract change.

FirstStageOnly-v1 remains enforced by Ranking. The portal offers no unimplemented enrollment or later-stage ranking action. Commission/Administrator workflows remain Phases 12/13; this phase does not change their backend authorization or implement their screens.

## Reproducible checks

Use `npm --prefix src/frontend run typecheck`, `run lint`, `run build` and `test`. Foundation browser checks use `run e2e`. For the complete real Candidate scenario, first run the existing configured native HTTPS services and owning SQL databases, then set `EDUAPPLY_FRONTEND_HTTPS=1` and `EDUAPPLY_FRONTEND_E2E_CANDIDATE=1` and run `npm --prefix src/frontend run e2e`. The scenario consumes the ignored synthetic administrator fixture for setup, creates synthetic campaign/staff accounts via authorized APIs, and performs Candidate registration and all application edits in the browser. Review/ranking/publication are setup actions through real staff APIs. It waits for real UTC stage windows without overriding the production clock. Preserve Identity rate limits; allow a fresh minute between repeated full runs. Private/generated artifacts stay under ignored `.local`.
