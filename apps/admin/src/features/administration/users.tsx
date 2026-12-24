'use client';
import { useState } from 'react';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { useSession } from '@/components/panel-shell';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { CursorPager } from '@/components/cursor-pager';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema, publicUserSchema } from '@/lib/contracts/admin';
const schema = pageSchema(publicUserSchema);
export function Users() {
  const session = useSession();
  const [search, setSearch] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const query = new URLSearchParams({ pageSize: '25', search, ...(cursor ? { cursor } : {}) });
  const state = useResource('admin/v1/users?' + query, schema);
  return (
    <>
      <PageHeading
        title="Genel kullanıcılar"
        description="Huzstudio hesabına sahip kullanıcıları görüntüleyin. Yönetici hesapları bu listeden ayrıdır."
      />
      <form
        className="mb-5 flex max-w-lg gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          setHistory([]);
          setSearch(String(new FormData(event.currentTarget).get('search') ?? ''));
        }}
      >
        <Input
          name="search"
          aria-label="E-posta başlangıcına göre ara"
          placeholder="E-posta başlangıcıyla ara…"
          maxLength={100}
          className="w-full"
        />
        <Button type="submit">Ara</Button>
      </form>
      {state.error || !state.data ? (
        <DataState error={state.error} loading={state.loading} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            empty="Aramanızla eşleşen kullanıcı bulunamadı."
            columns={[
              {
                label: 'Kullanıcı',
                render: (row) => (
                  <div>
                    <p className="font-medium">
                      {[row.firstName, row.lastName].filter(Boolean).join(' ') ||
                        'Profil bekleniyor'}
                    </p>
                    <p className="mt-1 text-xs text-kumo-subtle">{row.id}</p>
                  </div>
                ),
              },
              { label: 'E-posta', render: (row) => row.email },
              {
                label: 'Ayrıntı',
                render: (row) =>
                  session.permissions.includes('platform.users.profile.read') ? (
                    <LinkButton href={'/users/' + row.id}>İncele</LinkButton>
                  ) : (
                    'Ayrıntı izni yok'
                  ),
              },
              {
                label: 'Destek',
                render: (row) => (
                  <div className="flex gap-2">
                    {session.permissions.includes('platform.users.security.read') && (
                      <LinkButton href={'/users/' + row.id + '/security'}>Güvenlik</LinkButton>
                    )}
                    {session.permissions.includes('platform.users.media.read') && (
                      <LinkButton href={'/users/' + row.id + '/media'}>Görsel</LinkButton>
                    )}
                  </div>
                ),
              },
              {
                label: 'Doğrulama',
                render: (row) => (
                  <Badge variant={row.emailConfirmed ? 'success' : 'warning'}>
                    {row.emailConfirmed ? 'Doğrulandı' : 'Bekliyor'}
                  </Badge>
                ),
              },
              {
                label: 'Hesap durumu',
                render: (row) => (
                  <Badge variant={row.disabled ? 'error' : 'secondary'}>
                    {row.disabled ? 'Devre dışı' : 'Etkin'}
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
      <p className="mt-6 text-sm text-kumo-subtle">
        Ayrıntılı kişisel bilgiler ve yönetim işlemleri ayrıca izin gerektirir.
      </p>
    </>
  );
}
