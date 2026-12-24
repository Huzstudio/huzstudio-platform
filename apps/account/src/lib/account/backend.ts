import 'server-only';
import { configuration } from '@/lib/auth/configuration';
import type { ProfileSnapshot } from './types';
export async function accountRequest(token: string, path: string, init: RequestInit = {}) {
  return fetch(new URL('/auth/v1/' + path, configuration().issuer), {
    ...init,
    headers: { ...init.headers, Authorization: 'Bearer ' + token, Accept: 'application/json' },
    cache: 'no-store',
    redirect: 'manual',
    signal: AbortSignal.timeout(path === 'profile/photo' ? 20000 : 8000),
  });
}
export async function profileSnapshot(token: string): Promise<ProfileSnapshot> {
  const response = await accountRequest(token, 'profile');
  if (!response.ok || !response.headers.get('etag')) throw new Error('Profile unavailable');
  return { profile: await response.json(), etag: response.headers.get('etag')! };
}
