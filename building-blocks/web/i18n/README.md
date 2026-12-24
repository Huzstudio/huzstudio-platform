# @huzstudio/i18n 0.2.0

Framework-independent locale negotiation and optional React provider. Apps own their dictionaries,
HTTP access and session boundaries. Precedence: explicit account tr/en/ru → IP country → weighted
Accept-Language → en. TR maps to tr, RU to ru, all other ISO countries to supported fallback en. Unknown
Cloudflare XX/T1 values use the browser. `auto` stores no inferred country/language in the account.

Country comes from the ingress CF-IPCountry header; deploy behind Cloudflare's protected origin.
This display hint is never authorization. No IP collection, geolocation API calls, shared cookies,
auth code, user data or product models exist in the package. `/react` is a client entry point;
server code uses the pure root export. Never translate user-entered content.

Run `npm test` and `npm run check`. Pack with `npm pack`; independent consumers vendor the
versioned tarball, record its SHA-512, and lock it. No sibling source references or registry required.
0.x consumers pin exact versions; incompatible changes increment the minor version.
