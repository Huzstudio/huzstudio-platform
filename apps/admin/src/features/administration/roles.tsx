'use client';
import { useState } from 'react';
import Link from 'next/link';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { CursorPager } from '@/components/cursor-pager';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema, roleSchema } from '@/lib/contracts/admin';
const schema = pageSchema(roleSchema);
export function Roles() {
  const session = useSession();
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const state = useResource(
    'admin/v1/roles?pageSize=25' + (cursor ? '&cursor=' + encodeURIComponent(cursor) : ''),
    schema,
  );
  return (
    <>
      <PageHeading
        title="Roller ve izinler"
        description="Yönetim işlemlerini açık izinlerle sınırlandırın ve özel roller oluşturun."
        action={
          session.permissions.includes('administration.roles.manage') ? (
            <LinkButton href="/roles/new" variant="primary">
              Rol oluştur
            </LinkButton>
          ) : undefined
        }
      />
      {!state.data || state.error ? (
        <DataState error={state.error} loading={state.loading} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            columns={[
              {
                label: 'Rol',
                render: (row) => (
                  <Link href={'/roles/' + row.id} className="font-medium text-kumo-link">
                    {row.name}
                  </Link>
                ),
              },
              {
                label: 'Açıklama',
                render: (row) => <span className="text-kumo-subtle">{row.description}</span>,
              },
              { label: 'İzinler', render: (row) => `${row.permissions.length} izin` },
              {
                label: 'Tür',
                render: (row) => (
                  <Badge variant={row.isBuiltIn ? 'secondary' : 'info'}>
                    {row.isBuiltIn ? 'Yerleşik' : 'Özel'}
                  </Badge>
                ),
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((value) => value.slice(0, -1))}
            next={
              state.data.nextCursor
                ? () => setHistory((value) => [...value, state.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
    </>
  );
}
