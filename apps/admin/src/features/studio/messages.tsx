'use client';
import { useState } from 'react';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { CursorPager } from '@/components/cursor-pager';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import { studioMessageSchema } from '@/lib/contracts/studio';

const schema = pageSchema(studioMessageSchema);

export function StudioMessages() {
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const state = useResource(
    'admin/v1/studio/messages' + (cursor ? '?cursor=' + encodeURIComponent(cursor) : ''),
    schema,
  );
  const next = state.data?.nextCursor;
  return (
    <>
      <PageHeading
        title="İletişim mesajları"
        description="huzstudio.com iletişim formundan gelen mesajlar en yeniden en eskiye sıralanır."
        action={<LinkButton href="/studio">Web sitesi</LinkButton>}
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => String(row.id)}
            empty="Henüz mesaj yok."
            columns={[
              { label: 'Tarih', render: (row) => new Date(row.createdAt).toLocaleString('tr-TR') },
              {
                label: 'E-posta',
                render: (row) => (
                  <span className="block max-w-60 whitespace-normal break-all">{row.email}</span>
                ),
              },
              {
                label: 'Konu',
                render: (row) => (
                  <span className="block max-w-56 whitespace-normal wrap-anywhere">
                    {row.subject}
                  </span>
                ),
              },
              {
                label: 'Mesaj',
                render: (row) => (
                  <div className="min-w-60 max-w-xl whitespace-pre-wrap wrap-anywhere">
                    {row.body}
                  </div>
                ),
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            next={next ? () => setHistory([...history, next]) : undefined}
            previous={() => setHistory(history.slice(0, -1))}
            hasPrevious={history.length > 0}
          />
        </>
      )}
    </>
  );
}
