import { NextRequest, NextResponse } from 'next/server';
import { accountSession } from '@/lib/auth/cookies';
import { validAccountSession } from '@/lib/auth/policy';
import { configuration } from '@/lib/auth/configuration';
import { boundedBytes } from '@/lib/account/proxy-policy';
export const dynamic = 'force-dynamic';
export async function GET(request: NextRequest, context: { params: Promise<{ id?: string[] }> }) {
  const headers = { 'Cache-Control': 'private, no-store' };
  try {
    const session = await accountSession();
    if (!validAccountSession(session)) return new NextResponse(null, { status: 401, headers });
    const id = (await context.params).id;
    if (id && (id.length !== 1 || !/^[1-9][0-9]{0,10}$/.test(id[0])))
      return new NextResponse(null, { status: 404, headers });
    const params = request.nextUrl.searchParams;
    if (
      [...params.keys()].some(
        (key) =>
          !['kind', 'country', 'parentId', 'q', 'after'].includes(key) ||
          params.getAll(key).length !== 1,
      ) ||
      params.toString().length > 512 ||
      (id && params.size)
    )
      return new NextResponse(null, { status: 400, headers });
    const config = configuration();
    const origin = new URL(
      process.env.ACCOUNT_LOCATION_ORIGIN ??
        (config.local ? 'http://127.0.0.1:5302' : config.issuer),
    );
    if (
      origin.username ||
      origin.password ||
      origin.pathname !== '/' ||
      origin.search ||
      origin.hash ||
      (config.local
        ? !['127.0.0.1', 'localhost', '[::1]'].includes(origin.hostname) ||
          !['http:', 'https:'].includes(origin.protocol)
        : origin.protocol !== 'https:')
    )
      throw new Error('Invalid location origin');
    const target = new URL('/locations/v1/entries' + (id ? '/' + id[0] : ''), origin);
    if (!id) {
      target.search = params.toString();
      target.searchParams.set('pageSize', '100');
    }
    const response = await fetch(target, {
      cache: 'no-store',
      redirect: 'manual',
      signal: AbortSignal.timeout(5000),
    });
    if (!response.ok)
      return new NextResponse(null, {
        status: [400, 404, 429].includes(response.status) ? response.status : 503,
        headers,
      });
    if (!response.headers.get('content-type')?.includes('application/json'))
      throw new Error('Invalid response');
    return new NextResponse((await boundedBytes(response, 128 * 1024)).toString('utf8'), {
      headers: { ...headers, 'Content-Type': 'application/json' },
    });
  } catch {
    return new NextResponse(null, { status: 503, headers });
  }
}
