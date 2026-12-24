import 'server-only';
import { configuration } from '@/lib/auth/configuration';
type Announcement = { id: string; severity: 'info' | 'warning' | 'critical'; message: string };
/** Platform maintenance notices for account.huzstudio.com; failures render nothing. */
export async function AnnouncementBanner() {
  let items: Announcement[] = [];
  try {
    const response = await fetch(
      new URL('/announcements/v1/active?product=account', configuration().issuer),
      {
        next: { revalidate: 60 },
        redirect: 'manual',
        signal: AbortSignal.timeout(1500),
      },
    );
    if (response.ok) {
      const body = (await response.json()) as { items?: unknown };
      if (Array.isArray(body.items))
        items = body.items
          .filter(
            (item): item is Announcement =>
              !!item &&
              typeof item === 'object' &&
              typeof (item as Announcement).id === 'string' &&
              typeof (item as Announcement).message === 'string',
          )
          .slice(0, 3);
    }
  } catch {
    items = [];
  }
  if (items.length === 0) return null;
  return (
    <div role="status" className="mt-6 flex flex-col gap-2">
      {items.map((item) => (
        <p
          key={item.id}
          className={`rounded-2xl border px-4 py-3 text-sm leading-6 ${item.severity === 'critical' ? 'border-red-200 text-red-700' : 'border-[var(--border)]'}`}
        >
          {item.message}
        </p>
      ))}
    </div>
  );
}
