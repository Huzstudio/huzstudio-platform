import { cookies, headers } from 'next/headers';
import { ThemeProvider } from '@/components/theme-provider';
import { THEME_BOOTSTRAP, THEME_COOKIE, themePreference } from '@/lib/theme/preference';
import type { Metadata } from 'next';
import './globals.css';
export const metadata: Metadata = {
  title: { default: 'Huzstudio yönetim', template: '%s · Huzstudio' },
  description: 'Huzstudio merkezi yönetim',
  robots: { index: false, follow: false },
};
export default async function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const requestHeaders = await headers();
  const preference = themePreference((await cookies()).get(THEME_COOKIE)?.value);
  return (
    <html
      lang="tr"
      data-mode={preference === 'dark' ? 'dark' : 'light'}
      data-theme-preference={preference}
      suppressHydrationWarning
    >
      <head>
        <script
          nonce={requestHeaders.get('x-nonce') ?? undefined}
          dangerouslySetInnerHTML={{ __html: THEME_BOOTSTRAP }}
        />
      </head>
      <body className="bg-kumo-base text-kumo-default">
        <div id="app" className="isolate">
          <ThemeProvider initialPreference={preference}>{children}</ThemeProvider>
        </div>
      </body>
    </html>
  );
}
