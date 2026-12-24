export function allowedOperation(method: string, path: string) {
  return (
    (path === 'preferences/language' && ['GET', 'PUT'].includes(method)) ||
    (path === 'profile' && ['GET', 'PUT'].includes(method)) ||
    (path === 'profile/photo' && ['GET', 'PUT', 'DELETE'].includes(method)) ||
    (path === 'sessions' && ['GET', 'DELETE'].includes(method)) ||
    (/^sessions\/[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i.test(path) &&
      method === 'DELETE') ||
    (path === 'sessions/current' && method === 'DELETE') ||
    (path === 'account' && method === 'GET') ||
    (path === 'mail/preferences' && ['GET', 'PUT'].includes(method)) ||
    (path === 'mfa' && method === 'GET') ||
    ([
      'mfa/setup',
      'mfa/enable',
      'mfa/disable',
      'mfa/recovery-codes',
      'account/freeze',
      'account/deletion',
      'email-changes',
      'password-changes',
    ].includes(path) &&
      method === 'POST')
  );
}
export async function boundedBytes(request: Request | Response, limit: number) {
  if (Number(request.headers.get('content-length') ?? 0) > limit) throw new Error('body_limit');
  const reader = request.body?.getReader();
  if (!reader) return Buffer.alloc(0);
  const chunks: Uint8Array[] = [];
  let length = 0;
  try {
    while (true) {
      const { value, done } = await reader.read();
      if (done) break;
      length += value.byteLength;
      if (length > limit) {
        await reader.cancel();
        throw new Error('body_limit');
      }
      chunks.push(value);
    }
  } finally {
    reader.releaseLock();
  }
  return Buffer.concat(chunks);
}

export async function boundedBody(request: Request | Response, limit: number) {
  return (await boundedBytes(request, limit)).toString('utf8');
}
