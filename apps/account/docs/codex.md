# Development contract

This independent repository is the Next.js + Tailwind CSS account application for
`account.huzstudio.com`, separate from `huzstudio-auth` (ADR-0028 in the workspace repository).

Use TypeScript, App Router and source files under `src/`. Tailwind CSS v4 is configured through
PostCSS and imported in `src/app/globals.css`. The root page and all account pages require a verified public account session.
The user authorized profile/photo/email/password and session management UI; follow docs/design.md.
OIDC code + PKCE connects the separate auth application; see README.md and workspace ADR-0029.
Every future protected page, server action and API must enforce its own server-side session guard;
layouts alone do not protect APIs or subsequent client navigation. Account API handlers enforce an independent session check and exact-origin write protection.

Do not add application features or UI libraries until explicitly requested. Keep secrets out of
source control. Read the installed Next.js documentation before framework changes.

Required checks for relevant changes:

```sh
npm test
npm run lint
npm run typecheck
npm run format:check
npm run build
```

Use `npm ci` for reproducible dependency installation and `npm audit` for dependency checks.
After changes, commit task files and push the current branch. Do not commit unrelated work.
