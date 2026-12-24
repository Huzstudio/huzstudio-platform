'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useState, type FormEvent } from 'react';
import { accountFetch } from '@/lib/account/client';
import { Field } from '@/components/ui/field';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
type Status = { enabled: boolean; recoveryCodesLeft: number };
type Setup = { sharedKey: string; authenticatorUri: string; expiresAt: string };
export function MfaEditor({ initial, signInUrl }: { initial: Status; signInUrl: string }) {
  const t = useTranslations();
  const [operation, setOperation] = useState<
    'setup' | 'enable' | 'disable' | 'recovery-codes' | null
  >(null);
  const [setup, setSetup] = useState<Setup | null>(null);
  const [codes, setCodes] = useState<string[]>([]);
  const [finished, setFinished] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    setError('');
    setBusy(true);
    try {
      const response = await accountFetch('mfa/' + operation, 'POST', {
        currentPassword: data.get('password'),
        code: data.get('code') || null,
        recoveryCode: data.get('recoveryCode') || null,
      });
      form.reset();
      if (operation === 'setup') {
        setSetup(await response.json());
        setOperation('enable');
      } else {
        if (operation !== 'disable') setCodes((await response.json()).recoveryCodes);
        setSetup(null);
        setOperation(null);
        setFinished(true);
      }
    } catch (error) {
      setError(error instanceof Error ? error.message : t('İşlem tamamlanamadı.'));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      aria-labelledby="mfa-title"
      className="mt-12 max-w-[760px] border-t border-[var(--surface)] pt-8"
    >
      <h2 id="mfa-title" className="mb-3 text-lg font-semibold">
        {t('İki adımlı doğrulama')}
      </h2>
      <p className="mb-6 text-sm leading-6 text-[var(--muted)]">
        {initial.enabled
          ? t('Etkin. Kalan kurtarma kodu: {count}.', { count: initial.recoveryCodesLeft })
          : t(
              'İsteğe bağlıdır. Doğrulayıcı uygulamanızdaki tek kullanımlık kodla hesabınızı koruyun.',
            )}
      </p>
      {!finished && !operation && (
        <div className="flex flex-wrap gap-3">
          {initial.enabled ? (
            <>
              <Button type="button" tone="secondary" onClick={() => setOperation('recovery-codes')}>
                {t('Kurtarma kodlarını yenile')}
              </Button>
              <Button type="button" tone="secondary" onClick={() => setOperation('disable')}>
                {t('İki adımlı doğrulamayı kapat')}
              </Button>
            </>
          ) : (
            <Button type="button" tone="secondary" onClick={() => setOperation('setup')}>
              {t('İki adımlı doğrulamayı kur')}
            </Button>
          )}
        </div>
      )}
      {setup && (
        <div className="mb-6 rounded-2xl bg-[var(--surface)] p-5">
          <p className="mb-3 text-sm leading-6">
            {t(
              'Bu anahtarı doğrulayıcı uygulamanıza elle ekleyin. Ardından uygulamanın ürettiği kodu girin. Anahtar 10 dakika geçerlidir.',
            )}
          </p>
          <code className="block break-all rounded-lg bg-white p-3 text-sm select-all">
            {setup.sharedKey}
          </code>
          <p className="mt-3 text-xs text-[var(--muted)]">
            {t('Hesap adı: Huzstudio · Algoritma: SHA1 · 6 hane · 30 saniye')}
          </p>
        </div>
      )}
      {operation && (
        <form key={operation} onSubmit={submit} className="flex flex-col gap-6">
          <Field
            id="mfa-password"
            label={t('Mevcut şifre')}
            name="password"
            type="password"
            autoComplete="current-password"
            required
            minLength={15}
            maxLength={128}
          />
          {operation !== 'setup' && (
            <>
              <Field
                id="mfa-code"
                label={t('Doğrulama kodu')}
                name="code"
                autoComplete="one-time-code"
                inputMode="numeric"
                pattern="[0-9]{6}"
                maxLength={6}
                required={operation === 'enable'}
              />
              {operation !== 'enable' && (
                <Field
                  id="mfa-recovery"
                  label={t('Veya kurtarma kodu')}
                  name="recoveryCode"
                  autoComplete="off"
                  maxLength={32}
                  hint={t('Doğrulama kodu veya kurtarma kodundan yalnız birini girin.')}
                />
              )}
            </>
          )}
          <p className="text-xs leading-5 text-[var(--muted)]">
            {operation === 'setup'
              ? t('Kurulum bu adımda etkinleşmez; doğrulama koduyla onaylamanız gerekir.')
              : t(
                  'Bu işlemden sonra tüm oturumlarınız kapatılır. Yeni kurtarma kodları üretilirse eskileri geçersiz olur.',
                )}
          </p>
          <Notice error={error} />
          <div className="flex flex-wrap gap-3">
            <Button disabled={busy}>
              {busy
                ? t('İşleniyor…')
                : operation === 'setup'
                  ? t('Kurulum anahtarı oluştur')
                  : operation === 'enable'
                    ? t('Doğrula ve etkinleştir')
                    : operation === 'disable'
                      ? t('Doğrulamayı kapat ve çıkış yap')
                      : t('Yeni kurtarma kodları oluştur')}
            </Button>
            <Button
              type="button"
              tone="secondary"
              disabled={busy}
              onClick={() => {
                setOperation(null);
                setSetup(null);
                setError('');
              }}
            >
              {t('Vazgeç')}
            </Button>
          </div>
        </form>
      )}
      {finished && (
        <div className="flex flex-col gap-5">
          <Notice success={t('İşlem tamamlandı ve tüm oturumlarınız kapatıldı.')} />
          {codes.length > 0 && (
            <>
              <p className="text-sm leading-6">
                {t(
                  'Kurtarma kodlarını güvenli bir yere kaydedin. Her kod yalnız bir kez kullanılabilir ve bu ekran kapandıktan sonra tekrar görüntülenmez.',
                )}
              </p>
              <ul
                aria-label={t('Kurtarma kodları')}
                className="grid gap-2 rounded-2xl bg-[var(--surface)] p-5 font-mono text-xs sm:grid-cols-2"
              >
                {codes.map((code) => (
                  <li key={code} className="break-all select-all">
                    {code}
                  </li>
                ))}
              </ul>
            </>
          )}
          <a
            href={signInUrl}
            className="w-fit rounded-xl bg-[var(--accent)] px-5 py-3 text-sm font-medium text-white"
          >
            {t('Yeniden giriş yap')}
          </a>
        </div>
      )}
    </section>
  );
}
