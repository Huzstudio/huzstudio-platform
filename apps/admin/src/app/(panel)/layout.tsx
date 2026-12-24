import Link from 'next/link';
import { requireSession } from '@/lib/server/session';
import { PanelShell } from '@/components/panel-shell';
export const dynamic = 'force-dynamic';
export default async function PanelLayout({ children }: { children: React.ReactNode }) {
  const session = await requireSession();
  if (!session)
    return (
      <main className="mx-auto max-w-lg px-6 py-24">
        <h1 className="text-2xl font-semibold">Yönetim servisine ulaşılamıyor</h1>
        <p className="mt-3 text-kumo-subtle">Backend bağlantısını kontrol edip tekrar deneyin.</p>
        <Link href="/" className="mt-6 inline-block text-kumo-link">
          Yeniden dene
        </Link>
      </main>
    );
  return <PanelShell session={session}>{children}</PanelShell>;
}
