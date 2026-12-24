import { NextRequest, NextResponse } from 'next/server';
import { backendRequest, configuration } from '@/lib/server/backend';
import { allowedCookie, allowedEndpoint, readBounded } from '@/lib/server/proxy-policy';

export const dynamic = 'force-dynamic';
const noStore = { 'Cache-Control': 'private, no-store' };
function failure(status: number) {
  return NextResponse.json({ status }, { status, headers: noStore });
}

async function handle(request: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  const path = (await context.params).path.join('/');
  if (!allowedEndpoint(request.method, path)) return failure(404);
  let config;
  try {
    config = configuration();
  } catch {
    return failure(503);
  }
  if (request.headers.has('authorization')) return failure(401);
  if (request.nextUrl.search) return failure(400);
  const write = request.method !== 'GET';
  if (write && request.headers.get('origin') !== config.app) return failure(403);
  if (
    write &&
    request.body &&
    request.headers.get('content-type')?.split(';')[0].trim() !== 'application/json'
  )
    return failure(415);
  const challenge = request.headers.get('x-turnstile-token');
  if (challenge && challenge.length > 2048) return failure(400);
  let body: Uint8Array | undefined = undefined;
  try {
    body = write ? await readBounded(request.body, 16384) : undefined;
  } catch {
    return failure(413);
  }
  const headers = new Headers();
  for (const name of ['content-type', 'x-csrf-token', 'x-turnstile-token']) {
    const value = request.headers.get(name);
    if (value) headers.set(name, value);
  }
  try {
    const upstream = await backendRequest(path, request.headers.get('cookie') ?? '', {
      method: request.method,
      headers,
      body: body?.length ? Buffer.from(body) : undefined,
      signal: request.signal,
    });
    if (upstream.status >= 300 && upstream.status < 400) return failure(502);
    const bytes = await readBounded(upstream.body, 65536);
    if (
      bytes.length &&
      !upstream.headers.get('content-type')?.includes('application/json') &&
      !upstream.headers.get('content-type')?.includes('application/problem+json')
    )
      return failure(502);
    const outgoing = new Headers(noStore);
    if (bytes.length) outgoing.set('Content-Type', 'application/json; charset=utf-8');
    for (const name of ['retry-after', 'x-trace-id']) {
      const value = upstream.headers.get(name);
      if (value) outgoing.set(name, value);
    }
    for (const cookie of upstream.headers.getSetCookie()) {
      if (allowedCookie(cookie, config.local)) outgoing.append('Set-Cookie', cookie);
    }
    return new NextResponse(bytes.length ? Buffer.from(bytes) : null, {
      status: upstream.status,
      headers: outgoing,
    });
  } catch {
    return failure(503);
  }
}

export { handle as GET, handle as POST, handle as DELETE };
