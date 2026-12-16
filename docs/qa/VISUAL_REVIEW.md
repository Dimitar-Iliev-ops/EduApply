# Phase 14 visual review

The final QA browser run captured 72 screenshots at 375, 768, 1024 and 1440 px. Evidence images stay in ignored `.local/phase14/screenshots` and use fictional accounts. The smoke checks compare page width to viewport width and confirm that rendered chart SVGs fit their containers. Tables preserve an internal horizontal scroll region on smaller screens.

Playwright traces and visual artifacts are ignored. Traces may contain synthetic credentials, sessions and uploaded evidence, so keep them in the local workspace.

| Surface | Evidence prefix |
| --- | --- |
| Public home, login and registration | public-home, login, registration |
| Candidate dashboard, draft, preference editor, saved submission and outcomes | candidate-dashboard, candidate-wizard, candidate-preferences, candidate-submitted, candidate-results |
| Commission dashboard, queue, evidence and document view | commission-dashboard, commission-queue, commission-review, commission-document |
| Administrator dashboard, management forms, formula builder, ranking configuration, history and results | admin-dashboard, admin-management, admin-formula, ranking-setup, ranking-history, ranking-published |

Phase 14 clips inactive skip links while preserving their keyboard focus state, gives Administrator drawer links a 44 px minimum target, and keeps transient chart resizing inside the chart region. The chart module is loaded only when visualization is rendered. Bars use their final drawn size without initial animation, improving reduced-motion behavior and repeatable screenshot inspection.

The ranking audit uncovered raw English event values in the execution journal. The journal now uses the same Bulgarian status badges as ranking history and marks its displayed timestamps as times. The role browser workflow asserts the localized publication entry.

Keyboard regression coverage includes focus trap, Escape, focus return, explicit preference move buttons and keyboard dnd-kit sorting in the Candidate and correction flows. Visual artifacts are not a formal accessibility conformance report. See [test report](TEST_REPORT.md) for the actual execution record.

Sample contrast calculated from the shared CSS tokens was 13.46:1 for body text, 6.24:1 for muted text, 7.22:1 for primary buttons, 5.11:1 for the focus outline on white and 7.45:1 for errors on white. Forms retain semantic labels and headings. The existing reduced-motion rule suppresses transitions and scrolling effects, while dashboard charts also omit their initial animation.
