# Suna documentation

The site lives here. The public Suna repository owns the component code, accepted component registry, and descriptions. The catalog uses that registry and the built TypeScript declarations from one Suna commit. The checked-in examples render the packages built from the same checkout. New public entries get a reference page as soon as they are accepted in the registry. Authored demos stay here and are checked when the site builds.

## Local development

Use Node.js 24.24.0 and pnpm 10.34.10. From this directory run:

```sh
git clone https://github.com/Huzstudio/suna.git .suna-source
pnpm --dir .suna-source install --frozen-lockfile
pnpm --dir .suna-source build
pnpm install --frozen-lockfile
pnpm dev
```

Run `pnpm build`, `pnpm lint`, `pnpm typecheck`, and `pnpm test` to check the static export.

## Publishing

The Platform workflow checks Suna main twice per hour and checks the published output when this directory changes. It builds the exact Suna commit whose Suna CI run succeeded. The publishing job uploads the tested export over HTTPS and records the deployed source revisions on `suna-docs-published`.

The HTTPS host accepts releases from the deployment workflow using a site-specific credential. It validates each export and replaces its current release with a single symlink change. The previous release stays available if any fetch or check fails.
