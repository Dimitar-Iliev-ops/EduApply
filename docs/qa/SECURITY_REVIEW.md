# Phase 14 security review

The review covers the repository's implemented controls and regression suites. It is not a production security certification.

| Boundary | Code and verification |
| --- | --- |
| Identity and password handling | ASP.NET Core Identity owns password hashing and password validation. The public registration DTO has no role field and the application only provisions Candidate profiles. Authentication tests cover role injection, pending provisioning, deactivation, logout and the last Administrator guard. |
| Access and refresh | Shared validation enforces RS256, configured issuer/audience, expiry and live session validation. Identity refresh rotation/reuse detection, revoked/invalid tokens and expired access tokens are covered by the SQL HTTP suite. |
| Cookies and CSRF | Browser session routes use Secure, HttpOnly, SameSite Strict cookies, CSRF header validation and fixed-window IP limits. Access tokens stay in memory. Browser workflows exercise real same-origin login; repeated test login activity hit the intended throttle in earlier scenarios. |
| Ownership and workflow | Admission guards Candidate ownership, submitted Commission scope and active review windows. Administrator reporting exposes metadata without attachment bytes or private review comments. Ranking limits candidates to their own published result. Negative HTTP coverage is in the Authentication, Candidate, Commission, Administration and Ranking integration suites. |
| Private service calls | Each service uses its dedicated typed HTTPS client, authentication scope and owned SQL store. Nginx verifies gateway TLS, YARP forwards allowlisted public routes and does not expose internal routes. Native and Compose evidence are recorded separately. |
| Document access | Admission checks size, file signature/type, generated storage identifier, allowed metadata and role/snapshot ownership. Preview responses are no-store and nosniff. Client object URLs are scoped to the viewer and revoked on close/unmount. |
| Request and error handling | Route/controller review covers typed DTOs, request validation, paged filters and ProblemDetails. Database constraints and rowVersion/transactions remain authoritative. Client error labels do not render untrusted server HTML. |
| Dependencies | `dotnet list EduApply.sln package --include-transitive --vulnerable` reported no vulnerable packages from the configured sources. `npm audit` reported zero findings for the installed lockfile. These are point-in-time registry checks. |

## Remaining risks and operational boundaries

- File validation checks formats and size. Production malware scanning, retention and data subject workflows are separate operational requirements.
- Production signing/security material, key rotation, backups, SMTP delivery, and deployment-specific TLS termination need their own operational verification. No secret values were included in QA output.
- Current rate limits are process-local. A multi-instance rollout needs a coordinated throttling policy and verification of trusted proxy configuration.
- Commission scope spans the documented activated-campaign review cohort. Per-commission school assignments are not implemented. FirstStageOnly-v1 rejects subsequent ranking and protects already allocated places.
- Same-origin frontend when served through Nginx/YARP uses no cross-origin cookie flow. The Compose QA project uses loopback host bindings and private owner/database networks. See [infra](../INFRASTRUCTURE.md) and [authentication](../AUTHENTICATION.md).

## API contract checks

Reviewed Identity authentication, account-management and scoped service routes; Admission public catalog, Candidate, application, Commission, administrative configuration, reports and scoped ranking exports; and Ranking previews, run management and own published outcomes. Reads use GET, configured resource edits use PUT, and explicit workflow commands use POST. File upload uses multipart POST. Owners map persistence entities to response contracts. Paged collections validate page bounds and apply endpoint-specific filters and stable ordering. Integration tests assert validation status/code, conflict responses for stale state, role and scope restrictions, and consistent ProblemDetails and correlation IDs. See [service contracts](../SERVICE_CONTRACTS.md) and [test report](TEST_REPORT.md).

Compose HTTPS returned OpenAPI for all three owners through the expected gateway routes (32 Identity paths, 110 Admission paths and 23 Ranking paths). Direct access to a representative internal route through the frontend returned 404. The Integration suite verifies direct internal endpoints independently enforce technical scope and distinguish it from user JWT authorization.
