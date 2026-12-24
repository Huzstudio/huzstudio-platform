'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useState } from 'react';
import { accountFetch } from '@/lib/account/client';
import { Icon } from '@/components/ui/icon';
import { Notice } from '@/components/ui/notice';

export function SignOutButton({ signInUrl }: { signInUrl: string }) {
  const t = useTranslations();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function signOut() {
    setBusy(true);
    setError('');
    try {
      await accountFetch('sessions/current', 'DELETE');
      window.location.assign(signInUrl);
    } catch (error) {
      setError(error instanceof Error ? error.message : t('Oturum kapatılamadı.'));
      setBusy(false);
    }
  }

  return (
    <div>
      <button
        type="button"
        aria-label={t('Çıkış yap')}
        aria-describedby="sign-out-description"
        aria-busy={busy}
        disabled={busy}
        onClick={() => void signOut()}
        className="group flex min-h-28 w-full items-center gap-5 rounded-3xl px-5 py-7 text-left transition-colors hover:bg-[var(--surface)] focus-visible:bg-[var(--surface)] disabled:cursor-not-allowed disabled:opacity-50 sm:gap-8 sm:px-8"
      >
        <Icon name="sign-out" className="shrink-0 text-[var(--accent)]" />
        <span className="flex-1">
          <span className="block text-lg font-semibold tracking-tight">
            {busy ? t('Çıkış yapılıyor…') : t('Çıkış yap')}
          </span>
          <span
            id="sign-out-description"
            className="mt-2 block text-sm leading-6 text-[var(--muted)]"
          >
            {t('Hesabınızdan güvenli şekilde çıkış yapın.')}
          </span>
        </span>
        <Icon name="arrow" className="h-5 w-5 shrink-0 text-[var(--muted)]" />
      </button>
      <Notice error={error} />
    </div>
  );
}
