import { NextRequest, NextResponse } from 'next/server';
import { cookies } from 'next/headers';
import { ssoConfiguration } from '@/lib/server/authorization-policy';
import { cookieNames } from '@/lib/server/proxy-policy';
import { revokeBrowserSession } from '@/lib/server/signout-policy';

export const dynamic = 'force-dynamic';
const headers = { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' };
export async function POST(request: NextRequest) {
  try {
    const config = ssoConfiguration(process.env);
    const dine = config.clients.find((client) => client.scope === 'openid huzstudio.dine');
    // Native POST from the explicitly registered product only; never an arbitrary return URL.
    if (
      !dine ||
      request.headers.get('origin') !== new URL(dine.callback).origin ||
      request.nextUrl.search
    )
      return new NextResponse(null, { status: 403, headers });
    await revokeBrowserSession(config.backend, request.headers.get('cookie') ?? '', config.local);
    const store = await cookies();
    for (const name of [
      ...cookieNames(config.local),
      config.local ? 'Huzstudio.Auth.Authorization' : '__Host-Huzstudio.Auth.Authorization',
    ])
      store.set(name, '', {
        httpOnly: true,
        secure: !config.local,
        sameSite: 'lax',
        path: '/',
        maxAge: 0,
      });
    return NextResponse.redirect(config.account + '/auth/signed-out', { status: 303, headers });
  } catch {
    return new NextResponse('Sign-out could not be completed. Please try again.', {
      status: 503,
      headers,
    });
  }
}
