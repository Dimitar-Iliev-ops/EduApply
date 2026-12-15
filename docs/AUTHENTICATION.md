# Identity API, security and operations

## Phase 09 ranking snapshot permission and publication privacy

Ranking → Admission now uses the separate **admission.ranking.snapshot** credential through the named Snapshots typed client; it does not expand the existing eligibility or score-preview credentials. API/BLL both enforce scope; JWTs/other service credentials cannot export source snapshots. Run Initialize-RankingSecurity.ps1 with affected hosts stopped on existing local setup; base initialization invokes it too. Matching material/ACLs and prior signing/session/provisioning/review/scoring keys are preserved, custom/partial client configuration is rejected, and no secret values are printed/committed. Native helpers map Snapshots to Admission TLS 7201.

All public Ranking management requires live Administrator. Candidate is limited to authenticated-subject-owned Published outcomes; CommissionMember/Administrator have no Candidate override, and Candidates cannot inspect run snapshots/other results or publish. Source payloads omit personal contact/security/document content. Publication is separately audited, no-store and atomic after rowVersion/time/replay checks; no public list is added. [Actual ranking contract](architecture/ranking-algorithm.md) and progress record verification and remaining deployment gates.

## Phase 08 score preview credential

Admission → Ranking now uses a **separate** ranking.scores.preview service credential for private calculation, formula validation and strategy descriptors. Ranking stores its hash/scope; Admission stores its caller token and public Ranking TLS pin. This is independent of Ranking → Admission admission.eligibility.read. User JWTs cannot call private score endpoints. Gateway public preview paths require the actual Candidate owner/CommissionMember scope/Administrator role; Administrator does not inherit staff access. API/BLL both enforce permissions; responses are no-store.

For an existing local setup, stop affected hosts and run `./tools/Initialize-ScoringSecurity.ps1`; Initialize-Security.ps1 invokes both review/scoring extensions on fresh/current setups. It preserves matching material/ACLs and rejects custom/partial client configuration without overwriting it. No existing signing/session/provisioning credential is reused, displayed or committed. Use-AuthenticationEnvironment.ps1 and native verification map Admission's new client to Ranking TLS port 7203. Details: [score contracts](architecture/score-strategy.md); production provisioning/rotation remains deliberate operations work.

Phase 07 extension: CommissionMember-only reviewer routes and explicit Administrator denial use the existing live-session protocol. Dedicated Ranking → Admission admission.eligibility.read is a separate opaque credential configured by Initialize-ReviewSecurity.ps1 (also invoked by the base initializer), distinct from Identity provisioning. No browser JWT can call the internal eligibility route; public /internal remains blocked. [COMMISSION_REVIEWS.md](COMMISSION_REVIEWS.md) fixes scope/claims/evidence behavior. Identity lookup already includes basic names/email/optional phone in Phase 06; those fields are not security stamps/credentials.

