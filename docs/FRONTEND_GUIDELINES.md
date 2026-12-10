# EduApply frontend guidelines

Phase 09 [Ranking contracts](architecture/ranking-algorithm.md) are ready for later role screens: readiness with source ID/hash, status/version/rowVersion, persisted paged results, class occupancy/statistics/history and separate publish. Show Failed status/failureCode even when an execute command returns HTTP 200; it is not a successful allocation. Use preserved per-class breakdowns and the adopted project comparator/null policy, never a React allocator. Candidate /api/rankings/me exposes only own published outcomes. Clearly explain FirstStageOnly-v1 and blocked later-stage/rerun actions after publication; no confirmation/enrollment action exists yet. Keep source snapshot/admin evidence inaccessible from Candidate navigation. No React page is implemented in Phase 09.

Phase 08 [score previews](architecture/score-strategy.md) are ready for later role screens. Use server-calculated total, breakdown, humanReadableFormula, issues, pinned formula/strategy/policy versions and observed application revision; never implement scoring in React. Missing optional terms are null/OmittedOptional, not recorded zero. IsEligible covers AcademicInputsOnly, not application approval/allocation. Show current Draft/Returned data separately from submitted/staff frozen revisions. Admin unsaved examples use the actual registry/validator and do not save formula content. Refresh stale application observations; preserve the Bulgarian UI and EduApply branding. No React scoring editor/pages were implemented in Phase 08.

Phase 07 [Commission contracts](COMMISSION_REVIEWS.md) are ready for Phase 12: real scoped queue/filter/sort/page/dashboard, saved submission details/files, claimed review and approval/return with mandatory persistent comments. Retain both application and review rowVersions, show ownership/action flags and refresh on 409. Never display editable unsubmitted candidate corrections as reviewed evidence. Private historical files require the authorized submissionRevision, not public paths. Administrator has no implicit commission access. scorePreviewInputs are metadata/academic inputs until Phase 08 supplies actual breakdowns; no fabricated score/statistics. Candidate own reviews endpoint supplies persistent return feedback.

Phase 06 [Candidate contracts](CANDIDATE_APPLICATIONS.md) define future Phase 11 integration: own profile/live Identity names, application summary plus immutable lastSubmission, full-list preference/result replacement, multipart file + category + rowVersion, structured completeness issues and canSubmitNow/canResubmitNow. Keep the latest rowVersion after every child change; generate a submit requestId once per intent and reuse it for uncertain retries. Display ReturnedForCorrection/UnderReview distinctly in Bulgarian and preserve approval status separately from published ranking outcome. Download private bytes with authenticated requests, never public storage URLs. Current React is still the preserved demo.

Phase 05 adds the operational SQL catalog and administrator configuration contracts in [ADMISSION_ADMINISTRATION.md](ADMISSION_ADMINISTRATION.md). The current demo UI remains on its labeled compatibility alias. Future screens must use public DTOs, configured capacities, rowVersion conflict handling, new formula-version IDs and UTC/Europe-Sofia conversion; they must never treat publication timing as published results or invent remaining-seat counts.

## Identity, language, and quality

Frontend quality is a major acceptance priority. Deliver a professional educational SaaS platform with coherent workflows and careful typography, spacing and feedback. Preserve **EduApply**, author attribution and existing branding. The React demo already uses green/teal accents, neutral green backgrounds and clean white panels in `src/frontend/src/index.css`; the MVC baseline uses teal/navy text in `src/EduApply.Web/wwwroot/css/site.css`. Carry these recognizable cues into shared tokens. Do not apply a new navy/blue identity merely because it was offered as a fallback for projects without branding.

All user-facing screens, form errors, toasts, empty states and accessibility labels are Bulgarian; use `lang="bg"` and Bulgarian locale formatting. Source code, API contracts, technical documentation and commits remain English. Persist dates in UTC and display Europe/Sofia explicitly, including DST. Explain timezone/deadlines where ambiguity matters; never interpret an unqualified local timestamp using the server timezone.

## Required frontend foundation

