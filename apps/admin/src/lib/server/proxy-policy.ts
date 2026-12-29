import { allowedDineSupport } from './dine-support-policy';
export function allowedEndpoint(method: string, path: string): boolean {
  if (allowedDineSupport(method, path)) return true;
  const rules: Record<string, RegExp[]> = {
    GET: [
      /^admin\/v1\/studio\/(tr|en|ru|messages)$/,
      /^admin\/v1\/dine\/billing\/catalog\/(products|commands)$/,
      /^admin\/v1\/site-visits$/,
      /^admin\/v1\/dine\/billing\/businesses\/[0-9a-f-]{36}\/orders\/[0-9a-f-]{36}\/invoice$/i,
      /^admin\/v1\/dine\/billing\/(subscriptions|orders|webhooks|settings|catalog|discounts)$/,
      /^admin\/v1\/dine\/billing\/businesses\/[0-9a-f-]{36}(\/(provider|customer|preview))?$/i,
      /^admin\/v1\/dine\/(businesses|issues|visits|visit-totals)$/,
      /^admin\/v1\/dine\/businesses\/[0-9a-f-]{36}$/i,
      /^admin\/v1\/mail\/(overview|messages)$/,
      /^admin\/v1\/locations\/(entries|source)$/,
      /^admin\/v1\/locations\/entries\/[1-9][0-9]{0,9}$/,
      /^admin\/v1\/users\/[0-9a-f-]{36}\/(security|media|photo)$/i,
      /^admin-auth\/v1\/mfa\/?$/,
      /^admin\/v1\/(users|organizations)\/[0-9a-f-]{36}$/i,
      /^admin\/v1\/(organizations|products)$/,
      /^admin\/v1\/products\/[a-z][a-z0-9-]{1,63}$/,
      /^admin\/v1\/operations\/(logs|requests|duration|metrics|endpoints|alerts|alert-history|health)$/,
      /^admin-auth\/v1\/(csrf|challenge|me|sessions)$/,
      /^admin\/v1\/(overview|permissions|capabilities|administrators|roles|audit-events|users)$/,
      /^admin\/v1\/(administrators|roles)\/[0-9a-f-]{36}$/i,
    ],
    POST: [
      /^admin\/v1\/dine\/billing\/catalog\/(preview|commands)$/,
      /^admin\/v1\/dine\/billing\/catalog\/commands\/[0-9a-f-]{36}\/reconcile$/i,
      /^admin\/v1\/dine\/billing\/businesses\/[0-9a-f-]{36}\/commands\/[0-9a-f-]{36}\/reconcile$/i,
      /^admin\/v1\/dine\/billing\/businesses\/[0-9a-f-]{36}\/commands$/i,
      /^admin\/v1\/mail\/messages$/,
      /^admin\/v1\/mail\/messages\/[0-9a-f-]{36}\/(retry|cancel)$/i,
      /^admin-auth\/v1\/mfa\/(setup|enable|disable|recovery-codes)$/,
      /^admin\/v1\/(organizations|products)$/,
      /^admin\/v1\/users\/[0-9a-f-]{36}\/sessions\/revoke$/i,
      /^admin-auth\/v1\/(sessions|invitations\/accept|password-resets|password-resets\/complete|password-changes)$/,
      /^admin\/v1\/(administrators|roles)$/,
      /^admin\/v1\/administrators\/[0-9a-f-]{36}\/invitations$/i,
    ],
    PUT: [
      /^admin\/v1\/studio\/(tr|en|ru)$/,
      /^admin\/v1\/locations\/entries\/[1-9][0-9]{0,9}\/status$/,
      /^admin\/v1\/users\/[0-9a-f-]{36}\/(profile|status)$/i,
      /^admin\/v1\/organizations\/[0-9a-f-]{36}$/i,
      /^admin\/v1\/organizations\/[0-9a-f-]{36}\/members\/[0-9a-f-]{36}$/i,
      /^admin\/v1\/organizations\/[0-9a-f-]{36}\/products\/[a-z][a-z0-9-]{1,63}$/,
      /^admin\/v1\/products\/[a-z][a-z0-9-]{1,63}$/,
      /^admin\/v1\/administrators\/[0-9a-f-]{36}\/(roles|status)$/i,
      /^admin\/v1\/roles\/[0-9a-f-]{36}\/permissions$/i,
    ],
    DELETE: [
      /^admin\/v1\/users\/[0-9a-f-]{36}\/photo$/i,
      /^admin\/v1\/organizations\/[0-9a-f-]{36}\/members\/[0-9a-f-]{36}$/i,
      /^admin\/v1\/organizations\/[0-9a-f-]{36}\/products\/[a-z][a-z0-9-]{1,63}$/,
      /^admin-auth\/v1\/sessions(\/[0-9a-f-]{36})?$/i,
      /^admin\/v1\/roles\/[0-9a-f-]{36}$/i,
    ],
  };
  return (rules[method] ?? []).some((rule) => rule.test(path));
}
export function cookieNames(local: boolean): string[] {
  return local
    ? ['Huzstudio.Admin.LocalSession', 'Huzstudio.Admin.LocalCsrf']
    : ['__Host-Huzstudio.Admin.Session', '__Host-Huzstudio.Admin.Csrf'];
}
export function filteredCookies(value: string, local: boolean): string {
  const names = cookieNames(local);
  return value
    .split(';')
    .map((part) => part.trim())
    .filter((part) => names.includes(part.split('=', 1)[0]))
    .join('; ');
}
export function validOrigin(origin: string | null, expected: string): boolean {
  return origin === expected;
}
export async function readBounded(
  stream: ReadableStream<Uint8Array> | null,
  maximum: number,
): Promise<Uint8Array> {
  if (!stream) return new Uint8Array();
  const reader = stream.getReader();
  const chunks: Uint8Array[] = [];
  let size = 0;
  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      size += value.byteLength;
      if (size > maximum) {
        await reader.cancel();
        throw new Error('Body limit exceeded');
      }
      chunks.push(value);
    }
  } finally {
    reader.releaseLock();
  }
  const result = new Uint8Array(size);
  let offset = 0;
  for (const chunk of chunks) {
    result.set(chunk, offset);
    offset += chunk.byteLength;
  }
  return result;
}
