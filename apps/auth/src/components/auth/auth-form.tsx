'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import {
  createContext,
  useContext,
  useEffect,
  useRef,
  useState,
  type FormEvent,
  type ReactNode,
} from 'react';
import { useRouter } from 'next/navigation';
import { AuthScreen } from './auth-screen';
import { Button } from './button';
import { Link } from './link';
import { InputGroup } from './input-group';
import { TurnstileChallenge } from './turnstile-challenge';
import { useLoginFlow } from './login-flow-provider';
import { AuthError, authMessage, authWrite } from '@/lib/auth/client';
import {
  credentialsFrom,
  FormError,
  parseChallenge,
  submission,
  type AuthMode,
  type EmailChallenge,
} from '@/lib/auth/submission';

const actions: Record<AuthMode, string> = {
  login: 'public_login',
  register: 'public_register',
  verify: 'public_email_confirm',
  resend: 'public_email_resend',
  forgot: 'public_password_reset',
  reset: 'public_password_complete',
  'two-factor': 'public_login',
  recovery: 'public_login',
  'email-change': '',
};
const FormState = createContext<{
  busy: boolean;
  error: string;
  token: string | null;
  setToken: (token: string | null) => void;
  revision: number;
  mode: AuthMode;
  challenge: EmailChallenge | null;
  loaded: boolean;
} | null>(null);
function useAuthForm() {
  const state = useContext(FormState);
  if (!state) throw new Error('AuthForm is required');
  return state;
}

export function AuthForm({ mode, children }: { mode: AuthMode; children: ReactNode }) {
  const t = useTranslations();
  const router = useRouter();
  const flow = useLoginFlow();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [token, setToken] = useState<string | null>(mode === 'email-change' ? '' : null);
  const [revision, setRevision] = useState(0);
  const [challenge, setChallenge] = useState<EmailChallenge | null>(null);
  const [loaded, setLoaded] = useState(false);
  const pending = useRef(false);
  const finished = useRef(false);
  const captured = useRef(false);
  useEffect(() => {
    if (captured.current) return;
    captured.current = true;
    const linked = ['verify', 'reset', 'email-change'].includes(mode)
      ? parseChallenge(window.location.hash)
      : null;
    if (window.location.hash) window.history.replaceState(null, '', window.location.pathname);
    queueMicrotask(() => {
      setChallenge(linked);
      setLoaded(true);
    });
  }, [mode]);
  useEffect(() => {
    if ((mode === 'two-factor' || mode === 'recovery') && !flow.credentials && !finished.current)
      router.replace('/signin');
  }, [mode, flow.credentials, router]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pending.current) return;
    const data = new FormData(event.currentTarget);
    setError('');
    try {
      if (token === null)
        throw new FormError(t('Complete the security verification before continuing.'));
      const request = submission(mode, data, flow.credentials, challenge);
      pending.current = true;
      setBusy(true);
      await authWrite(request.path, request.payload, token);
      finished.current = true;
      flow.remember(null);
      if (request.next === '/signed-in') window.location.assign(request.next);
      else router.replace(request.next);
    } catch (error) {
      if (
        mode === 'login' &&
        error instanceof AuthError &&
        error.status === 409 &&
        error.code === 'two_factor_required'
      ) {
        flow.remember(credentialsFrom(data, 1));
        router.replace('/two-factor');
        return;
      }
      setError(error instanceof FormError ? error.message : authMessage(error));
    } finally {
      if (pending.current && !finished.current) {
        if (mode !== 'email-change') setToken(null);
        setRevision((value) => value + 1);
        setBusy(false);
        pending.current = false;
      }
    }
  }
  return (
    <AuthScreen>
      <FormState.Provider
        value={{ busy, error, token, setToken, revision, mode, challenge, loaded }}
      >
        <form
          className="flex w-full flex-col items-center gap-6"
          onSubmit={submit}
          aria-busy={busy}
        >
          {children}
        </form>
      </FormState.Provider>
    </AuthScreen>
  );
}

export function SubmitButton({ children }: { children: ReactNode }) {
  const t = useTranslations();
  const state = useAuthForm();
  return (
    <div className="flex w-full flex-col items-center gap-4">
      {actions[state.mode] && (
        <TurnstileChallenge
          action={actions[state.mode]}
          revision={state.revision}
          onChange={state.setToken}
        />
      )}
      {state.error && (
        <p role="alert" className="w-full text-center text-[13px] leading-[18px] text-[#6E6E73]">
          {t(state.error)}
        </p>
      )}
      {state.error && state.mode === 'verify' && (
        <Link href="/resend-verification-email">{t('Request a new verification link')}</Link>
      )}
      <Button
        type="submit"
        disabled={state.busy || state.token === null}
        className="disabled:cursor-wait"
      >
        {state.busy ? t('Please wait…') : children}
      </Button>
    </div>
  );
}

export function ChallengeFields() {
  const t = useTranslations();
  const { challenge, loaded } = useAuthForm();
  if (!loaded || challenge) return null;
  return (
    <>
      <InputGroup
        label={t('Account ID')}
        inputProps={{
          id: 'user-id',
          name: 'userId',
          required: true,
          maxLength: 36,
          autoComplete: 'off',
        }}
      />
      <InputGroup
        label={t('Verification code')}
        inputProps={{
          id: 'verification-token',
          name: 'token',
          type: 'password',
          required: true,
          maxLength: 4096,
          autoComplete: 'off',
        }}
      />
    </>
  );
}