| Tool | Responsibility |
| --- | --- |
| React + Vite + TypeScript strict | Application and build; explicitly enable strict in application and tooling configurations |
| React Router | Public/authenticated routes, role-specific layouts, meaningful URLs and not-found handling |
| Tailwind CSS + shadcn/ui | Consistent tokens and reusable accessible components adapted to EduApply |
| Lucide React | Consistent icons with accessible text/labels |
| TanStack Query | API-backed server state, caching, invalidation, loading/error handling |
| React Hook Form + Zod | Typed accessible forms, declarative client validation and backend-error mapping |
| dnd-kit | Preference reordering, with keyboard sensors and explicit move-up/move-down alternatives |
| Recharts, where appropriate | Useful real-data charts with text/table alternatives; do not add decorative charts |
| Vitest + React Testing Library | Component/form interaction and state tests |
| Playwright | Role workflows, ownership failures, browser/responsive/keyboard acceptance |

Select compatible supported versions and preserve `package-lock.json`. The baseline only installs React/React DOM plus Vite/TypeScript tooling; the remaining stack and explicit strict settings are planned work. Introduce libraries through functional frontend phases, with reproducible builds and tests. Do not weaken strictness, add pervasive any, or suppress errors to make the migration appear complete.

## Layout and components

- Provide role-specific navigation and dashboard entry points for Candidate, CommissionMember and Administrator, plus public campaigns and authentication. Reflect server permissions without treating route guards as security enforcement.
- Use a consistent responsive shell, page titles, breadcrumbs where useful, readable content width, shared form controls, status badges, dialogs, tables and pagination. Separate pages, reusable components, API contracts, hooks and validation models by responsibility.
- Candidate flows show completion/status, exam results, private documents, reorderable preferences, submission confirmation, return reasons and published outcomes.
- Commission flows support application queues, document inspection, clear review context and approve/return actions with mandatory return comments.
- Administrator flows expose validated configuration, commission-account management, formula editing and distinct ranking execution/publication with history and confirmations.
- Design mobile, tablet and desktop layouts. Keep form labels and primary actions reachable; tables may use a documented horizontal-scroll or card adaptation. Avoid hiding critical data/actions at narrow widths.

## Interaction and accessibility

- Every field has an associated label, helpful instructions and field-level errors linked through accessible descriptions. Summarize submission errors and move focus meaningfully. Preserve entered values on recoverable failures.
- Support keyboard-only use, visible focus, semantic headings/landmarks, accessible names, adequate contrast and non-color status cues. Dialogs trap focus correctly and restore it on close. Dragging cannot be the sole way to reorder preferences.
- Model loading, refreshing, empty, unavailable, validation failure and permission failure as intentional states. Use sensible skeletons/spinners, retry actions and guidance. Avoid success toasts before the server confirms the action.
- Confirm consequential operations such as submission, review decisions, destructive configuration changes and ranking publication. Clearly distinguish execution from publication. Disable duplicate submissions while pending and handle concurrency conflicts with a refresh/review path.
- Toasts supplement inline feedback; essential errors and review comments remain visible. Use purposeful transitions and respect reduced-motion preferences.
- Data tables have meaningful column headings, status, filtering/sorting/pagination when needed, clear row actions and accessible controls. Sorting in the UI must not imply a different authoritative ranking order.

## Real data and integration

Use the gateway-backed typed API client. Centralize ProblemDetails parsing, authentication expiry handling, cancellation and safe refresh behavior. Follow [the Phase 04 session protocol](AUTHENTICATION.md): memory-only access tokens, server-managed Secure HttpOnly refresh cookies, CSRF headers, HTTPS same-origin requests and single-flight refresh across tabs. Never store either token in localStorage. Refresh/logout require an anonymous CSRF token; change-password requires a token fetched with the current access identity. Client validation improves feedback; backend validation remains authoritative.

Dashboard statistics must come from authorized real APIs with clear scope and empty/error states. Do not hardcode counts, fabricate testimonials, expose decorative nonfunctional buttons, or present starter demo data as operational admissions. Keep existing examples clearly labeled until real endpoints replace them. Add a visible action only when its required behavior and failure handling are implemented.

Check responsive layouts at representative widths such as 360, 768 and 1440 pixels; these are test samples, not the only supported dimensions. Verify zoom, Cyrillic text wrapping, keyboard actions and screen-reader labels in role flows. Record screenshots/observations and automated evidence as appropriate in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md). See [TESTING_GUIDELINES.md](TESTING_GUIDELINES.md) for acceptance expectations.
