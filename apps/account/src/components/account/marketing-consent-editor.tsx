'use client';
import { useTranslations } from '@huzstudio/i18n/react';
import { useState } from 'react';
import { Notice } from '@/components/ui/notice';
import { accountFetch } from '@/lib/account/client';
/** Explicit, revocable consent for Huzstudio marketing e-mail; account and security mail are unaffected. */
export function MarketingConsentEditor({ initial }: { initial: boolean }) {
  const t = useTranslations();
  const [enabled, setEnabled] = useState(initial);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  async function change(value: boolean) {
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      await accountFetch('mail/preferences', 'PUT', { marketingOptIn: value });
      setEnabled(value);
      setSuccess(
        value
          ? 'Pazarlama e-postalarına izin verdiniz.'
          : 'Pazarlama e-postası izniniz kaldırıldı.',
      );
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'İşlem tamamlanamadı.');
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className="mt-12 max-w-[760px] border-t border-[var(--surface)] pt-8"
      aria-labelledby="consent-title"
    >
      <h2 id="consent-title" className="mb-4 text-lg font-semibold">
        {t('E-posta tercihleri')}
      </h2>
      <label className="flex items-start gap-3 text-sm leading-6">
        <input
          type="checkbox"
          className="mt-1 size-4"
          checked={enabled}
          disabled={busy}
          onChange={(event) => void change(event.target.checked)}
        />
        <span>
          {t('Huzstudio ürün haberleri, kampanya ve duyurularını e-postayla almak istiyorum.')}
          <span className="block text-[var(--muted)]">
            {t(
              'Bu izin isteğe bağlıdır ve her e-postadaki bağlantıyla veya buradan istediğiniz zaman geri alınabilir. Hesap, güvenlik ve ödeme e-postaları bu tercihten bağımsız gönderilir.',
            )}
          </span>
        </span>
      </label>
      <div className="mt-3">
        <Notice error={error} success={success} />
      </div>
    </section>
  );
}
