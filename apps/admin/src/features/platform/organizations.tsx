'use client';
import { useState } from 'react';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import { organizationSchema } from '@/lib/contracts/platform';
const schema = pageSchema(organizationSchema);
export function Organizations() {
  const session = useSession();
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const state = useResource(
    'admin/v1/organizations?' +
      new URLSearchParams({ pageSize: '25', ...(cursor ? { cursor } : {}) }),
    schema,
  );
  return (
    <>
      <PageHeading
        title="Organizasyonlar"
        description="İşletmeleri, üyelikleri ve uygulama erişimlerini yönetin."
        action={
          session.permissions.includes('platform.organizations.manage') &&
          session.permissions.includes('platform.users.read') ? (
            <LinkButton href="/organizations/new" variant="primary">
              Organizasyon oluştur
            </LinkButton>
          ) : undefined
        }
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            columns={[
              {
                label: 'Organizasyon',
                render: (row) => (
                  <LinkButton href={'/organizations/' + row.id}>{row.name}</LinkButton>
                ),
              },
              { label: 'Durum', render: (row) => (row.disabled ? 'Erişim kapalı' : 'Etkin') },
              {
                label: 'Oluşturulma',
                render: (row) => new Date(row.createdAt).toLocaleString('tr-TR'),
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((v) => v.slice(0, -1))}
            next={
              state.data.nextCursor
                ? () => setHistory((v) => [...v, state.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
    </>
  );
}
