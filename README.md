# Huz Studio Platform

Shared identity, personal accounts, administration, and platform APIs for Huz Studio products.

| Component | Source revision |
| --- | --- |
| `apps/auth` | [Auth at 3de6ace](https://github.com/berkayhuz/huzstudio-auth/commit/3de6ace66be4ab352b2b4e2892b8ddaf81176a89) |
| `apps/account` | [Account at bf31bff](https://github.com/berkayhuz/huzstudio-account/commit/bf31bffe53cf1dc795a2a551b1faa67e3953062c) |
| `apps/admin` | [Admin at 976d76c](https://github.com/berkayhuz/huzstudio-admin/commit/976d76c55ce15eaf8030c944a1e5b28951bfe09a) |
| `apps/suna` | [Suna documentation](./apps/suna/README.md) built from the tested [Suna packages](https://github.com/Huzstudio/suna) |
| `building-blocks` | [Shared package sources](./building-blocks/README.md) |
| `backend` | [Platform API at b016d12](https://github.com/berkayhuz/huzstudio-platform/commit/REDACTED) |

Each application keeps its own lockfile, session boundary, origin, and Docker build context. The .NET backend keeps separate public identity, administrator identity, and platform hosts.

Products such as [Dine](https://github.com/Huzstudio/dine) register distinct OpenID Connect clients with exact redirect addresses and use their own API audience and product permissions. Personal account management stays at [account.huzstudio.com](https://account.huzstudio.com). The login interface is at [auth.huzstudio.com](https://auth.huzstudio.com).

## Architecture and operations

- [Architecture and API contracts](docs/architecture/README.md)
- [Architecture decision records](docs/architecture/decisions/README.md)
- [Historical workspace and operations references](docs/archive/README.md)

## Work locally

Use Node.js 24 for the Next.js applications. From each application directory run `npm ci`, followed by `npm test` and `npm run build`. Use the [pinned .NET SDK](backend/global.json) and the [backend local development guide](backend/docs/local-development.md) for the APIs. Build a frontend image from its own app directory. Build each API image from `backend/` with `Dockerfile.backend` and its own project target.

The platform CI workflow verifies Auth, Account, Admin, and the backend. Those services use their existing rollout process. The separate Suna workflow builds and publishes the documentation at [suna.huzstudio.com](https://suna.huzstudio.com).
