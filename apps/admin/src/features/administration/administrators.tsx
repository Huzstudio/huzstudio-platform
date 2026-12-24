'use client';
import { useState } from 'react';
import Link from 'next/link';
import { Badge } from '@cloudflare/kumo/components/badge';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { CursorPager } from '@/components/cursor-pager';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema, administratorSchema } from '@/lib/contracts/admin';
const schema = pageSchema(administratorSchema);
export function Administrators() {
  const session = useSession();
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const state = useResource(
    'admin/v1/administrators?pageSize=25' + (cursor ? '&cursor=' + encodeURIComponent(cursor) : ''),
    schema,
  );
  return (
    <>
      <PageHeading
        title="Yöneticiler"
        description="Yönetici hesaplarını, davetlerini ve erişim durumlarını yönetin."
        action={
          session.permissions.includes('administration.administrators.manage') ? (
            <LinkButton href="/administrators/new" variant="primary">
              Yönetici davet et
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
                label: 'Yönetici',
                render: (row) => (
                  <div>
                    <Link className="font-medium text-kumo-link" href={'/administrators/' + row.id}>
                      {row.firstName} {row.lastName}
                    </Link>
                    <p className="mt-1 text-sm text-kumo-subtle">{row.email}</p>
                  </div>
                ),
              },
              {
                label: 'Erişim',
                render: (row) =>
                  row.isRoot ? (
                    <Badge variant="primary">Süper admin</Badge>
                  ) : (
                    <span>{row.roleIds.length} rol</span>
                  ),
              },
              {
                label: 'Durum',
                render: (row) => (
                  <Badge
                    variant={row.disabled ? 'error' : row.emailConfirmed ? 'success' : 'warning'}
                  >
                    {row.disabled ? 'Devre dışı' : row.emailConfirmed ? 'Etkin' : 'Davet bekliyor'}
                  </Badge>
                ),
              },
              {
                label: 'Oluşturulma',
                render: (row) => new Date(row.createdAt).toLocaleDateString('tr-TR'),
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
      <Button variant="ghost" className="mt-4" onClick={state.reload}>
        Listeyi yenile
      </Button>
    </>
  );
}
