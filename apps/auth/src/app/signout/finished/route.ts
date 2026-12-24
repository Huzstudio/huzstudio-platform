import { NextResponse } from 'next/server';
import { ssoConfiguration } from '@/lib/server/authorization-policy';
export const dynamic = 'force-dynamic';
export async function GET() {
  const config = ssoConfiguration(process.env);
  const dine = config.clients.find((client) => client.scope === 'openid huzstudio.dine');
  return NextResponse.redirect(
    dine ? new URL(dine.callback).origin + '/' : config.app + '/signin',
    {
      headers: { 'Cache-Control': 'private, no-store', 'Referrer-Policy': 'no-referrer' },
    },
  );
}