Implemented in Phase 04, 2026-12-10. This guide describes the delivered APIs, not a finished React account UI. See [progress and exact verification](IMPLEMENTATION_PROGRESS.md) and [ADR-014](ARCHITECTURE_DECISIONS.md#adr-014--identity-sessions-provisioning-and-transport-security).

## Public API contracts

The gateway supports `/api/auth` and equivalent `/api/v1/identity` routes. Sensitive actions require HTTPS. All auth POSTs require the antiforgery cookie plus `X-CSRF-TOKEN`; access authentication uses the Authorization bearer header only. Responses containing account/token information are not cacheable.

| Method and path | Request | Successful response / permission |
| --- | --- | --- |
| GET /api/auth/csrf | None | 200 `{ requestToken }` plus Secure HttpOnly antiforgery cookie |
| POST /api/auth/register | firstName, lastName, email, password, confirmPassword; optional phoneNumber | 201 `{ userId, status: "completed" }`; Candidate only, Admission profile confirmed |
| POST /api/auth/login | email, password | 200 `{ accessToken, expiresUtc, user }` and refresh cookie |
| POST /api/auth/refresh | No body; refresh cookie | 200 access response and replacement refresh cookie |
| POST /api/auth/logout | No body; refresh cookie | 204; revoke session family and delete cookie; idempotent |
| GET /api/auth/me | Bearer access token | 200 safe UserResponse |
| POST /api/auth/change-password | currentPassword, newPassword, confirmPassword; bearer | 204; all account sessions invalidated, cookie deleted |
| POST /api/auth/forgot-password | email | Generic 202; delivery is conditional on configuration |
| POST /api/auth/reset-password | email, token, newPassword, confirmPassword | 204; token consumed, all sessions invalidated |

Names are nonblank, maximum 70 characters each. Email is required, maximum 254; optional phone is validated and bounded to 30. Password length is 12–128 with uppercase, lowercase, digit and non-alphanumeric requirements. Confirmation must match. Unknown Identity request fields are rejected, including public role assignments. Five failed password attempts lock the account for 15 minutes. Unknown, inactive or locked logins return generic 401 errors. Identity uses its built-in salted password hasher; no plaintext passwords are stored.

UserResponse contains only id, email, firstName, lastName, phoneNumber, isActive, registrationCompleted and roles. It never contains security/concurrency stamps, password hashes, refresh tokens or audit internals. Clients translate stable error codes/validation fields into Bulgarian; API contracts remain English.

| Error | Meaning |
| --- | --- |
| 400 | Validation, unknown field, invalid CSRF/reset, or HTTPS required |
| 401 | Invalid/expired/revoked access or refresh session, or invalid login |
| 403 | Authenticated caller lacks the required role/scope |
| 404 | Unknown account; internal paths are never forwarded by the gateway |
| 409 | Duplicate email, conflicting provisioning data, candidate privilege conversion, or last-administrator protection |
| 429 | Rate limit; Retry-After: 60 |
| 503 registration_pending | Identity account exists, required Admission profile is not confirmed; no successful registration or authenticated session yet |

Errors use ProblemDetails/ValidationProblemDetails. Backend/BLL validation is authoritative. Do not retry every write automatically.

## Browser session protocol

1. Over the same HTTPS origin, GET `/api/auth/csrf` with cookies enabled; retain its requestToken in memory and send it as `X-CSRF-TOKEN` for auth POSTs.
2. Login/register without a bearer header. A successful login returns a five-minute RS256 access JWT; hold it in memory. The server alone sets `__Host-EduApply.Refresh`: Secure, HttpOnly, SameSite=Strict, Path=/, absolute expiry seven days from login, no Domain.
3. Refresh/logout anonymously with cookies and an anonymous antiforgery token. Do not attach stale access headers. Before an authenticated change-password POST, obtain a fresh CSRF token with the current access header; antiforgery tokens are bound to the current identity. After logout/password changes obtain a new anonymous CSRF token.
4. Serialize refresh operations across the application/tabs. There is deliberately no reuse grace window: two concurrent uses of one refresh token yield one rotation, then reuse revokes the whole family, including the winning access token. Reauthenticate after reuse/401; do not loop refresh requests.
5. Never put access/refresh/reset tokens in localStorage, URLs, analytics, console logs or screenshots. Refresh cookies do not authenticate ordinary APIs. Admin mutations use only bearer authentication, so they do not depend on cookie authentication or its CSRF credentials.

There is no permissive cross-origin CORS policy. Use same-origin requests. The HTTP Vite entry supports public catalog development and regression. Phase 10 integrates the authenticated HTTPS frontend on native port 5174. The client places a fresh anonymous CSRF request and the associated auth POST under one origin-wide Web Lock. In-tab 401 refreshes share a single flight. Cross-tab login/logout sends a session invalidation signal via BroadcastChannel without credentials. Refresh happens before known expiry or on a protected read 401. Only a read may retry once; role denial never triggers refresh. Abort signals remain attached to gateway requests, and private cache entries are dropped on session invalidation. Compose frontend serves HTTPS on 8443; its HTTP port redirects except for health. Development certificates are self-signed: trust the specific public certificate deliberately for browser development, never disable verification globally.

## Registration consistency and ownership

Identity stores ApplicationUser/ApplicationRole/UserRole, basic UserProfile, hashed RefreshToken and AuthenticationAuditLog. Admission alone owns CandidateAdmissionProfile (unique IdentitySubjectId). Identity UserProfile is basic account information, not an admission profile.

A registration transaction serializes normalized email, creates the user, assigns Candidate and records pending provisioning. A typed, scoped HTTPS PUT provisions Admission by immutable subject. Only a confirmed matching response sets RegistrationCompleted and returns 201. Failure returns 503; persisted pending state survives restart. Retrying registration with the same correct password or login can complete it. Completed duplicate accounts return 409. A hosted worker checks pending profiles every 30 seconds in batches of 20 and retries idempotently; outages stay pending. No distributed transaction or messaging is used. Recovery never reactivates a deactivated account.

Admission uses a SQL transaction/application lock and unique subject index. Concurrent identical requests return the original profile; different name data returns 409. Profile edits are a later Candidate workflow, not an overloaded provisioning operation.

## JWT, refresh and internal authorization

Access JWTs contain sub, role, sv (account authorization version), sid (session family) and jti. Every API and the gateway validate RS256 signature, issuer, audience, required expiry/lifetime, with 15-second clock skew. Identity alone receives the private PKCS8 signing key; recipients receive only the SPKI public key. Configure Authentication:Issuer/Audience/PublicKeyBase64 and Identity-only Signing:PrivateKeyBase64 through private environment configuration.

Refresh values contain 64 cryptographically random bytes; only SHA-256 hashes are persisted with unique indexes. Rotation and logout use per-user SQL application locks. Revoked-token reuse commits family revocation before returning 401. Password/status/role changes increment AuthVersion and revoke all sessions. Identity checks live account/version/session state locally; other services/gateway use a typed authenticated HTTPS session-status backchannel on every validated JWT. It has no cache: deactivation/logout takes immediate effect and Identity unavailability fails closed. This adds latency and Identity availability coupling; measure before introducing a bounded, explicitly documented cache.

| Internal endpoint | Caller / required scope |
| --- | --- |
| PUT Admission /internal/v1/candidate-profiles/{subjectId} | Identity; admission.profiles.provision |
| GET Identity /internal/v1/session-status/{subjectId}/{version}/{sessionId} | Gateway, Admission, Ranking; identity.sessions.read |
| GET Identity /internal/v1/identities/{subjectId} | Admission; identity.users.lookup; subject/active/roles and necessary basic names/email/optional phone |

Internal opaque credentials use separate random 256-bit values per caller/recipient. Recipients retain only SHA-256 hashes in InternalAuthentication:Credentials (ClientId, Sha256, Scopes); clients use InternalApis:{name}:BearerToken. These are service credentials, never business roles or browser credentials. Each recipient's configured list is its audience boundary. Static scoped credentials were selected for this bounded three-service project; rotate deliberately, deploy replacement configuration to both sides, and revoke old hashes. They are not an OAuth/OIDC issuer or automatic renewable credential service.

HTTPS clients disable redirects, cookies and environment proxies, redact Authorization, propagate cancellation/correlation and have bounded timeouts without automatic write retries. Development self-signed certificates use per-owner SHA-256 pins plus hostname/date checks; normal trusted certificate validation is also accepted. No accept-any-certificate callback exists. Public `/internal` is blocked independently at Nginx/YARP; direct internal endpoints still require the correct scoped credential.

## Administrator management and initialization

All account operations require Administrator at both API and BLL boundaries:

| Method and path | Request / response |
| --- | --- |
| GET /api/admin/users | page (default 1), pageSize (1–100, default 20), search (email substring, max 254), active (optional bool), role (optional canonical role); `{ items, total, page, pageSize }` |
| GET /api/admin/users/{id} | Safe UserResponse |
| POST /api/admin/users/commission | firstName, lastName, email, password; 201 safe CommissionMember account |
| PUT /api/admin/users/{id}/status | `{ isActive }`; 204 and all sessions revoked |
| PUT /api/admin/users/{id}/role | `{ role }`: CommissionMember or Administrator; 204 and all sessions revoked |

Candidate roles are fixed; candidate accounts cannot be converted into privileged accounts. Role changes replace the role, not add extra primary roles. A global privileged-mutation lock plus per-user lock protects the last active, registration-complete administrator against concurrent deactivation/demotion. Account deletion is not exposed.

`--migrate` initializes canonical roles idempotently after owned EF migrations. Existing Applicant→Candidate and Committee→CommissionMember memberships/claims are merged safely; original hashes are retained. Unknown roles block initialization for an explicit decision. DevelopmentAccounts:{Administrator|CommissionMember}:Email/Password optionally seeds accounts only in Development, without changing an existing account's password/role. Missing values create no account. Production ignores them; the production override also marks migration jobs Production. There is no default privileged password or public admin registration. Production first-admin provisioning requires an explicit controlled operational process; do not enable a public bootstrap endpoint.

Stage 1 remains on its original database/host/cookies. No implicit source-user import/cutover occurred. Existing source users have not automatically acquired new-service accounts. Before a future cutover, export/backup, resolve duplicate normalized emails/unknown roles/orphans, map IDs without changing hashes, reconcile canonical roles/basic profiles and Admission profiles, verify original-user logins and rollback. Preexisting rows in the new baseline remain incomplete unless explicitly reconciled; do not mark them complete without profile evidence. Re-login replaces old cookies with new sessions.

## Password reset delivery and keys

Built-in Data Protection reset tokens expire after 30 minutes and become invalid after password/security-stamp changes; reset operations serialize per user. Forgot-password always returns a non-enumerating 202 and never asserts delivery.

Default delivery is disabled with an operator warning. Native development may set PasswordReset:DevelopmentOutbox to a private, ignored directory outside web roots; the generated native helper enables `.local/security/reset-outbox`. These synthetic development messages are files, not delivered emails, and must never be published. A real SMTP adapter supports PasswordReset:Smtp:{Host,Port,Username,Password,From}, uses TLS, and sends the token in a message. Actual SMTP delivery has not been configured or verified here. A friendly Bulgarian reset page/email template is later frontend work; the reset API is functional.

DataProtection:KeyDirectory persists Identity's antiforgery/reset keys; CertificatePath/CertificatePassword encrypt them at rest. Compose mounts the identity-keys volume only into Identity. Protect and back up that directory together with its encryption certificate. Retain old encryption certificates during certificate rotation or old keys/tokens cannot decrypt. Signing-key rotation invalidates current JWTs unless an explicitly designed overlap/key-ID policy is added. No automatic key rotation is claimed.

## Setup and verified limits

```powershell
./tools/Initialize-Environment.ps1
./tools/Initialize-Security.ps1
docker compose config --quiet
python tools/verify_compose.py
```

Security setup creates owner-scoped ignored env files/certificates under `.local/security` with Windows user/SYSTEM ACLs and a completion marker. Re-running preserves existing material; a partial setup stops rather than overwrites. It does not print private values. The helper is Windows-only; provision suitable owner-readable secrets separately on Linux. Generated certificates expire after 90 days and are for local development. Replace development certificates/configuration with deployment-managed credentials and trusted TLS before production. Do not print expanded Compose configuration.

For native services, dot-source `tools/Use-AuthenticationEnvironment.ps1 -Service identity` (or admission/ranking/gateway) in separate shells after selecting the SDK. It loads only that service's private environment and points it at its owned LocalDB name; HTTP ports remain 5211/5201/5203/5210, HTTPS 7211/7201/7203/7210. Run the owner's API with `dotnet run --no-launch-profile --project ...`; pass `-- --migrate` first for database/role initialization. Set optional development seed credentials privately before the Identity migration command. The helper clears preceding service security variables to avoid propagating Identity's private key to another owner.

`python -u tools/verify_phase4.py` applies all three development-owned migrations, runs actual Kestrel HTTPS/YARP/SQL provisioning/login/refresh/logout, restarts Identity to verify persistent keys/session recovery, and stops only its own processes. It deliberately retains synthetic native-test accounts in development databases. xUnit SQL tests use unique disposable EduApplyPhase04 databases and safely remove only exact generated names. Docker image execution, non-root bind/named-volume permissions, Nginx TLS routing, SQL-auth privileges and container restart/isolation remain unverified because the engine is unavailable. Native HTTPS/LocalDB success does not prove those properties.

## Development Swagger authorization

Development OpenAPI now declares a Bearer HTTP/JWT scheme on protected business operations and a distinct InternalService opaque-credential scheme on scoped private operations; anonymous public reads remain anonymous. Use the existing HTTPS gateway Swagger UI and paste an issued access JWT without a Bearer prefix into Authorize for Candidate/Commission actions. No credentials are prefilled or committed. Internal routes still require direct internal HTTPS/scopes and are rejected by the public gateway; metadata grants no permissions. The final schema/native checks and SQL suite are recorded in progress. This metadata correction does not change the existing authentication/authorization protocol or enable Production documentation.
