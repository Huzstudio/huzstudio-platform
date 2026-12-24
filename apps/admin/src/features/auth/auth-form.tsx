'use client';
import { TurnstileChallenge } from '@/components/turnstile-challenge';
import { useState } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { Checkbox } from '@cloudflare/kumo/components/checkbox';
import { Choice } from '@/components/choice';
import { ApiError } from '@/lib/api/client';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { Feedback } from '@/components/feedback';
import { message, write } from '@/lib/api/client';
export function AuthForm({ mode }: { mode: 'login' | 'forgot' | 'reset' | 'activate' }) {
  const [turnstile, setTurnstile] = useState<string | null>(null);
  const [revision, setRevision] = useState(0);
  const action = {
    login: 'admin_login',
    forgot: 'admin_password_reset',
    reset: 'admin_password_complete',
    activate: 'admin_invitation_accept',
  }[mode];
  const [factor, setFactor] = useState(false);
  const [factorKind, setFactorKind] = useState('twoFactorCode');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const router = useRouter();
  const challenge = mode === 'reset' || mode === 'activate';
  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || turnstile === null) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      const payload =
        mode === 'login'
          ? {
              email: data.get('email'),
              password: data.get('password'),
              ...(factor ? { [factorKind]: data.get('factor') } : {}),
            }
          : mode === 'forgot'
            ? { email: data.get('email') }
            : {
                userId: data.get('userId'),
                token: data.get('token'),
                password: data.get('password'),
              };
      const path =
        mode === 'login'
          ? 'sessions'
          : mode === 'forgot'
            ? 'password-resets'
            : mode === 'reset'
              ? 'password-resets/complete'
              : 'invitations/accept';
      await write('admin-auth/v1/' + path, 'POST', payload, undefined, turnstile);
      if (mode === 'login') {
        router.replace('/');
        router.refresh();
      } else {
        form.reset();
        setSuccess(
          mode === 'forgot'
            ? 'Adresiniz etkin bir yönetici hesabına aitse kurtarma mesajı gönderilecek.'
            : 'Parolanız kaydedildi. Şimdi giriş yapabilirsiniz.',
        );
      }
    } catch (error) {
      setError(
        mode === 'login' && error instanceof ApiError && error.status === 401
          ? 'Giriş bilgileri veya doğrulama kodu geçersiz.'
          : message(error),
      );
    } finally {
      setTurnstile(null);
      setRevision((value) => value + 1);
      setBusy(false);
    }
  }
  return (
    <form onSubmit={submit} className="space-y-5">
      {!challenge && (
        <Input
          label="E-posta adresi"
          name="email"
          type="email"
          autoComplete="username"
          required
          maxLength={254}
          className="w-full"
          placeholder="ad@huzstudio.com"
        />
      )}
      {challenge && (
        <>
          <Input label="Hesap kimliği" name="userId" required maxLength={36} className="w-full" />
          <Input
            label="Doğrulama kodu"
            name="token"
            type="password"
            autoComplete="off"
            required
            maxLength={4096}
            className="w-full"
          />
        </>
      )}
      {mode !== 'forgot' && (
        <Input
          label={challenge ? 'Yeni parola' : 'Parola'}
          name="password"
          type="password"
          autoComplete={challenge ? 'new-password' : 'current-password'}
          required
          minLength={15}
          maxLength={128}
          className="w-full"
          description={challenge ? 'En az 15 karakter kullanın.' : undefined}
        />
      )}
      {mode === 'login' && (
        <div className="space-y-3">
          <Checkbox
            label="İki adımlı doğrulama kullanıyorum"
            checked={factor}
            onCheckedChange={(value) => setFactor(Boolean(value))}
          />
          {factor && (
            <>
              <Choice
                label="Doğrulama yöntemi"
                value={factorKind}
                onChange={setFactorKind}
                options={[
                  { value: 'twoFactorCode', label: 'Doğrulayıcı kodu' },
                  { value: 'recoveryCode', label: 'Kurtarma kodu' },
                ]}
              />
              <Input
                key={factorKind}
                label={factorKind === 'recoveryCode' ? 'Kurtarma kodu' : 'Doğrulayıcı kodu'}
                name="factor"
                type="password"
                autoComplete="one-time-code"
                required
                maxLength={32}
              />
            </>
          )}
        </div>
      )}
      <TurnstileChallenge action={action} revision={revision} onChange={setTurnstile} />
      <Feedback>{error}</Feedback>
      <Feedback success>{success}</Feedback>
      <Button
        type="submit"
        variant="primary"
        disabled={busy || turnstile === null}
        className="w-full"
      >
        {busy
          ? 'İşleniyor…'
          : mode === 'login'
            ? 'Giriş yap'
            : mode === 'forgot'
              ? 'Kurtarma mesajı gönder'
              : mode === 'activate'
                ? 'Daveti kabul et'
                : 'Parolayı kaydet'}
      </Button>
      <div className="flex justify-between gap-4 text-sm text-kumo-link">
        {mode === 'login' ? (
          <>
            <Link href="/forgot-password">Parolamı unuttum</Link>
            <Link href="/activate">Davetim var</Link>
          </>
        ) : (
          <Link href="/login">Girişe dön</Link>
        )}
      </div>
      {mode === 'forgot' && (
        <Link href="/reset-password" className="block text-sm text-kumo-link">
          Kurtarma kodum var
        </Link>
      )}
    </form>
  );
}
