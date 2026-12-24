'use client';
import { useLocale, useTranslations } from '@huzstudio/i18n/react';

import { useState } from 'react';
import type { AccountSessionSummary } from '@/lib/account/types';
import { accountFetch } from '@/lib/account/client';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
import { Icon } from '@/components/ui/icon';
export function SessionsEditor({
  initial,
  signInUrl,
}: {
  initial: AccountSessionSummary[];
  signInUrl: string;
}) {
  const t = useTranslations();
  const locale = useLocale();
  const date = (value: string) =>
    new Intl.DateTimeFormat(locale, {
      dateStyle: 'medium',
      timeStyle: 'short',
      timeZone: 'Europe/Istanbul',
    }).format(new Date(value));
  const [sessions, setSessions] = useState(initial);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [confirm, setConfirm] = useState<string | null>(null);
  const [success, setSuccess] = useState('');
  async function revoke(id: string) {
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      await accountFetch(id === 'all' ? 'sessions' : 'sessions/' + id, 'DELETE');
      if (id === 'all' || id === 'current') {
        window.location.assign(signInUrl);
        return;
      }
      setSessions((items) => items.filter((item) => item.id !== id));
      setConfirm(null);
      setSuccess(
        t('Oturum kapatıldı. Mevcut oturumunuzu kapattıysanız yeniden giriş yapmanız gerekir.'),
      );
    } catch (error) {
      setError(error instanceof Error ? error.message : t('Oturum kapatılamadı.'));
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="max-w-[900px]">
      <div className="divide-y divide-[var(--surface)]">
        {sessions.map((session) => (
          <div key={session.id} className="flex flex-wrap items-center justify-between gap-5 py-6">
            <div className="flex items-center gap-4">
              <Icon name="sessions" className="shrink-0 text-[var(--accent)]" />
              <div>
                <h2 className="text-sm font-semibold">
                  {t('Huzstudio oturumu ·')} {session.id.slice(0, 8)}
                </h2>
                <p className="mt-2 text-sm text-[var(--muted)]">
                  {t('Açılış:')} {date(session.createdAt)}
                </p>
                <p className="mt-1 text-xs text-[var(--muted)]">
                  {t('Geçerlilik:')} {date(session.expiresAt)}
                </p>
              </div>
            </div>
            <Button tone="secondary" disabled={busy} onClick={() => setConfirm(session.id)}>
              {t('Oturumu kapat')}
            </Button>
          </div>
        ))}
      </div>
      <div className="mt-10 flex flex-col items-start gap-5">
        <h2 className="text-lg font-semibold">{t('Hesap erişimi')}</h2>
        <Button tone="secondary" disabled={busy} onClick={() => setConfirm('current')}>
          {t('Bu cihazdan çıkış yap')}
        </Button>
        <p className="text-sm leading-6 text-[var(--muted)]">
          {t(
            'Tüm cihazlardaki oturumlarınızı sonlandırın. Devam etmek için tekrar giriş yapmanız gerekir.',
          )}
        </p>
        <Button tone="secondary" disabled={busy} onClick={() => setConfirm('all')}>
          {t('Tüm oturumları kapat ve çıkış yap')}
        </Button>
      </div>
      {confirm && (
        <div
          role="group"
          aria-label={t('Oturum kapatma onayı')}
          className="mt-6 rounded-2xl bg-[var(--surface)] p-5"
        >
          <p className="mb-4 text-sm">
            {confirm === 'all'
              ? t('Tüm oturumlarınız kapatılsın mı?')
              : t('Bu oturum kapatılsın mı?')}
          </p>
          <div className="flex gap-3">
            <Button disabled={busy} onClick={() => void revoke(confirm)}>
              {busy ? t('Kapatılıyor…') : t('Evet, kapat')}
            </Button>
            <Button tone="secondary" disabled={busy} onClick={() => setConfirm(null)}>
              {t('Vazgeç')}
            </Button>
          </div>
        </div>
      )}
      <div className="mt-6">
        <Notice error={error} success={success} />
      </div>
    </div>
  );
}
