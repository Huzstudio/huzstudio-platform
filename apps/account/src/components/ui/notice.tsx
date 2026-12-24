'use client';
import { useTranslations } from '@huzstudio/i18n/react';
export function Notice({ error, success }: { error?: string; success?: string }) {
  const t = useTranslations();
  if (!error && !success) return null;
  return (
    <p
      role={error ? 'alert' : 'status'}
      className={`text-sm leading-6 ${error ? 'text-red-700' : 'text-[var(--muted)]'}`}
    >
      {t(error || success || '')}
    </p>
  );
}
