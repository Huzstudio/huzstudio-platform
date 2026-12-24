import { LocaleRefresh } from '@/lib/i18n/locale-refresh';
import { getTranslations } from '@/lib/i18n/server';
import { LocaleProvider } from '@huzstudio/i18n/react';
import { getLocale } from '@/lib/i18n/server';
import messages from '@/lib/i18n/messages.json';
import { Inter } from 'next/font/google';
import Link from 'next/link';
import type { Metadata } from 'next';
import type { ReactNode } from 'react';
import './globals.css';
import { requireAccountSession } from '@/lib/auth/session';
import { AccountSessionMonitor } from '@/components/account/session-monitor';
import { configuration } from '@/lib/auth/configuration';
import { AnnouncementBanner } from '@/components/account/announcement-banner';

const inter = Inter({
  subsets: ['latin', 'latin-ext', 'cyrillic', 'cyrillic-ext'],
  variable: '--font-inter',
  display: 'swap',
});

export const metadata: Metadata = {
  title: 'Huzstudio Account',
};

export default async function RootLayout({ children }: { children: ReactNode }) {
  const t = await getTranslations();
  await requireAccountSession();
  const locale = await getLocale();
  const signInUrl = new URL('/signin', configuration().auth).toString();
  return (
    <html lang={locale} className={inter.variable}>
      <body>
        <LocaleProvider locale={locale} messages={messages}>
          <LocaleRefresh />
          <AccountSessionMonitor signInUrl={signInUrl} />
          <a href="#main" className="sr-only focus:not-sr-only">
            {t('İçeriğe geç')}
          </a>
          <div className="mx-auto max-w-[1400px] px-6 sm:px-12 lg:px-20">
            <nav
              aria-label={t('Ana gezinme')}
              className="flex h-20 items-center justify-between border-b border-[var(--surface)]"
            >
              <Link href="/" className="text-base font-semibold tracking-tight">
                huzstudio<span className="ml-2 font-normal text-[var(--muted)]">account</span>
              </Link>
              <Link
                href="/profile"
                className="text-sm text-[var(--muted)] hover:text-[var(--text)]"
              >
                {t('Hesabım')}
              </Link>
            </nav>
            <AnnouncementBanner />
            <main id="main" className="py-10 sm:py-14">
              {children}
            </main>
          </div>
        </LocaleProvider>
      </body>
    </html>
  );
}
