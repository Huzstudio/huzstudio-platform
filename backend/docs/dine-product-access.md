# Dine identity and organization integration

ADR-0031 in the workspace authorizes a separate Dine application and .NET product API,
starting with empty product data. Platform remains the organization/membership/product-access
owner. This integration does not copy Supabase users, passwords, menus, subscriptions or objects.

## Separate first-party OIDC client and resource

Dine uses client `huzstudio-dine`, scope `openid huzstudio.dine` and audience
`huzstudio.dine.api`. Its exact callback is `/auth/callback` on the configured Dine application
origin. Account retains its separate client, scopes and `huzstudio.public.profile` audience.
A valid account token or admin cookie is not a Dine credential.

Explicit operator commands, using the PublicApi's own private runtime configuration:

```sh
dotnet run --project src/Huzstudio.Platform.Identity.PublicApi -c Release --no-build --no-restore --no-launch-profile -- --register-dine-client https://dine.huzstudio.com/auth/callback
dotnet run --project src/Huzstudio.Platform.Identity.PublicApi -c Release --no-build --no-restore --no-launch-profile -- --register-dine-resource
```

For an existing deployment, add the approved primary callback without replacing
the existing client or its PKCE/scope requirements:

```sh
dotnet run --project src/Huzstudio.Platform.Identity.PublicApi -c Release --no-build --no-restore --no-launch-profile -- --add-dine-redirect https://dine.huzstudio.com/auth/callback
```

Only the exact primary and v2 HTTPS callbacks are accepted by this additive command.
Auth must separately be configured with the matching `AUTH_DINE_ORIGIN`.

The second registration command reads `PublicAuth__DineIntrospectionSecret` from the private environment:
32–256 characters, independent of cookie, admin management and platform access keys. It registers
confidential resource client `huzstudio.dine.api` with only introspection permission. Secrets do not
appear in command arguments or success messages. Existing clients are not silently overwritten.
The generic `--register-client` command refuses these reserved Dine identifiers.

Dine client permissions include authorization code + mandatory S256 PKCE and exact redirect.
It cannot request account/profile scopes or refresh tokens. Access tokens last five minutes;
the BFF repeats central SSO when needed. The identity cookie stays host-only on auth, and Dine
keeps its own encrypted HttpOnly host-only application session. Auth's independently configured
exact allowlist must also accept this client/callback; backend registration alone does not configure
or deploy the frontend. Local loopback HTTP is allowed only in Development.

The Dine API uses standard OpenIddict remote introspection at `/connect/introspect`, authenticating
as `huzstudio.dine.api`. It must validate issuer, audience and `huzstudio.dine` scope. It never reads
Identity tables or receives identity encryption/signing private keys. Every introspection rechecks
current email confirmation, enabled/frozen/deletion state, security stamp, DB session existence,
revocation and expiry, in addition to OpenIddict's token state and authorized resource checks.
The existing production identity host defaults to a shared 2-concurrent/30-per-minute budget;
Dine introspection consumes that budget. Operators must size and verify the auth service for
product traffic before deployment. Local tests use an isolated 1000/minute profile, not a
production load claim. Remote validation must not cache positive introspection results if immediate account revocation
is required. A dependency outage fails closed; it is not an anonymous or successful fallback.
Introspection removes internal security-stamp/session claims from the product response.

## Trusted product-to-platform calls

The following endpoints are internal server APIs, never browser BFF passthroughs. Reverse proxies
must retain the existing `/internal` deny policy externally. Configure a separate private
`ProductAccess__DineServiceKey` on PlatformApi and the matching credential only on the Dine backend.
It must contain 32–256 characters. The request header is `X-Dine-Service-Key`; missing, duplicate,
wrong or unconfigured credentials receive 401. It is not an admin management key and cannot be
used against administration endpoints.

The Dine backend derives `subject` from a freshly validated Dine bearer. It must never forward
an unverified browser subject header or put the service key in frontend configuration. The
trusted product service is allowed to reference verified identity subjects; PlatformApi does not
connect to the Identity database. Read-only `Member` access is distinct from resource mutation:
only `Owner` and `Administrator` receive `canWrite=true`. Dine additionally enforces its own
restaurant/menu resource ownership inside the selected organization.

| Method / endpoint | Contract | Result |
| --- | --- | --- |
| POST `/internal/products/v1/dine/public-access` | `{organizationId}` | 200 `{organizationId,enabled}`; current enabled org + Dine catalog/grant only, no member/profile data |
| POST `/internal/products/v1/dine/access` | `{subject, organizationId, write}` | 200 `{organizationId,name,role,canRead,canWrite}`; 404 if membership/org/product/grant unavailable; 403 for Member mutation |
| GET `/internal/products/v1/dine/organizations` | `subject`, optional `pageSize` and `cursor` | 200 `{items,nextCursor}`; default25, range1–100; stable organization ID order |
| GET `/internal/products/v1/dine/organizations/{id}` | `subject` | 200 current permitted organization; 404 if unavailable |
| POST `/internal/products/v1/dine/organizations` | `{subject,name,requestId}` | 201 new organization; 200 identical retry; 409 reused request with different name or subject membership quota |

