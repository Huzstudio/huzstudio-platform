import 'server-only';
import { backendRequest, configuration } from './backend';
import { cookieNames } from './proxy-policy';

type Session =
  | { status: 'authenticated'; firstName: string }
  | { status: 'anonymous' }
  | { status: 'unavailable' };
export async function readSession(cookie: string): Promise<Session> {
  try {
    const name = cookieNames(configuration().local)[0];
    if (!cookie.split(';').some((part) => part.trim().startsWith(`${name}=`)))
      return { status: 'anonymous' };
    const response = await backendRequest('profile', cookie);
    if (response.status === 401) return { status: 'anonymous' };
    if (response.ok) {
      const profile: unknown = await response.json();
      if (
        profile &&
        typeof profile === 'object' &&
        'firstName' in profile &&
        typeof profile.firstName === 'string'
      ) {
        return { status: 'authenticated', firstName: profile.firstName };
      }
    }
  } catch {
    /* Never turn a backend failure into an authenticated session. */
  }
  return { status: 'unavailable' };
}
