export type AuthMode =
  | 'login'
  | 'register'
  | 'verify'
  | 'resend'
  | 'forgot'
  | 'reset'
  | 'two-factor'
  | 'recovery'
  | 'email-change';
export type Credentials = { email: string; password: string };
export type EmailChallenge = { userId: string; token: string };
export class FormError extends Error {}

function value(data: FormData, key: string) {
  const item = data.get(key);
  return typeof item === 'string' ? item : '';
}
function password(value: string, minimum = 15) {
  if (value.length < minimum || value.length > 128 || !value.trim())
    throw new FormError(
      minimum === 1
        ? 'Enter your password (up to 128 characters).'
        : 'Use a password between 15 and 128 characters.',
    );
  return value;
}
export function credentialsFrom(data: FormData, minimum = 15): Credentials {
  const email = value(data, 'email').trim();
  if (!email || email.length > 254 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email))
    throw new FormError('Enter a valid email address.');
  return { email, password: password(value(data, 'password'), minimum) };
}
export function parseChallenge(fragment: string): EmailChallenge | null {
  const params = new URLSearchParams(fragment.replace(/^#/, ''));
  const userId = params.get('userId') ?? '';
  const token = params.get('token') ?? '';
  return /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(userId) &&
    token.length > 0 &&
    token.length <= 4096
    ? { userId, token }
    : null;
}
export function submission(
  mode: AuthMode,
  data: FormData,
  credentials: Credentials | null,
  link: EmailChallenge | null,
) {
  if (mode === 'login' || mode === 'register') {
    const payload = credentialsFrom(data, mode === 'login' ? 1 : 15);
    if (mode === 'login') return { path: 'sessions', payload, next: '/signed-in' };
    if (payload.password !== value(data, 'confirmPassword'))
      throw new FormError('The passwords do not match.');
    const firstName = value(data, 'firstName').trim();
    const lastName = value(data, 'lastName').trim();
    if (!firstName || !lastName || firstName.length > 100 || lastName.length > 100)
      throw new FormError('Enter your first and last name (up to 100 characters each).');
    return {
      path: 'registrations',
      payload: { ...payload, firstName, lastName },
      next: '/verification-email-sent',
    };
  }
  if (mode === 'two-factor' || mode === 'recovery') {
    if (!credentials) throw new FormError('Start again from the sign-in page.');
    const code = value(data, mode === 'two-factor' ? 'authenticationCode' : 'recoveryCode').trim();
    if (mode === 'two-factor' ? !/^[0-9]{6}$/.test(code) : !code || code.length > 32)
      throw new FormError('Enter a valid authentication code.');
    return {
      path: 'sessions',
      payload: {
        ...credentials,
        ...(mode === 'two-factor' ? { twoFactorCode: code } : { recoveryCode: code }),
      },
      next: '/signed-in',
    };
  }
  if (mode === 'forgot' || mode === 'resend') {
    const email = value(data, 'email').trim();
    if (!email || email.length > 254 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email))
      throw new FormError('Enter a valid email address.');
    return {
      path: mode === 'forgot' ? 'password-resets' : 'email-confirmations/resend',
      payload: { email },
      next: mode === 'forgot' ? '/check-email' : '/verification-email-sent',
    };
  }
  const challenge =
    link ??
    parseChallenge(
      new URLSearchParams({
        userId: value(data, 'userId'),
        token: value(data, 'token'),
      }).toString(),
    );
  if (!challenge)
    throw new FormError(
      'Open a valid email link or enter the account ID and verification code from your message.',
    );
  if (mode === 'email-change')
    return { path: 'email-changes/complete', payload: challenge, next: '/account-ready' };
  const newPassword = password(value(data, mode === 'reset' ? 'newPassword' : 'password'));
  if (mode === 'reset' && newPassword !== value(data, 'confirmNewPassword'))
    throw new FormError('The passwords do not match.');
  return {
    path: mode === 'reset' ? 'password-resets/complete' : 'email-confirmations',
    payload: { ...challenge, password: newPassword },
    next: mode === 'reset' ? '/password-updated' : '/account-ready',
  };
}