Subjects and request IDs are UUIDs. Subject input is normalized to the identity's canonical form.
Names are trimmed, required, limited to 200 characters and reject control characters. JSON writes
are limited to 16 KiB, require JSON and reject unknown properties. Cursors use Data Protection,
are bound to subject and page size, expire after fifteen minutes and cannot grant membership.
Unknown/duplicate list query parameters and foreign/tampered/expired cursors return 400.

Access/list decisions query current enabled organization, current membership, current Dine grant
and enabled product on every call. There is no membership cache or token role projection. A revoke
therefore applies to the next product access check; an already executing request is not rolled back
by this promise. The Dine API must call access on every protected read and mutation.

Dine's server-side logout sends its `huzstudio.dine` access token to
`DELETE /auth/v1/sessions/current`. The Public Identity API accepts that exact scope and the
`huzstudio.dine.api` audience only for revoking the token's current central session. This makes
the user's Auth and Account tokens from the same central session fail their next server-side
validation; other central sessions remain active.

The `public-access` operation is only for the trusted Dine public-rendering service. Public visitors
have no member subject; the product backend still checks its own hostname, publication/schedule
and media references. On each public render/media request it additionally checks current platform
organization/catalog/grant eligibility. It must fail closed when this dependency is unavailable.
This check neither grants editing rights nor discloses user/profile/membership information.

## Explicit empty-state onboarding

The additive Platform migration creates the `DineProvisions` idempotency table and adds the known
`dine` product catalog entry only when absent. It does not change an existing disabled Dine product,
create an organization, grant access to registered accounts or copy legacy data. Schema rollback
retains the additive product catalog entry to avoid deleting operator-managed catalog state.

The explicit Dine onboarding action creates an organization, Owner membership, Dine grant,
idempotency record and audit event in one transaction. It shares the platform administration writer
lock so catalog disable/grant changes cannot interleave the provision decision. A disabled or missing
Dine product returns 503. Each subject may join at most 100 organizations through this operation.
`requestId` is a caller-generated operation UUID and is bound to subject + normalized name.
No secret, email, password or personal profile is stored in the provision record. Repeating a
request cannot recreate revoked access or a disabled organization. Existing organizations are not
silently granted Dine by this API; platform administration owns that separate operation.

Development PlatformApi exposes the bounded product contract at `/openapi/products.json`;
production does not expose the OpenAPI route. Internal service credentials remain required for
all documented product operations.

## Isolated verification

```sh
dotnet build Huzstudio.Platform.sln -c Release --no-restore
python3 scripts/verify-identity.py
```

The disposable harness provisions Dine client/resource with generated private credentials, uses
Local email/Test media and isolated PostgreSQL databases, and checks distinct audience/scopes,
current account/session revocation, explicit organization creation/idempotency, cross-subject access,
Member mutation denial and product grant revocation. No real email/R2 or persistent local data is used.

For a separate frontend/backend integration command:

```sh
python3 scripts/verify-identity.py --dine-client-redirect http://127.0.0.1:3203/auth/callback --post-check python3 /absolute/path/to/owned-integration-check.py
```

The checked-in `tests/integration/verify-dine-auth-bridge.py` can be selected as the post-check
with an explicitly supplied `--auth-source /absolute/path/to/huzstudio-auth`. It starts only its
own production-built auth process with whitelisted frontend configuration, checks pending Dine
login/PKCE/callback/scope isolation and central logout introspection, then stops the process.
It does not imply browser/pixel acceptance or a source dependency on another repository.
For fixture debugging after the .NET suite has already passed, `--post-check-only` runs the explicit
post-check and storage smoke without repeating the .NET tests; that mode is labelled separately
and is never evidence that the full integration suite ran.

That command receives `PUBLIC_BASE_URL`, `PLATFORM_BASE_URL`, `PUBLIC_LOCAL_DELIVERY_ROOT`,
`PUBLIC_DINE_REDIRECT`, `PUBLIC_DINE_RESOURCE_SECRET` and `DINE_SERVICE_KEY` only in its private
process environment. It must not print or persist them into the repository. `--serve` also accepts
an exact loopback Dine callback but does not print service credentials. DNS, production TLS/ingress,
Dine product business endpoints and actual frontend visual acceptance remain separate work.
