'use client';
import { useState } from 'react';
import { useSession } from '@/components/panel-shell';
import { Input } from '@cloudflare/kumo/components/input';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import { dineBusinessSchema } from '@/lib/contracts/dine';
import { issueLabel, planLabel } from './dine-labels';
const schema = pageSchema(dineBusinessSchema);
export function DineBusinesses({ issuesOnly = false }: { issuesOnly?: boolean }) {
  const session = useSession();
  const [input, setInput] = useState('');
  const [search, setSearch] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const state = useResource(
    'admin/v1/dine/' +
      (issuesOnly ? 'issues' : 'businesses') +
      '?' +
      new URLSearchParams({ pageSize: '25', search, ...(cursor ? { cursor } : {}) }),
    schema,
  );
  return (
    <>
      <PageHeading
        title={issuesOnly ? 'Dine sorunları' : 'Dine işletmeleri'}
        description={
          issuesOnly
            ? 'Kurulum, yayın, domain ve ödeme kayıtlarından türetilen kontrol gereksinimleri. Canlı DNS/TLS veya erişilebilirlik testi yapılmaz.'
            : 'İşletmelerin kurulum, menü, yayın ve abonelik durumunu inceleyin.'
        }
        action={
          <div className="flex flex-wrap gap-3">
            {session.permissions.includes('products.dine.content.manage') &&
              session.permissions.includes('products.dine.support.read') &&
              session.permissions.includes('platform.organizations.read') && (
                <LinkButton href="/dine/businesses/new">İşletme oluştur</LinkButton>
              )}
            <LinkButton href={issuesOnly ? '/dine/businesses' : '/dine/issues'}>
              {issuesOnly ? 'İşletmeler' : 'Sorunları görüntüle'}
            </LinkButton>
          </div>
        }
      />
      <form
        className="mb-5 flex flex-wrap items-end gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          setSearch(input.trim());
          setHistory([]);
        }}
      >
        <Input
          label="İşletme adı"
          value={input}
          maxLength={100}
          onChange={(event) => setInput(event.target.value)}
        />
        <Button type="submit">Ara</Button>
        <Button type="button" variant="secondary" onClick={state.reload}>
          Yenile
        </Button>
      </form>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            empty={
              issuesOnly
                ? 'Bu sayfada kontrol gerektiren işletme yok. Varsa sonraki sayfaya devam edin.'
                : 'Aramaya uygun işletme bulunamadı.'
            }
            columns={[
              {
                label: 'İşletme',
                render: (row) => (
                  <LinkButton href={'/dine/businesses/' + row.id}>{row.name}</LinkButton>
                ),
              },
              {
                label: 'Kurulum',
                render: (row) => (row.onboardingCompleted ? 'Tamamlandı' : 'Devam ediyor'),
              },
              { label: 'Plan', render: (row) => planLabel(row.plan) },
              {
                label: 'Menü / yayın kaydı',
                render: (row) => row.menuCount + ' / ' + row.publishedMenuCount,
              },
              {
                label: 'Domain',
                render: (row) => row.customDomain ?? row.subdomain ?? 'Tanımlanmadı',
              },
              {
                label: 'Kontrol gereksinimi',
                render: (row) =>
                  row.issues.length ? (
                    <ul className="space-y-1">
                      {row.issues.map((code) => (
                        <li key={code}>
                          <Badge variant="warning">{issueLabel(code)}</Badge>
                        </li>
                      ))}
                    </ul>
                  ) : (
                    'Kayıtlarda sorun saptanmadı'
                  ),
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((values) => values.slice(0, -1))}
            next={
              state.data.nextCursor
                ? () => setHistory((values) => [...values, state.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
    </>
  );
}
