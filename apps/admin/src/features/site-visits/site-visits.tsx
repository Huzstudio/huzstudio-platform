'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import { visitCountry } from '@/lib/format/visit-country';
import { siteVisitSchema } from '@/lib/contracts/site-visits';
const schema = pageSchema(siteVisitSchema);
const devices: Record<string, string> = {
  mobile: 'Telefon',
  tablet: 'Tablet',
  desktop: 'Bilgisayar',
  bot: 'Bot',
  unknown: 'Bilinmiyor',
};
export function SiteVisits() {
  const [filter, setFilter] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const query = new URLSearchParams(filter);
  if (history.at(-1)) query.set('cursor', history.at(-1)!);
  const state = useResource('admin/v1/site-visits?' + query, schema);
  return (
    <>
      <PageHeading
        title="Site ziyaretleri"
        description="Auth, Account ve dine.huzstudio.com sayfa ziyaretleri ve IP adresleri. Son 30 gün saklanır; her kayıt bir sayfa isteğidir, ayrı kişi sayısı değildir."
      />
      <form
        className="mb-5 flex flex-wrap items-end gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget),
            params = new URLSearchParams();
          for (const name of ['site', 'ip']) {
            const value = String(data.get(name) ?? '').trim();
            if (value) params.set(name, value);
          }
          setFilter(params.toString());
          setHistory([]);
        }}
      >
        <Input label="Site (auth, account veya dine)" name="site" maxLength={16} />
        <Input label="IP adresi" name="ip" maxLength={45} />
        <Button type="submit">Filtrele</Button>
        <Button type="button" variant="secondary" onClick={state.reload}>
          Yenile
        </Button>
      </form>
      {state.error || !state.data ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            empty="Seçilen filtrelerde ziyaret kaydı bulunamadı."
            columns={[
              {
                label: 'Zaman (İstanbul)',
                render: (row) =>
                  new Date(row.createdAt).toLocaleString('tr-TR', { timeZone: 'Europe/Istanbul' }),
              },
              { label: 'Site', render: (row) => row.site + '.huzstudio.com' },
              { label: 'IP adresi', render: (row) => row.ipAddress },
              { label: 'Ülke (IP tahmini)', render: (row) => visitCountry(row.countryCode) },
              { label: 'Sayfa grubu', render: (row) => row.route },
              { label: 'Cihaz', render: (row) => devices[row.device] ?? row.device },
              {
                label: 'Tarayıcı',
                render: (row) => (row.browser === 'unknown' ? 'Bilinmiyor' : row.browser),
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
      <p className="mt-4 text-sm text-kumo-subtle">
        Yalnız ana uygulama domainleri kaydedilir. Menü ziyaretleri ayrı ekrandadır. IP bir kişinin
        kimliğini kanıtlamaz; ortak ağlar aynı IP’yi kullanabilir. URL sorguları ve hesap kimlikleri
        saklanmaz. Ülke IP’den tahmin edilir; VPN veya proxy farklı ülke gösterebilir. Ülke
        bulunamazsa Bilinmiyor gösterilir. Bu ekranın okunması denetim kaydına yazılır.
      </p>
    </>
  );
}
