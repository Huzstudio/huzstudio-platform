'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useState, type FormEvent } from 'react';
import { Field } from '@/components/ui/field';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
import { accountFetch } from '@/lib/account/client';
export function EmailEditor({ email }: { email: string }) {
  const t = useTranslations();
  const [editing, setEditing] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      await accountFetch('email-changes', 'POST', {
        email: data.get('email'),
        password: data.get('password'),
      });
      form.reset();
      setSuccess(
        t(
          'Yeni e-posta adresinize doğrulama bağlantısı gönderdik. Doğrulanana kadar mevcut adresiniz geçerli.',
        ),
      );
      setEditing(false);
    } catch (error) {
      setError(error instanceof Error ? error.message : t('İşlem tamamlanamadı.'));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section aria-labelledby="email-title" className="mt-12 border-t border-[var(--surface)] pt-8">
      <h2 id="email-title" className="mb-6 text-lg font-semibold">
        {t('Hesap e-postası')}
      </h2>
      <div className="flex items-end gap-3">
        <Field
          id="current-email"
          label={t('E-posta adresi')}
          value={email}
          readOnly
          type="email"
          className="flex-1"
        />
        <Button
          tone="secondary"
          type="button"
          onClick={() => {
            setEditing(!editing);
            setError('');
          }}
        >
          {editing ? t('Vazgeç') : t('Değiştir')}
        </Button>
      </div>
      <p className="mt-3 text-xs leading-5 text-[var(--muted)]">
        {t('Huzstudio hesabınıza giriş yaptığınız doğrulanmış adresiniz.')}
      </p>
      {editing && (
        <form onSubmit={submit} className="mt-6 flex flex-col gap-6">
          <Field
            id="new-email"
            label={t('Yeni e-posta adresi')}
            name="email"
            type="email"
            autoComplete="email"
            required
            maxLength={254}
          />
          <Field
            id="email-password"
            label={t('Mevcut şifre')}
            name="password"
            type="password"
            autoComplete="current-password"
            required
            minLength={15}
            maxLength={128}
          />
          <Button disabled={busy} className="self-start">
            {busy ? t('Gönderiliyor…') : t('Doğrulama bağlantısı gönder')}
          </Button>
        </form>
      )}
      <div className="mt-4">
        <Notice error={error} success={success} />
      </div>
    </section>
  );
}
