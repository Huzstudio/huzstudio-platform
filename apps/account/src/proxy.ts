import { NextResponse, type NextRequest, type NextFetchEvent } from 'next/server';
import { recordSiteVisit } from './lib/analytics/site-visits';

export function proxy(request: NextRequest, event: NextFetchEvent) {
  event.waitUntil(recordSiteVisit(request));
  return NextResponse.next();
}

export const config = { matcher: ['/((?!api/|_next/|favicon.ico).*)'] };
