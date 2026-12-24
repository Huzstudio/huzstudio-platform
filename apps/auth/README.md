# Huzstudio Auth

Next.js frontend for `auth.huzstudio.com`, using Inter and Tailwind CSS v4. `/` redirects to
`/signin`. Account/profile management belongs to the separate account application.

## Local development

```sh
# In huzstudio-platform: starts the persistent local public API on 5301.
python3 scripts/dev.py up

# In this repository:
npm ci
cp .env.example .env.local
npm run dev
```

Open http://127.0.0.1:3000/signin. Use that exact origin with the supplied local configuration.
`AUTH_APP_ORIGIN` and `AUTH_BACKEND_ORIGIN` are server-only absolute origins. Separate frontend
and backend servers are supported. Deployment origins must use HTTPS with `AUTH_LOCAL_BACKEND=false`.
The explicit local mode only permits loopback origins, including a locally running production build.

## Connected flows

- Registration requires first/last name, email and a 15–128 character password. Confirmation is
  required before login. Confirmation sets the email owner's final password.
- Email verification, resend, password reset, TOTP login, recovery-code login and email-change
  confirmation call the existing public identity API.
- Email links use fragments (`#userId=...&token=...`). The browser consumes and removes the fragment;
  email credentials are never put in server requests, browser storage or navigation links. Older
  local messages can be completed using the account ID and token fields on the verification/reset page.
- For MFA, enter email/password and choose **Use two-factor authentication**. The credentials remain
  only in React memory for up to five minutes; refresh returns to sign-in. No preliminary failed
  login is needed. MFA enrollment/management belongs to the account app.
- `/signed-in` verifies the public session and continues through `/authorize` into the separate
  account application. Normal and MFA login use this same flow.
- Google and Apple controls are explicitly disabled until backend provider support is implemented.

The persistent local backend defaults to a private **Local email mailbox**. Explicit Resend
selection in the backend's private `state/public/delivery.json` enables real delivery and survives
restarts; see `huzstudio-platform/docs/persistent-local-development.md`.
Its messages are under `~/.local/share/huzstudio/development/public/identity/mailbox/` and include an
`ActionUrl` after restarting the updated public backend. Treat these files as credentials; do not
publish them. Resend deployments set `PublicAuth__FrontendOrigin=https://auth.huzstudio.com` on the
backend to generate trusted links, alongside the existing server-only delivery configuration.

## Browser/backend boundary

The `/api/auth/v1/*` BFF allows only the auth operations this app consumes. It enforces the configured
Origin on writes, bounded request/response bodies, timeouts, no redirects and no caching. Only the
public realm's named HttpOnly cookies are forwarded; admin cookies and Authorization headers are
rejected/filtered. CSRF is fetched for every write. The shared vendored `@huzstudio/turnstile-react`
package provides the challenge widget; verification and the secret remain on the backend. Each
submission consumes a fresh token, including failed submissions. The browser never calls a separate
backend origin directly or handles access/refresh tokens.

## Verification

```sh
npm test
npm run lint
npm run typecheck
npm run format:check
npm run build
```

Browser integration checks require a disposable backend with Local delivery, never real email:

```sh
# huzstudio-platform, keep running for this check:
python3 scripts/verify-identity.py --serve --account-client-redirect http://127.0.0.1:3202/auth/callback

# Start the separately built account app on 3202 with auth origin 3101, issuer 5081, local
# mode and a private test session password. Then in this repo, using the fixture mailbox:
AUTH_TEST_MAILBOX=/private/fixture/path/mailbox npm run test:e2e
```

Playwright starts a local production frontend on 3101 against the isolated API on 5081. Tests exercise
registration/confirmation, reset, session persistence/revocation, TOTP, recovery replay, CSRF and BFF
boundaries. Traces, screenshots and videos are disabled because the flows contain credentials.

## Account SSO

Start the separate account app on 3002 and provision the backend client `huzstudio-account` with
exact callback `http://127.0.0.1:3002/auth/callback` using the backend's `--register-client` command.
Set server-only `AUTH_ACCOUNT_ORIGIN`, `AUTH_ACCOUNT_CLIENT_ID` and an independently generated
32+ character `AUTH_SSO_COOKIE_PASSWORD`. Never commit the secret or expose it with NEXT_PUBLIC.
For deployment use `https://account.huzstudio.com`, HTTPS auth/backend origins and disable local
mode; register the exact production callback. DNS/TLS setup is separate.

`/authorize` accepts only each explicitly configured client's exact redirect and scope set, code response and
S256 PKCE. Pending requests survive login in an encrypted, purpose-bound HttpOnly cookie for ten
minutes. The bridge forwards only the public session cookie to the fixed backend authorization
endpoint and validates its redirect/state. It never exchanges or exposes tokens. Account performs
the code exchange and verifies the ID token on its own server. Cookies remain host-only; no
`.huzstudio.com` cookie is shared. Request URL logging is disabled to keep code/state out of logs.

