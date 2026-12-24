import { createHash, createHmac, randomUUID } from 'node:crypto';
import { isIP } from 'node:net';
import type { NextRequest } from 'next/server';

// This adapter runs only on the server, behind an ingress that overwrites X-Real-IP.
export async function recordSiteVisit(request: NextRequest): Promise<void> {
  const key = process.env.SITE_VISITS_SIGNING_KEY;
  const target = process.env.SITE_VISITS_INGEST_URL;
  if (!key || !target || process.env.SITE_VISITS_TRUST_PROXY !== '1') return;
  if (
    request.method !== 'GET' ||
    request.headers.has('next-router-prefetch') ||
    request.headers.get('purpose') === 'prefetch' ||
    request.headers.get('sec-purpose')?.includes('prefetch') ||
    (!request.headers.get('accept')?.includes('text/html') && request.headers.get('rsc') !== '1')
  )
    return;
  // The exact application host excludes customer menus, preview hosts and health probes.
  if (request.headers.get('host')?.toLowerCase() !== 'auth.huzstudio.com') return;
  const ip = request.headers.get('x-real-ip') ?? '';
  if (!isIP(ip)) return;
  const path = request.nextUrl.pathname;
  if (
    /^\/(?:api|_next|auth|sites|marketing-static|brand)(?:\/|$)/.test(path) ||
    /\.[^/]+$/.test(path)
  )
    return;
  // Only the first static route segment is retained; IDs, codes, queries and fragments are omitted.
  const first = path.split('/')[1];
  const routes = [
    'account-ready',
    'check-email',
    'email-sent',
    'email-verification-expired',
    'email-verified',
    'forgot-password',
    'login',
    'mfa',
    'password-reset-complete',
    'password-reset-sent',
    'password-updated',
    'recovery-code',
    'register',
    'resend-verification',
    'resend-verification-email',
    'reset-password',
    'signed-in',
    'signin',
    'two-factor',
    'verification-email-sent',
    'verification-link-expired',
    'verify-email',
    'verify-email-change',
  ];
  const route = routes.includes(first) ? '/' + first : '/';
  try {
    const url = new URL(target);
    if (
      url.protocol !== 'https:' ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      url.pathname !== '/admin/v1/site-visits/ingest'
    )
      return;
    const secret = Buffer.from(key, 'base64');
    if (secret.length < 32) return;
    const hint = request.headers.get('cf-ipcountry') ?? '';
    const countryCode =
      /^[A-Za-z]{2}$/.test(hint) && !['XX', 'ZZ'].includes(hint.toUpperCase())
        ? hint.toUpperCase()
        : null;
    const body = JSON.stringify({
      id: randomUUID(),
      site: 'auth',
      ipAddress: ip,
      countryCode,
      route,
      userAgent: (request.headers.get('user-agent') ?? '')
        .replace(/[\x00-\x1f\x7f]/g, '')
        .slice(0, 512),
    });
    const time = Math.floor(Date.now() / 1000).toString();
    const hash = createHash('sha256').update(body).digest('hex').toUpperCase();
    const signature = createHmac('sha256', secret)
      .update('huzstudio-site-visit.v1\n' + time + '\n' + hash)
      .digest('hex');
    await fetch(url, {
      method: 'POST',
      body,
      headers: {
        'Content-Type': 'application/json',
        'X-Visit-Time': time,
        'X-Visit-Signature': signature,
      },
      cache: 'no-store',
      redirect: 'error',
      signal: AbortSignal.timeout(1500),
    });
  } catch {
    // Analytics must not interrupt authentication or navigation. Never log the IP or payload.
  }
}
