import { NextRequest, NextResponse } from 'next/server';
import * as client from 'openid-client';
import { configuration } from '@/lib/auth/configuration';
import { accountSession, loginFlow } from '@/lib/auth/cookies';
import { oidcConfiguration } from '@/lib/auth/oidc';
import { verifyAccessToken } from '@/lib/auth/session';

export const dynamic = 'force-dynamic';
const headers = { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' };
export async function GET(request: NextRequest) {
  try {
    const config = configuration();
    const flow = await loginFlow();
    const { kind, verifier, state, nonce, expiresAt } = flow;
    flow.destroy();
    if (
      kind !== 'account-flow' ||
      typeof verifier !== 'string' ||
      typeof state !== 'string' ||
      typeof nonce !== 'string' ||
      !expiresAt ||
      expiresAt <= Date.now()
    )
      return new NextResponse('Invalid or expired sign-in request.', { status: 400, headers });
    const current = new URL(config.callback);
    current.search = request.nextUrl.search;
    const oidc = await oidcConfiguration();
    const tokens = await client.authorizationCodeGrant(oidc, current, {
      pkceCodeVerifier: verifier,
      expectedState: state,
      expectedNonce: nonce,
      idTokenExpected: true,
    });
    const subject = tokens.claims()?.sub;
    const expiresIn = tokens.expiresIn();
    if (
      !subject ||
      typeof tokens.access_token !== 'string' ||
      typeof expiresIn !== 'number' ||
      expiresIn <= 10 ||
      !(await verifyAccessToken(tokens.access_token, subject))
    )
      throw new Error('Invalid account authorization');
    const session = await accountSession();
    session.kind = 'account-session';
    session.version = 2;
    session.accessToken = tokens.access_token;
    session.subject = subject;
    session.expiresAt = Date.now() + Math.min(expiresIn, 300) * 1000 - 10000;
    await session.save();
    return NextResponse.redirect(config.app + '/', { headers });
  } catch {
    return new NextResponse(
      'Sign-in could not be verified. Start again from the account application.',
      { status: 400, headers },
    );
  }
}
