<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

# Huzstudio Auth project instructions

- Read `docs/codex.md` before making project changes.
- This repository serves the `auth.huzstudio.com` frontend. `account.huzstudio.com` is a
  separate application in `huzstudio-account`; keep their routes, UI and deployment concerns
  independent.
- Use Tailwind CSS v4 utilities for styling. Keep this scaffold free of shadcn/ui and other UI
  component packages unless the user asks to add them.
- This is a frontend only. Do not put identity business rules, credentials, database access or
  privileged secrets in this application. Backend calls must follow an agreed API contract and
  keep private configuration server-side.
- After changes, run the relevant checks, commit only task changes and push the current branch
  when a remote is configured. Never force-push or disturb unrelated work.
