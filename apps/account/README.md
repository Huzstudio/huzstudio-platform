# Huzstudio Account

Separate Next.js/Tailwind application for `account.huzstudio.com`. The account settings interface
requires an authenticated, email-verified public user. Anonymous visitors go to the separate auth
application. Admin identities are never accepted.

## Development

Requires Node.js 24.20.0 and npm 11.19.0. Start the persistent public API on 5301 and auth on 3000.

```sh
npm ci
cp .env.example .env.local
# Set a private, independently generated ACCOUNT_SESSION_PASSWORD (32+ characters).
npm run dev -- --port 3002
```

Open http://127.0.0.1:3002. Provision client `huzstudio-account` in the public API using its existing
`--register-client huzstudio-account http://127.0.0.1:3002/auth/callback` operator command and private
backend runtime configuration. Existing clients are not overwritten. Configure auth's
`AUTH_ACCOUNT_ORIGIN` to this app origin. Use exact origins consistently, not mixed localhost/127.0.0.1.

For deployment set `ACCOUNT_APP_ORIGIN=https://account.huzstudio.com`,
`ACCOUNT_AUTH_ORIGIN=https://auth.huzstudio.com`, `ACCOUNT_ISSUER` to the public API's exact HTTPS
OIDC issuer and `ACCOUNT_LOCAL_DEVELOPMENT=false`. Register the exact HTTPS callback separately.
DNS, TLS and a production server are still operator prerequisites; local configuration does not provision them.

## Session boundary

OpenID Connect authorization code + S256 PKCE uses `openid-client` with state, nonce, issuer,
audience and ID-token signature verification. A ten-minute encrypted HttpOnly flow cookie holds
the verifier. The callback consumes it; reused codes, mismatched state and missing flows fail closed.
The browser sees only the one-use authorization code, never access tokens or credentials.

Account has an independent encrypted, host-only HttpOnly SameSite=Lax session cookie; production
uses a Secure `__Host-` cookie. No parent-domain cookie is shared. Secrets and access tokens stay
server-side. Access lasts at most five minutes; expiration starts a new authorization flow through
the central auth session without asking for credentials again. No offline access or refresh token
is requested. Each protected server render validates the token/session status against the public
profile API, so backend revocation closes account access too. Backend outages fail closed.

The layout and root page both call the request-cached guard. Future protected pages, actions and
API routes must call it themselves. Profile, photo, email/password changes and active-session management use a narrow same-origin BFF.
The requested scopes are `openid huzstudio.profile huzstudio.account`; previous profile-only
account cookies silently reauthorize. Access tokens never reach browser JavaScript.
Authorization endpoints are public protocol handlers, not protected content. Request URL logging,
referrers and response caching are disabled to avoid leaking callback credentials.

## Verification

```sh
npm test
npm run lint
npm run typecheck
npm run format:check
npm run build
npm run test:e2e
```

Browser boundary tests require the disposable public API on 5081 (see platform's
`verify-identity.py --serve --account-client-redirect http://127.0.0.1:3202/auth/callback`).
They start this application on 3202. The complete registration/password/MFA/SSO and revocation
flow is exercised by the independent auth repository's browser suite against this running app.
Never point automated tests at real email delivery or production accounts. Browser traces and
screenshots are disabled. Use `npm audit` for dependency checks.

## Account features

- Profile name, surname, birth date, phone and country/ADM1/ADM2 selectors use profile ETags.
  Location options come from the common catalog with bounded search/pagination and backend relationship validation.
- Photo upload/removal uses the existing backend WebP/R2 pipeline (8 MB input; 4096px). When media
  storage is disabled or unavailable, the UI reports the service failure instead of claiming success.
- Email change requires the current password and verification at the new address; until then the
  old email remains active. Auth handles the verification link.
- Password change validates confirmation, calls the backend and closes all sessions on success.
- Session management lists real active sessions, revokes individual sessions and allows explicit
  confirmation before signing out everywhere. Self-service freeze/deletion requires the current password and MFA proof if enabled.

`/api/account/*` forwards only allowlisted methods/paths using the server-held bearer token. Writes
require the configured exact Origin, a custom request header and JSON; no CORS credentials or
parent-domain cookies are used. Input/output sizes, upstream timeouts and redirects are bounded.
The proxy strips upstream cookies and error details, preserves ETags, never accepts admin paths
and never forwards a browser-supplied Authorization header. Backend ownership/scope/validation
checks remain authoritative. See docs/design.md for reusable UI conventions.

For the complete account browser test, start the disposable backend with `Media__Mode=Test` and
Local email, provision the fixture callback, and run auth separately on 3101 (backend 5081, account
3202, private test SSO cookie password). Set `ACCOUNT_TEST_MAILBOX` to the fixture's private
mailbox directory and run `npm run test:e2e`. Without that variable the full account flow is skipped;
boundary tests still run. Only synthetic users and Test image storage are used; no real mail or R2.

