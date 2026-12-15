# Administrator portal

Phase 13 adds a Bulgarian Administrator workspace inside the existing secure shell. The gateway forwards administrator requests to the owning service and the services independently enforce the role. The browser uses subject-scoped queries and existing session expiry handling.

## Routes and data ownership

| Route | Owner and behavior |
| --- | --- |
| `/admin` | Admission candidate/profile counts, application status counts, first submission trend in UTC, active campaign places, and audit activity. Ranking supplies latest execution, publication and occupancy. |
| `/admin/campaigns`, `/admin/stages` | Admission configuration with dedicated list, detail, creation and edit routes. Campaign detail includes actual stage/application counts and a schedule. Activation and archive require confirmation. |
| `/admin/schools`, `/admin/programs`, `/admin/classes`, `/admin/subjects` | Admission configuration with server pagination and existing version/lock rules. Program specialty and study profile are program fields. Class details include scoped ranking occupancy when available. |
| `/admin/formulas` | Structured editor, configured strategy catalog, decimal terms, order, options, real previews and immutable version creation. An edit navigates to the new version without moving old class assignments. |
| `/admin/users`, `/admin/commissions` | Identity list, role and activity filters, detail, creation of CommissionMember accounts and confirmed account lifecycle changes. |
| `/admin/applications` | Admission application overview with server filters and saved submitted preferences, document categories and status history. Published outcome is fetched from Ranking. |
| `/admin/rankings` | Ranking readiness and execution with a stable request ID for a validated configuration, existing tie policy and FirstStageOnly-v1. |
| `/admin/rankings/history`, `/admin/rankings/results`, `/admin/rankings/:id` | Ranking run history, saved input breakdown, class and preference distributions, server-filtered results and separate publication confirmation. |
| `/admin/audit`, `/admin/profile` | Paginated Admission audit log and read-only current Identity profile. Ranking run events are shown on their individual run. |

## Additive API contracts

Admission exposes the protected `/api/admin/reports` surface through the existing YARP trust boundary. `GET /dashboard` returns candidate profile counts, status totals, capacity in active campaigns, 30 days of first submissions by UTC day and campaign stage/application counts. `GET /applications` accepts page, pageSize, campaignId, stageId, status, search, descending and up to 100 repeated applicationIds. Draft names are omitted because no submitted evidence exists. `GET /applications/{id}` returns the same safe summary, ordered preferences, document categories and status transitions. It does not expose Candidate contacts, unsubmitted edits, document bytes/paths or private Commission comments. The Administrator role does not obtain Commission decision rights. Ranking pages join names for the current result page through the authorized Admission list and use preserved ranking data for score/assignment facts.

`GET /audit` reads the Admission audit store with paging, operation, search and descending filters. The dashboard uses the administrativeOnly flag to focus the recent activity on configuration changes. It returns the actor, operation, resource, time and eligible supplied field names. It does not return raw audit JSON, supplied values or security secrets. Identity's account list accepts an optional canonical role filter. Ranking result lists accept up to 200 repeated classIds within one run. School and program selections narrow the class IDs in the Administrator UI, while Ranking still applies the filters in SQL before paging. Class labels and score calculations stored in the historical run are never rewritten on display.

## Editing and verification boundaries

The stage editor converts Europe/Sofia wall time to UTC and rejects missing or repeated DST times. Controls preserve an unchanged stored timestamp, including its seconds. Campaign/stage/class locks, conflict detection and score validation remain authoritative on the backend. Formula example values are separate from save payloads. Formula status changes preserve definition contents. Publication remains an explicit operation and the service replays the preserved input before committing.

Administrator application history uses status transitions instead of private Commission notes. Reviewers and run/audit actors may appear by account ID. The audit route covers Admission, with Ranking execution events available in each run. Historical school/program metadata comes from locked Admission class configuration. The portal does not implement a cross-service audit feed or document export. See [progress](IMPLEMENTATION_PROGRESS.md) for executed verification.
