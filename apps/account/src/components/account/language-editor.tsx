'use client';
import { useState, type FormEvent } from 'react';
import { useRouter } from 'next/navigation';
import { useTranslations } from '@huzstudio/i18n/react';
import type { LanguagePreference } from '@huzstudio/i18n';
import { accountFetch } from '@/lib/account/client';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
export function LanguageEditor({ initial }: { initial: LanguagePreference }) {
  const t = useTranslations();
  const router = useRouter();
  const [language, setLanguage] = useState(initial);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    setSaved(false);
    try {
      await accountFetch('preferences/language', 'PUT', { language });
      setSaved(true);
      router.refresh();
    } catch {
      setError('Dil tercihi kaydedilemedi. Tekrar deneyin.');
    } finally {
      setBusy(false);
    }
  }
  return (
    <form onSubmit={submit} className="flex max-w-[760px] flex-col gap-6" aria-busy={busy}>
      <fieldset disabled={busy} className="flex flex-col gap-4">
        <legend className="mb-4 text-sm font-medium">{t('Dil tercihi')}</legend>
        {(['auto', 'tr', 'en', 'ru'] as const).map((value) => (
          <label key={value} className="flex items-center gap-3 text-sm">
            <input
              type="radio"
              name="language"
              value={value}
              checked={language === value}
              onChange={() => {
                setLanguage(value);
                setSaved(false);
              }}
            />
            <span lang={value === 'auto' ? undefined : value}>
              {value === 'auto'
                ? t('Otomatik (IP ülkesi, ardından tarayıcı dili)')
                : value === 'tr'
                  ? 'Türkçe'
                  : value === 'ru'
                    ? 'Русский'
                    : 'English'}
            </span>
          </label>
        ))}
      </fieldset>
      <p className="text-sm leading-6 text-[var(--muted)]">
        {t(
          'Seçtiğiniz dil otomatik seçimi geçersiz kılar. Otomatik seçim önce IP ülkesini, ülke bulunamazsa tarayıcı dilini kullanır.',
        )}
      </p>
      <Notice error={t(error)} />
      <Notice success={saved ? t('Dil tercihiniz kaydedildi.') : ''} />
      <div>
        <Button disabled={busy}>{busy ? t('Kaydediliyor…') : t('Dili kaydet')}</Button>
      </div>
    </form>
  );
}
