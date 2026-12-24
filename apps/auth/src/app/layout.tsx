import { LocaleRefresh } from '@/lib/i18n/locale-refresh';
import { LocaleProvider } from '@huzstudio/i18n/react';
import { getLocale } from '@/lib/i18n/server';
import messages from '@/lib/i18n/messages.json';
import type { Metadata } from 'next';
import { Inter } from 'next/font/google';
import './globals.css';

const inter = Inter({ subsets: ['latin', 'latin-ext', 'cyrillic', 'cyrillic-ext'] });

export const metadata: Metadata = {
  title: 'Huzstudio Auth',
  description: 'Huzstudio kimlik uygulaması',
};

export default async function RootLayout({ children }: LayoutProps<'/'>) {
  const locale = await getLocale();
  return (
    <html lang={locale}>
      <body className={`${inter.className} min-h-svh bg-white antialiased`}>
        <LocaleProvider locale={locale} messages={messages}>
          <LocaleRefresh />
          {children}
        </LocaleProvider>
      </body>
    </html>
  );
}