## Dine SSO (ADR-0031)

Dine is a separate opt-in first-party client. Set server-only `AUTH_DINE_ORIGIN` to its exact
origin (local example `http://127.0.0.1:3003`, deployment `https://dine-next.huzstudio.com`) and
optionally `AUTH_DINE_CLIENT_ID` (default `huzstudio-dine`). Register that client's exact
`/auth/callback` and `openid huzstudio.dine` scopes in the public identity backend; the new Dine
BFF exchanges the code on its own server. Backend/client provisioning and the product API's
audience validation are separate required steps; enabling the bridge alone does not grant Dine access.

Without `AUTH_DINE_ORIGIN`, Dine authorization requests are rejected. With it, the account
client still uses only its original callback and `openid huzstudio.profile huzstudio.account`
scopes. Requests cannot mix one client's ID, callback or scopes with another. Dine must have
an independent origin and client ID; production origins require HTTPS. There is no wildcard
callback, arbitrary return URL, shared domain cookie or product access implied by SSO.

The ten-minute encrypted pending request is validated again after sign-in. Backend redirects
must match the selected client's callback and state; duplicate parameters, combined code/error
responses and unexpected issuer URLs are rejected. Existing account pending cookies remain
readable during rollout. Personal account links and default standalone sign-in still continue
to account. No Dine page or identity business rule is hosted in this application.

Dine can add the fixed `screen=register` UI hint when initiating its own PKCE flow. The
bridge accepts it only for the configured Dine client and exact scope/callback, removes it
from stored/forwarded OAuth parameters, and sends an anonymous visitor to `/register`.
No arbitrary return URL is accepted. After verification and sign-in, the encrypted pending
authorization continues into Dine while valid; an expired flow must start again from Dine.

## Container deployment and preflight

`Dockerfile` builds an independent Node24 non-root standalone image. Build contexts exclude
private environment files, browser artifacts and generated output. Supply all private runtime
configuration through the deployment secret store; there are no build-time credentials.

```sh
docker build -t huzstudio-auth:review .
# Load operator-owned production variables, then run a read-only configuration preflight:
npm run verify:deployment
```

The preflight requires `NODE_ENV=production`, explicit HTTPS origins, the local-mode flag
explicitly set to `false`, and an independent 32+ character session password. It prints no
configuration values. It validates syntax and boundary configuration, not live DNS/TLS or
provider credentials. Local isolated staging uses explicit loopback configuration and is
intentionally rejected by this production-only preflight.

The three-application release (Auth, Account and Admin) does not require a Dine origin. Configure
`AUTH_DINE_ORIGIN` only when the separate Dine frontend is intentionally being released; that
adds its own registered client and callback to the authorization bridge.

Run the image behind an HTTPS ingress with port3000 reachable only on the private service
network. Preserve Host/Origin, disable caching for HTML/RSC/API, and restrict backend network
access to the configured identity/catalog services. Runtime containers use UID1000. Log output
must not include callback URLs, credentials, cookies or resolved environment files.

Development output uses `.next-dev`; release build output remains `.next`. Building a release
therefore does not delete a running dev server's files. `next start` is available for explicit
integration checks; container releases use `node server.js` from the standalone output.
No DNS, cloud server, certificate, mail or R2 service is provisioned by building an image.

Five inactive local Finder copies (`page 2.tsx`/`layout 2.tsx` at the listed auth route paths)
are explicitly excluded from TypeScript, lint, formatting and Docker context. They are not Next
route filenames and remain untouched on disk. Actual `page.tsx`/`layout.tsx` routes, imported
components and all other source files still pass the normal checks; no broad source exclusion
or ignored build errors are enabled.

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

Sign-in automatically continues to `/two-factor` only when the backend returns the
validated `409 two_factor_required` response. There is no manual MFA entry button.
Wrong credentials stay on sign-in; MFA credentials remain in memory for at most five
minutes and no session is created until a factor succeeds. Deploy the matching backend
session response contract before relying on automatic continuation.

## Product-initiated browser sign-out

Dine completes logout using a native top-level POST to `/signout`. The handler
accepts only the exact configured Dine Origin, revokes the current auth-host
cookie session using backend CSRF, and expires the public and pending SSO cookies.
An expired Dine token does not prevent central logout. Backend failure leaves
an explicit error. The fixed account `/auth/signed-out` continuation discards
only an already invalid local account session, then `/signout/finished` returns
to the configured Dine origin. No shared cookie, arbitrary return URL or token
in a navigation URL is used.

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
