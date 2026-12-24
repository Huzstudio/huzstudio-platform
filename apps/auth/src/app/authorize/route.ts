import { NextRequest, NextResponse } from 'next/server';
import { cookies } from 'next/headers';
import { getIronSession } from 'iron-session';
import { readSession } from '@/lib/server/session';
import { filteredCookies } from '@/lib/server/proxy-policy';
import {
  ssoConfiguration,
  authorizationIntent,
  validAuthorizationRedirect,
} from '@/lib/server/authorization-policy';

export const dynamic = 'force-dynamic';
type Pending = {
  kind: 'first-party-authorization' | 'account-authorization';
  query: string;
  expiresAt: number;
};
const headers = { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' };

export async function GET(request: NextRequest) {
  try {
    const config = ssoConfiguration(process.env);
    const pending = await getIronSession<Pending>(await cookies(), {
      cookieName: config.local
        ? 'Huzstudio.Auth.Authorization'
        : '__Host-Huzstudio.Auth.Authorization',
      password: config.password,
      ttl: 600,
      cookieOptions: {
        httpOnly: true,
        secure: !config.local,
        sameSite: 'lax',
        path: '/',
        maxAge: 600,
      },
    });
    const explicit = request.nextUrl.search.length > 0;
    const rawParams = explicit
      ? request.nextUrl.searchParams
      : (pending.kind === 'first-party-authorization' ||
            pending.kind === 'account-authorization') &&
          pending.expiresAt &&
          pending.expiresAt > Date.now() &&
          typeof pending.query === 'string'
        ? new URLSearchParams(pending.query)
        : null;
    if (!rawParams) {
      pending.destroy();
      return NextResponse.redirect(config.account + '/auth/login', { headers });
    }
    const intent = authorizationIntent(rawParams, config);
    if (!intent) {
      pending.destroy();
      return new NextResponse('Invalid authorization request.', { status: 400, headers });
    }
    const { params } = intent;
    const session = await readSession(request.headers.get('cookie') ?? '');
    if (session.status === 'unavailable')
      return new NextResponse('Authentication service unavailable.', { status: 503, headers });
    if (session.status === 'anonymous') {
      pending.kind = 'first-party-authorization';
      pending.query = params.toString();
      pending.expiresAt = Date.now() + 600000;
      await pending.save();
      return NextResponse.redirect(
        config.app + (intent.screen === 'register' ? '/register' : '/signin'),
        { headers },
      );
    }
    const selected = filteredCookies(request.headers.get('cookie') ?? '', config.local);
    const response = await fetch(config.backend + '/connect/authorize?' + params.toString(), {
      headers: { Cookie: selected },
      redirect: 'manual',
      cache: 'no-store',
      signal: AbortSignal.timeout(8000),
    });
    const target = response.headers.get('location');
    if (![302, 303].includes(response.status) || !target)
      return new NextResponse('Authorization could not be completed.', { status: 502, headers });
    const location = new URL(target);
    if (!validAuthorizationRedirect(location, params, config))
      return new NextResponse('Invalid authorization response.', { status: 502, headers });
    if (location.searchParams.get('error') === 'login_required') {
      pending.kind = 'first-party-authorization';
      pending.query = params.toString();
      pending.expiresAt = Date.now() + 600000;
      await pending.save();
      return NextResponse.redirect(config.app + '/signin', { headers });
    }
    pending.destroy();
    return NextResponse.redirect(location, { headers });
  } catch {
    return new NextResponse('Authentication service unavailable.', { status: 503, headers });
  }
}
