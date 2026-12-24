'use client';
import { useTranslations } from '@huzstudio/i18n/react';
import Link from 'next/link';
import { Icon } from '@/components/ui/icon';
export function PageHeading({
  title,
  description,
  back = true,
}: {
  title: string;
  description?: string;
  back?: boolean;
}) {
  const t = useTranslations();
  return (
    <header className="mb-10 flex flex-col gap-4">
      {back && (
        <Link
          href="/"
          className="mb-2 inline-flex w-fit items-center gap-2 text-sm text-[var(--muted)] hover:text-[var(--text)]"
        >
          <Icon name="back" className="h-4 w-4" />
          {t('Hesap ayarları')}
        </Link>
      )}
      <h1 className="text-[28px] leading-9 font-semibold tracking-[-0.025em] sm:text-[32px] sm:leading-10">
        {title}
      </h1>
      {description && (
        <p className="max-w-3xl text-sm leading-6 text-[var(--muted)]">{description}</p>
      )}
    </header>
  );
}
