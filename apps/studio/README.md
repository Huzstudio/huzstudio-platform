# Huzstudio website

Use Node 24 and the checked-in lockfile. Run `npm ci`, then `npm run dev`, or use `docker compose up -d` for the local preview on port 3090. Use `npm run typecheck` and `npm run build` for verification.

## Web sitesi

The existing admin application owns publishing at `/studio`. For local integration, start the backend with `python3 scripts/dev.py up --without-telemetry` from the backend directory. In this website's ignored `.env.local`, set `STUDIO_CONTENT_ORIGIN=http://host.docker.internal:5303` for Docker Desktop or `STUDIO_CONTENT_ORIGIN=http://127.0.0.1:5303` when running directly on the host. Restart the website after changing configuration.

An unset origin serves bundled defaults. When configured, server rendering uses the Admin API. Allow GET /admin/v1/studio/published/{language} and POST /admin/v1/studio/contact from the site server. The contact form requires this origin and the AddStudioMessages database migration. Submissions are stored in PostgreSQL and available under /studio/messages in the admin panel. No email is sent. Never provide admin cookies or credentials. Production shares refreshes per language for 15 seconds and retains the last valid content on temporary errors. A cold start without a reachable API uses bundled defaults. Reload after 15 seconds to see new publications.

After changing the field structure or defaults, run `node scripts/catalog.mjs` from this directory and rebuild the Admin API with its generated embedded catalog. Preserve key order in indexed collections. Technology card keys are stable names in app/technology.ts.

Technology artwork uses Simple Icons 13.21.0 (CC0, see public/LICENSES/simple-icons.md and https://github.com/simple-icons/simple-icons), plus the studio's Suna and NetMetric marks. Brand names and trademarks belong to their owners.
