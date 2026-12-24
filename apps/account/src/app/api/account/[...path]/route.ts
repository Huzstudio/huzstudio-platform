import { NextRequest, NextResponse } from 'next/server';
import { accountSession } from '@/lib/auth/cookies';
import { validAccountSession } from '@/lib/auth/policy';
import { configuration } from '@/lib/auth/configuration';
import { accountRequest, profileSnapshot } from '@/lib/account/backend';
import { allowedOperation, boundedBody, boundedBytes } from '@/lib/account/proxy-policy';
const headers = { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' };
export const dynamic = 'force-dynamic';
async function handle(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  const path = (await context.params).path.join('/');
  if (!allowedOperation(request.method, path) || request.nextUrl.search)
    return new NextResponse(null, { status: 404, headers });
  try {
    const config = configuration();
    const write = request.method !== 'GET';
    if (
      write &&
      (request.headers.get('origin') !== config.app ||
        request.headers.get('x-account-request') !== '1')
    )
      return new NextResponse(null, { status: 403, headers });
    const session = await accountSession();
    if (!validAccountSession(session)) return new NextResponse(null, { status: 401, headers });
    const selected: Record<string, string> = {};
    let body: string | undefined;
    if (write) {
      if (!request.headers.get('content-type')?.startsWith('application/json'))
        return new NextResponse(null, { status: 415, headers });
      body = await boundedBody(
        request,
        path === 'profile/photo' && request.method === 'PUT' ? 12 * 1024 * 1024 : 16384,
      );
      selected['Content-Type'] = 'application/json';
      if (request.headers.has('if-match')) selected['If-Match'] = request.headers.get('if-match')!;
      // The profile API uses full replacement. Preserve stored location IDs and optional values
      // that this editor does not own; never clear them on a name-only change.
      if (path === 'profile' && request.method === 'PUT') {
        const input = JSON.parse(body);
        if (
          !input ||
          typeof input !== 'object' ||
          Array.isArray(input) ||
          Object.keys(input).some(
            (key) =>
              ![
                'firstName',
                'lastName',
                'birthDate',
                'phoneNumber',
                'countryId',
                'administrativeAreaId',
                'administrativeDistrictId',
              ].includes(key),
          )
        )
          return new NextResponse(null, { status: 400, headers });
        const { profile } = await profileSnapshot(session.accessToken);
        body = JSON.stringify({
          firstName: profile.firstName,
          lastName: profile.lastName,
          birthDate: profile.birthDate,
          phoneNumber: profile.phoneNumber,
          countryId: profile.countryId,
          administrativeAreaId: profile.administrativeAreaId,
          administrativeDistrictId: profile.administrativeDistrictId,
          ...input,
        });
      }
    }
    const response = await accountRequest(session.accessToken, path, {
      method: request.method,
      headers: selected,
      body,
    });
    if (response.status === 401) session.destroy();
    if (
      response.ok &&
      ([
        'sessions/current',
        'account/freeze',
        'account/deletion',
        'mfa/enable',
        'mfa/disable',
        'mfa/recovery-codes',
        'password-changes',
      ].includes(path) ||
        (path === 'sessions' && request.method === 'DELETE'))
    )
      session.destroy();
    const outgoing = new Headers(headers);
    if (response.headers.has('etag')) outgoing.set('ETag', response.headers.get('etag')!);
    // Never forward upstream cookies, redirects, arbitrary errors or identity headers.
    if (response.status === 204 || response.status === 202)
      return new NextResponse(null, { status: response.status, headers: outgoing });
    if (!response.ok)
      return NextResponse.json(
        { error: 'account_request_failed' },
        {
          status:
            response.status >= 500
              ? 503
              : [400, 401, 403, 404, 412, 413, 428, 429].includes(response.status)
                ? response.status
                : 502,
          headers: outgoing,
        },
      );
    const photo = path === 'profile/photo' && request.method === 'GET';
    if (photo && response.headers.get('content-type') !== 'image/webp')
      throw new Error('Invalid image response');
    if (!photo && !response.headers.get('content-type')?.includes('application/json'))
      throw new Error('Invalid response');
    const data = await boundedBytes(response, photo ? 2 * 1024 * 1024 : 65536);
    if (photo) {
      outgoing.set('Content-Type', 'image/webp');
      return new NextResponse(new Uint8Array(data), { headers: outgoing });
    }
    outgoing.set('Content-Type', 'application/json');
    return new NextResponse(data.toString('utf8'), { status: response.status, headers: outgoing });
  } catch (error) {
    const status =
      error instanceof Error && error.message === 'body_limit'
        ? 413
        : error instanceof SyntaxError
          ? 400
          : 503;
    return NextResponse.json({ error: 'account_request_failed' }, { status, headers });
  }
}
export const GET = handle;
export const PUT = handle;
export const POST = handle;
export const DELETE = handle;
