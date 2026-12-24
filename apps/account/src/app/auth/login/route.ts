import { NextResponse } from 'next/server';
import * as client from 'openid-client';
import { configuration } from '@/lib/auth/configuration';
import { accountSession, loginFlow } from '@/lib/auth/cookies';
import { oidcConfiguration } from '@/lib/auth/oidc';

export const dynamic = 'force-dynamic';
const headers = { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' };
export async function GET() {
  try {
    const config = configuration();
    const oidc = await oidcConfiguration();
    const verifier = client.randomPKCECodeVerifier();
    const state = client.randomState();
    const nonce = client.randomNonce();
    const challenge = await client.calculatePKCECodeChallenge(verifier);
    const session = await accountSession();
    session.destroy();
    const flow = await loginFlow();
    flow.kind = 'account-flow';
    flow.verifier = verifier;
    flow.state = state;
    flow.nonce = nonce;
    flow.expiresAt = Date.now() + 600000;
    await flow.save();
    const authorization = client.buildAuthorizationUrl(oidc, {
      redirect_uri: config.callback,
      scope: 'openid huzstudio.profile huzstudio.account',
      response_type: 'code',
      state,
      nonce,
      code_challenge: challenge,
      code_challenge_method: 'S256',
    });
    const target = new URL(config.auth + '/authorize');
    target.search = authorization.search;
    return NextResponse.redirect(target, { headers });
  } catch {
    return new NextResponse('Account sign-in is unavailable.', { status: 503, headers });
  }
}
