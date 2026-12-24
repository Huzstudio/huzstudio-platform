'use client';
import { createContext, useContext } from 'react';
import { LinkProvider } from '@cloudflare/kumo';
import { Sidebar } from '@cloudflare/kumo/components/sidebar';
import { PanelNavigation } from './panel-navigation';
import { PanelHeader } from './panel-header';
import { ResourceListPage } from './kumo/resource-list/resource-list';
import { RouterLink } from './router-link';
import type { Me } from '@/lib/contracts/admin';
const SessionContext = createContext<Me | null>(null);
export function useSession() {
  const session = useContext(SessionContext);
  if (!session) throw new Error('Session context required');
  return session;
}
export function PanelShell({ session, children }: { session: Me; children: React.ReactNode }) {
  return (
    <SessionContext.Provider value={session}>
      <LinkProvider component={RouterLink}>
        <div className="flex h-svh flex-col overflow-hidden bg-kumo-base">
          <a
            href="#main"
            className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50 focus:bg-kumo-base focus:p-3"
          >
            İçeriğe geç
          </a>
          <Sidebar.Provider defaultOpen className="min-h-0 flex-1" style={{ minHeight: 0 }}>
            <div className="flex min-h-0 min-w-0 flex-1 flex-col">
              <PanelHeader />
              <div className="flex min-h-0 min-w-0 flex-1">
                <PanelNavigation />
                <main id="main" className="min-w-0 flex-1 overflow-y-auto bg-kumo-base">
                  <ResourceListPage>{children}</ResourceListPage>
                </main>
              </div>
            </div>
          </Sidebar.Provider>
        </div>
      </LinkProvider>
    </SessionContext.Provider>
  );
}
