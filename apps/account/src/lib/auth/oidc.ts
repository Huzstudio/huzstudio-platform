import 'server-only';
import * as client from 'openid-client';
import { configuration } from './configuration';

let cached: { key: string; until: number; promise: Promise<client.Configuration> } | undefined;
export async function oidcConfiguration() {
  const config = configuration();
  const key = config.issuer + '|' + config.clientId;
  if (!cached || cached.key !== key || cached.until < Date.now()) {
    const promise = client
      .discovery(
        new URL(config.issuer),
        config.clientId,
        { id_token_signed_response_alg: 'RS256' },
        client.None(),
        {
          timeout: 8,
          execute: config.local
            ? [client.allowInsecureRequests, client.enableNonRepudiationChecks]
            : [client.enableNonRepudiationChecks],
          [client.customFetch]: (url, options) => {
            if (new URL(url).origin !== new URL(config.issuer).origin)
              throw new Error('Unexpected identity endpoint');
            const body =
              options.body instanceof Uint8Array
                ? new Blob([new Uint8Array(options.body)])
                : options.body;
            return fetch(url, { ...options, body, cache: 'no-store', redirect: 'manual' });
          },
        },
      )
      .then((oidc) => {
        const metadata = oidc.serverMetadata();
        for (const endpoint of [metadata.token_endpoint, metadata.jwks_uri]) {
          if (!endpoint || new URL(endpoint).origin !== new URL(config.issuer).origin)
            throw new Error('Unexpected identity endpoint');
        }
        return oidc;
      })
      .catch(() => {
        cached = undefined;
        throw new Error('Identity discovery unavailable');
      });
    cached = { key, until: Date.now() + 300000, promise };
  }
  return cached.promise;
}
