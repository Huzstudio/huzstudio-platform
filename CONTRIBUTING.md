# Development

Keep each application and backend service independently buildable. Preserve the boundaries between public identity, administration and product APIs. Use the component lockfiles and run the checks listed in the relevant guide before submitting changes.

- [Account](apps/account/docs/development.md)
- [Admin](apps/admin/docs/development.md) and [UI standards](apps/admin/docs/ui-standard.md)
- [Auth](apps/auth/docs/development.md)
- [Studio](apps/studio/README.md)
- [Backend](backend/docs/development.md)
- [Building Blocks](building-blocks/docs/development.md)

For framework changes, check the documentation shipped with the installed Next.js version in `node_modules/next/dist/docs/`. Keep credentials out of version control and avoid force pushes.
