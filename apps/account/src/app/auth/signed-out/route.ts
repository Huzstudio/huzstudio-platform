import { NextResponse } from 'next/server';
import { accountSession } from '@/lib/auth/cookies';
import { configuration } from '@/lib/auth/configuration';
import { validAccountSession } from '@/lib/auth/policy';
import { verifyAccessToken } from '@/lib/auth/session';

export const dynamic = 'force-dynamic';
const headers = { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' };
export async function GET() {
  try {
    const session = await accountSession();
    // This GET only discards an already invalid session. It cannot revoke an active login.
    if (
      validAccountSession(session) &&
      (await verifyAccessToken(session.accessToken, session.subject))
    )
      return new NextResponse(
        'The account session is still active. Sign out from Account to continue.',
        { status: 409, headers },
      );
    session.destroy();
    return NextResponse.redirect(configuration().auth + '/signout/finished', { headers });
  } catch {
    return new NextResponse('Account sign-out could not be verified. Please try again.', {
      status: 503,
      headers,
    });
  }
}