## Lifecycle and security

Account freeze and deletion live under Sessions/account actions with explicit confirmation. Both
require password plus TOTP or recovery code when MFA is enabled, revoke all sessions and sign out.
A frozen account reopens only after successful login. Deletion is scheduled for 14 days; successful
login before the deadline cancels it. Wrong credentials, visiting a page or password reset do not
cancel deletion. After the deadline login is denied even if the cleanup worker is temporarily late.
The backend erases identity data in bounded batches and queues private photo cleanup durably.
Backups and external product data follow separate retention policies.

Security now includes MFA setup/enable/disable and recovery-code replacement. Setup keys and
new codes stay only in React memory; closing the page discards them. No browser storage, URL,
trace or screenshot contains them. Confirming an MFA change revokes sessions; save new recovery
codes before signing in again. The API accepts account-scope bearer tokens and still validates
password/proof on the backend. `sessions/current` signs out this device without closing others.

`ACCOUNT_LOCATION_ORIGIN` is a server-only origin for the common location API: locally 5302,
production the HTTPS API origin. It never receives account cookies or tokens. The account location
proxy authenticates its caller, fixes the upstream path, bounds queries/timeouts/response sizes and
exposes no mutations. Parent changes clear lower selections; optional empty selections stay null.

## Container deployment and preflight

`Dockerfile` builds an independent Node24 non-root standalone image. Build contexts exclude
private environment files, browser artifacts and generated output. Supply all private runtime
configuration through the deployment secret store; there are no build-time credentials.

```sh
docker build -t huzstudio-account:review .
# Load operator-owned production variables, then run a read-only configuration preflight:
npm run verify:deployment
```

The preflight requires `NODE_ENV=production`, explicit HTTPS origins, the local-mode flag
explicitly set to `false`, and an independent 32+ character session password. It prints no
configuration values. It validates syntax and boundary configuration, not live DNS/TLS or
provider credentials. Local isolated staging uses explicit loopback configuration and is
intentionally rejected by this production-only preflight.

Run the image behind an HTTPS ingress with port3000 reachable only on the private service
network. Preserve Host/Origin, disable caching for HTML/RSC/API, and restrict backend network
access to the configured identity/catalog services. Runtime containers use UID1000. Log output
must not include callback URLs, credentials, cookies or resolved environment files.

Development output uses `.next-dev`; release build output remains `.next`. Building a release
therefore does not delete a running dev server's files. `next start` is available for explicit
integration checks; container releases use `node server.js` from the standalone output.
No DNS, cloud server, certificate, mail or R2 service is provisioned by building an image.

## Automatic Hetzner deployment

Pushes to `main` deploy this application to the frontend server after the CI
`verify` job succeeds. Pull requests never deploy. Set repository variable
`HETZNER_DEPLOY_ENABLED=true` and secrets `HETZNER_DEPLOY_HOST`,
`HETZNER_DEPLOY_USER`, `HETZNER_DEPLOY_PRIVATE_KEY`, `HETZNER_DEPLOY_KNOWN_HOSTS`.
The per-application SSH key can only invoke its forced deployment command.
CI builds a Linux amd64 image pinned to the source commit and sends it over SSH;
runtime secrets stay on the server. Deployment is serialized, waits for container
health and restores the previous image on failure. Use the CI workflow's manual
Run workflow action on `main` to retry; set the variable to `false` to suspend
automatic deployment. Server helpers are maintained in the workspace repository
under `ops/hetzner/frontend-deploy-*.sh`.

## Central sign-out continuation

`/auth/signed-out` is the fixed continuation after Auth revokes the browser
session. It verifies any locally valid access token before discarding the
account cookie: active sessions return 409, backend failures return 503.
Only expired or backend-rejected sessions are cleared by this GET. The browser
then visits Auth `/signout/finished` to return to the configured product.

## Shared application language (ADR-0047)

`@huzstudio/i18n` 0.2.0 is consumed as a pinned tarball under `vendor/npm` with npm integrity
locking. The Building Blocks repository owns the source and tests; this app owns its tr/en/ru
message dictionary. Server rendering resolves explicit central account choice → IP country →
weighted Accept-Language → en. CF-IPCountry TR maps to tr, RU to ru, other ISO countries to en; missing,
XX/T1 or invalid countries fall back to the browser. The protected Cloudflare ingress must enable
IP Geolocation; no IP is stored or sent to another geolocation service. This is display-only.

GET `/auth/v1/preferences/language` is read with the app's own existing session credential,
never a shared cookie. Account `/language` writes via its exact-origin BFF to the account-scoped
PUT endpoint. `auto` clears the explicit override. Dine's former language settings URL redirects
to Account. The current page re-evaluates the locale when the user returns to its tab. Deploy the
backend preference endpoint before frontends. No new database migration is required.
