import { allowedDineSupport, dineSupportBodyLimit } from '@/lib/server/dine-support-policy';
import { NextRequest, NextResponse } from 'next/server';
import { backendRequest, configuration } from '@/lib/server/backend';
import { allowedEndpoint, cookieNames, readBounded, validOrigin } from '@/lib/server/proxy-policy';
export const dynamic = 'force-dynamic';
async function handle(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  const path = (await context.params).path.join('/');
  if (!allowedEndpoint(request.method, path)) return new NextResponse(null, { status: 404 });
  let config;
  try {
    config = configuration();
  } catch {
    return NextResponse.json({ title: 'Yönetim bağlantısı yapılandırılmamış.' }, { status: 503 });
  }
  const write = request.method !== 'GET';
  if (write && !validOrigin(request.headers.get('origin'), config.app))
    return new NextResponse(null, { status: 403 });
  if (request.headers.has('authorization')) return new NextResponse(null, { status: 401 });
  if (request.nextUrl.search.length > 8192) return new NextResponse(null, { status: 400 });
  if (write && request.body && !request.headers.get('content-type')?.startsWith('application/json'))
    return new NextResponse(null, { status: 415 });
  let body: Uint8Array | undefined;
  try {
    body = write
      ? await readBounded(
          request.body,
          allowedDineSupport(request.method, path) ? dineSupportBodyLimit(path) : 16384,
        )
      : undefined;
  } catch {
    return new NextResponse(null, { status: 413 });
  }
  const challengeToken = request.headers.get('x-turnstile-token');
  if (challengeToken && challengeToken.length > 2048)
    return new NextResponse(null, { status: 400 });
  const headers = new Headers();
  for (const name of ['content-type', 'x-csrf-token', 'if-match', 'x-turnstile-token']) {
    const value = request.headers.get(name);
    if (value) headers.set(name, value);
  }
  try {
    const upstream = await backendRequest(
      path + request.nextUrl.search,
      request.headers.get('cookie') ?? '',
      {
        method: request.method,
        headers,
        body: body?.length ? Buffer.from(body) : undefined,
        signal: request.signal,
      },
    );
    if (upstream.status >= 300 && upstream.status < 400)
      return new NextResponse(null, { status: 502 });
    const invoice =
      request.method === 'GET' &&
      /^admin\/v1\/dine\/billing\/businesses\/[0-9a-f-]{36}\/orders\/[0-9a-f-]{36}\/invoice$/i.test(
        path,
      );
    const bytes = await readBounded(
      upstream.body,
      invoice
        ? 10 * 1024 * 1024
        : allowedDineSupport(request.method, path)
          ? 8 * 1024 * 1024
          : 1048576,
    );
    const outgoing = new Headers({ 'Cache-Control': 'private, no-store' });
    for (const name of ['etag', 'x-trace-id', 'retry-after']) {
      const value = upstream.headers.get(name);
      if (value) outgoing.set(name, value);
    }
    if (bytes.length) {
      const photo =
        request.method === 'GET' &&
        (/^admin\/v1\/users\/[0-9a-f-]{36}\/photo$/i.test(path) ||
          (allowedDineSupport('GET', path) && /\/assets\/(preview|content)$/.test(path)));
      if (photo && upstream.ok) {
        if (
          upstream.headers.get('content-type') !== 'image/webp' ||
          bytes.length > (allowedDineSupport('GET', path) ? 8 * 1024 * 1024 : 262144)
        )
          return new NextResponse(null, { status: 502, headers: outgoing });
        outgoing.set('Content-Type', 'image/webp');
        outgoing.set('X-Content-Type-Options', 'nosniff');
      } else if (invoice && upstream.ok) {
        if (
          upstream.headers.get('content-type') !== 'application/pdf' ||
          Buffer.from(bytes).subarray(0, 5).toString('ascii') !== '%PDF-'
        )
          return new NextResponse(null, { status: 502, headers: outgoing });
        outgoing.set('Content-Type', 'application/pdf');
        outgoing.set('X-Content-Type-Options', 'nosniff');
        outgoing.set('Content-Disposition', 'attachment; filename="invoice.pdf"');
      } else outgoing.set('Content-Type', 'application/json; charset=utf-8');
    }
    for (const cookie of upstream.headers.getSetCookie()) {
      const name = cookie.slice(0, cookie.indexOf('='));
      if (
        cookieNames(config.local).includes(name) &&
        !/;\s*domain=/i.test(cookie) &&
        /;\s*httponly/i.test(cookie)
      )
        outgoing.append('Set-Cookie', cookie);
    }
    return new NextResponse(bytes.length ? Buffer.from(bytes) : null, {
      status: upstream.status,
      headers: outgoing,
    });
  } catch {
    return NextResponse.json(
      { title: 'Yönetim servisine şu anda ulaşılamıyor.' },
      { status: 503, headers: { 'Cache-Control': 'no-store' } },
    );
  }
}
export { handle as GET, handle as POST, handle as PUT, handle as DELETE };
