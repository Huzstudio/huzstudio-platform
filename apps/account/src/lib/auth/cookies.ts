import 'server-only';
import { cookies } from 'next/headers';
import { getIronSession, type SessionOptions } from 'iron-session';
import { configuration } from './configuration';

export type AccountSession = {
  kind: 'account-session';
  version: 2;
  accessToken: string;
  subject: string;
  expiresAt: number;
};
export type LoginFlow = {
  kind: 'account-flow';
  state: string;
  nonce: string;
  verifier: string;
  expiresAt: number;
};

function options(kind: 'Session' | 'Flow'): SessionOptions {
  const config = configuration();
  const ttl = kind === 'Session' ? 300 : 600;
  return {
    cookieName: config.local ? `Huzstudio.Account.${kind}` : `__Host-Huzstudio.Account.${kind}`,
    password: config.password,
    ttl,
    cookieOptions: {
      httpOnly: true,
      secure: !config.local,
      sameSite: 'lax',
      path: '/',
      maxAge: ttl,
    },
  };
}
export async function accountSession() {
  return getIronSession<AccountSession>(await cookies(), options('Session'));
}
export async function loginFlow() {
  return getIronSession<LoginFlow>(await cookies(), options('Flow'));
}
