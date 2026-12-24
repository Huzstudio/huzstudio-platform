'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useState, type FormEvent } from 'react';
import { Field } from '@/components/ui/field';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
import { accountFetch } from '@/lib/account/client';
export function PasswordEditor({ signInUrl }: { signInUrl: string }) {
  const t = useTranslations();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    setError('');
    if (data.get('newPassword') !== data.get('confirmation')) {
      setError(t('Yeni şifreler eşleşmiyor.'));
      return;
    }
    setBusy(true);
    try {
      await accountFetch('password-changes', 'POST', {
        currentPassword: data.get('currentPassword'),
        newPassword: data.get('newPassword'),
      });
      form.reset();
      setSaved(true);
    } catch (error) {
      setError(error instanceof Error ? error.message : t('Şifre değiştirilemedi.'));
    } finally {
      setBusy(false);
    }
  }
  return saved ? (
    <div className="flex flex-col items-start gap-6">
      <Notice success={t('Şifreniz güncellendi ve tüm oturumlarınız kapatıldı.')} />
      <a
        href={signInUrl}
        className="rounded-xl bg-[var(--accent)] px-5 py-3 text-sm font-medium text-white"
      >
        {t('Yeniden giriş yap')}
      </a>
    </div>
  ) : (
    <form onSubmit={submit} className="flex max-w-[760px] flex-col gap-6">
      <Field
        id="current-password"
        name="currentPassword"
        label={t('Mevcut şifre')}
        type="password"
        autoComplete="current-password"
        required
        minLength={15}
        maxLength={128}
      />
      <Field
        id="new-password"
        name="newPassword"
        label={t('Yeni şifre')}
        type="password"
        autoComplete="new-password"
        required
        minLength={15}
        maxLength={128}
        hint={t('15–128 karakter kullanın.')}
      />
      <Field
        id="password-confirmation"
        name="confirmation"
        label={t('Yeni şifreyi tekrar girin')}
        type="password"
        autoComplete="new-password"
        required
        minLength={15}
        maxLength={128}
      />
      <Notice error={error} />
      <Button disabled={busy} className="self-start">
        {busy ? t('Güncelleniyor…') : t('Şifreyi güncelle')}
      </Button>
    </form>
  );
}
