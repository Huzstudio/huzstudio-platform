import { LoginFlowProvider } from '@/components/auth/login-flow-provider';
import { AuthSessionMonitor } from '@/components/auth/session-monitor';
import { cookies } from 'next/headers';
import type { ReactNode } from 'react';
import { configuration } from '@/lib/server/backend';
import { cookieNames } from '@/lib/server/proxy-policy';

export default async function AuthLayout({ children }: { children: ReactNode }) {
  const cookieStore = await cookies();
  const hasSessionCookie = cookieStore.has(cookieNames(configuration().local)[0]);

  return (
    <main className="flex min-h-svh w-full items-center justify-center bg-white px-4 py-8">
      <LoginFlowProvider>
        {hasSessionCookie ? <AuthSessionMonitor /> : null}
        {children}
      </LoginFlowProvider>
    </main>
  );
}
