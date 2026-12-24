'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useState, type FormEvent } from 'react';
import { Field } from '@/components/ui/field';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
import { accountFetch } from '@/lib/account/client';
export function LifecycleEditor({ signInUrl }: { signInUrl: string }) {
  const t = useTranslations();
  const [action, setAction] = useState<'freeze' | 'deletion' | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setError('');
    try {
      await accountFetch('account/' + action, 'POST', {
        currentPassword: data.get('password'),
        code: data.get('code') || null,
        recoveryCode: data.get('recoveryCode') || null,
      });
      window.location.assign(signInUrl);
    } catch (error) {
      setError(error instanceof Error ? error.message : t('İşlem tamamlanamadı.'));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className="mt-12 border-t border-[var(--surface)] pt-8"
      aria-labelledby="lifecycle-title"
    >
      <h2 id="lifecycle-title" className="mb-6 text-lg font-semibold">
        {t('Hesabı dondurma veya silme')}
      </h2>
      <div className="flex flex-col gap-6">
        <div>
          <h3 className="text-sm font-medium">{t('Hesabı dondur')}</h3>
          <p className="mt-2 max-w-2xl text-sm leading-6 text-[var(--muted)]">
            {t(
              'Hesabınız dondurulur ve tüm oturumlarınız kapatılır. Bilgileriniz korunur. Tekrar başarılı giriş yaptığınızda hesabınız yeniden açılır.',
            )}
          </p>
          <Button
            type="button"
            tone="secondary"
            className="mt-4"
            onClick={() => {
              setAction('freeze');
              setError('');
            }}
          >
            {t('Hesabımı dondur')}
          </Button>
        </div>
        <div>
          <h3 className="text-sm font-medium">{t('Hesabı kalıcı olarak sil')}</h3>
          <p className="mt-2 max-w-2xl text-sm leading-6 text-[var(--muted)]">
            {t(
              'Silme talebinizden 14 gün sonra hesabınız kalıcı olarak silinir. Bu süre içerisinde hesabınıza tekrar başarılı giriş yaparsanız silme talebiniz iptal edilir. Talep oluşturulduğunda tüm oturumlarınız kapatılır.',
            )}
          </p>
          <Button
            type="button"
            tone="danger"
            className="mt-4"
            onClick={() => {
              setAction('deletion');
              setError('');
            }}
          >
            {t('Kalıcı silme talebi oluştur')}
          </Button>
        </div>
      </div>
      {action && (
        <form
          onSubmit={submit}
          className="mt-8 flex max-w-[760px] flex-col gap-6 rounded-2xl border border-[var(--border)] p-5"
        >
          <h3 className="text-base font-semibold">
            {action === 'freeze'
              ? t('Hesabınızı dondurmak istediğinizden emin misiniz?')
              : t('14 gün sonra kalıcı silme işlemini onaylayın')}
          </h3>
          <p className="text-sm leading-6 text-[var(--muted)]">
            {action === 'freeze'
              ? t(
                  'Tüm cihazlardan çıkış yapılacak. Giriş yaparak hesabınızı yeniden açabilirsiniz.',
                )
              : t(
                  '14 gün içinde başarılı giriş yapmanız bu talebi iptal eder. Süre dolduğunda geri alınamaz.',
                )}
          </p>
          <Field
            id="lifecycle-password"
            label={t('Mevcut şifre')}
            name="password"
            type="password"
            autoComplete="current-password"
            required
            minLength={15}
            maxLength={128}
          />
          <Field
            id="lifecycle-code"
            label={t('İki adımlı doğrulama kodu (etkinse)')}
            name="code"
            autoComplete="one-time-code"
            inputMode="numeric"
            pattern="[0-9]{6}"
            maxLength={6}
          />
          <Field
            id="lifecycle-recovery"
            label={t('Veya kurtarma kodu')}
            name="recoveryCode"
            autoComplete="off"
            maxLength={32}
            hint={t('MFA etkinse doğrulama kodu veya kurtarma kodundan yalnız birini girin.')}
          />
          <label className="flex items-start gap-3 text-sm leading-6">
            <input type="checkbox" required className="mt-1 size-4" />
            {action === 'freeze'
              ? t('Hesabımın dondurulmasını ve çıkış yapılmasını onaylıyorum.')
              : t(
                  'Hesabımın 14 gün sonra kalıcı olarak silineceğini ve bu sürede giriş yaparsam talebin iptal olacağını anladım.',
                )}
          </label>
          <Notice error={error} />
          <div className="flex flex-wrap gap-3">
            <Button tone={action === 'deletion' ? 'danger' : 'primary'} disabled={busy}>
              {busy
                ? t('İşleniyor…')
                : action === 'freeze'
                  ? t('Dondur ve çıkış yap')
                  : t('Silme talebini onayla ve çıkış yap')}
            </Button>
            <Button type="button" tone="secondary" disabled={busy} onClick={() => setAction(null)}>
              {t('Vazgeç')}
            </Button>
          </div>
        </form>
      )}
    </section>
  );
}
