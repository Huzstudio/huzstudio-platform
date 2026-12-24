import 'server-only';
import { cache } from 'react';
import { redirect } from 'next/navigation';
import { accountSession } from './cookies';
import { configuration } from './configuration';
import { validAccountSession } from './policy';

export async function verifyAccessToken(accessToken: string, subject: string) {
  const config = configuration();
  const response = await fetch(new URL('/auth/v1/profile', config.issuer), {
    headers: { Authorization: 'Bearer ' + accessToken, Accept: 'application/json' },
    cache: 'no-store',
    redirect: 'manual',
    signal: AbortSignal.timeout(8000),
  });
  if (response.status === 401) return false;
  if (!response.ok || !response.headers.get('content-type')?.includes('application/json'))
    throw new Error('Account session could not be verified');
  const profile: unknown = await response.json();
  if (
    !profile ||
    typeof profile !== 'object' ||
    !('userId' in profile) ||
    !('emailConfirmed' in profile) ||
    profile.userId !== subject ||
    profile.emailConfirmed !== true
  )
    throw new Error('Invalid account identity response');
  return true;
}

export const requireAccountSession = cache(async () => {
  const session = await accountSession();
  if (!validAccountSession(session)) redirect('/auth/login');
  let valid;
  try {
    valid = await verifyAccessToken(session.accessToken!, session.subject!);
  } catch {
    throw new Error('Account session verification is unavailable.');
  }
  if (!valid) redirect('/auth/login');
  return session;
});
