export class AuthError extends Error {
  public status: number;
  public code?: string;
  constructor(status: number, code?: string) {
    super(
      status === 401
        ? 'The email, password or authentication code is invalid. Verify your email before signing in.'
        : status === 429
          ? 'Too many attempts. Please wait before trying again.'
          : status === 400
            ? 'Check your details and verification code, then try again. The link may have expired.'
            : status === 403
              ? 'Your request could not be verified. Refresh this page and try again.'
              : 'The authentication service is unavailable. Please try again.',
    );
    this.status = status;
    this.code = code;
  }
}

export async function authRead(path: 'challenge' | 'profile', signal?: AbortSignal) {
  const response = await fetch(`/api/auth/v1/${path}`, {
    cache: 'no-store',
    credentials: 'same-origin',
    signal: signal
      ? AbortSignal.any([signal, AbortSignal.timeout(10000)])
      : AbortSignal.timeout(10000),
  });
  if (!response.ok) throw new AuthError(response.status);
  return response.json();
}

export async function authWrite(path: string, data?: unknown, turnstile?: string, method = 'POST') {
  const csrf = await fetch('/api/auth/v1/csrf', {
    cache: 'no-store',
    credentials: 'same-origin',
    signal: AbortSignal.timeout(10000),
  });
  if (!csrf.ok) throw new AuthError(csrf.status);
  const { token } = await csrf.json();
  if (typeof token !== 'string' || !token) throw new AuthError(503);
  const response = await fetch(`/api/auth/v1/${path}`, {
    method,
    credentials: 'same-origin',
    cache: 'no-store',
    signal: AbortSignal.timeout(12000),
    headers: {
      'Content-Type': 'application/json',
      'X-CSRF-Token': token,
      ...(turnstile ? { 'X-Turnstile-Token': turnstile } : {}),
    },
    body: data === undefined ? undefined : JSON.stringify(data),
  });
  if (!response.ok) {
    const result =
      response.status === 409 && path === 'sessions'
        ? await response.json().catch(() => null)
        : null;
    throw new AuthError(
      response.status,
      result?.code === 'two_factor_required' ? result.code : undefined,
    );
  }
}

export function authMessage(error: unknown) {
  return error instanceof AuthError
    ? error.message
    : 'The authentication service is unavailable. Please try again.';
}
