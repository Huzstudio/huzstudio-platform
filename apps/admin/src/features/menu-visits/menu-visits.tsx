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
import { menuVisitSchema, menuVisitTotalSchema } from '@/lib/contracts/menu-visits';
const visitsSchema = pageSchema(menuVisitSchema),
  totalsSchema = pageSchema(menuVisitTotalSchema);
const deviceLabels: Record<string, string> = {
  mobile: 'Telefon',
  tablet: 'Tablet',
  desktop: 'Bilgisayar',
  bot: 'Bot',
  unknown: 'Bilinmiyor',
};
export function MenuVisits({ restaurantId }: { restaurantId?: string } = {}) {
  const [mode, setMode] = useState<'visits' | 'visit-totals'>('visit-totals');
  const [selected, setSelected] = useState<{
    menuId: string;
    restaurantId: string;
    name: string;
  } | null>(null);
  const [summaryFilter, setSummaryFilter] = useState('');
  const [summaryHistory, setSummaryHistory] = useState<string[]>([]);
  const [filter, setFilter] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const query = new URLSearchParams(filter);
  if (selected) {
    query.set('menuId', selected.menuId);
    query.set('restaurantId', selected.restaurantId);
  }
  if (restaurantId) query.set('restaurantId', restaurantId);
  query.set('pageSize', '25');
  if (cursor) query.set('cursor', cursor);
  const visits = useResource(
    'admin/v1/dine/visits?' + query,
    visitsSchema,
    undefined,
    mode === 'visits',
  );
  const totals = useResource(
    'admin/v1/dine/visit-totals?' + query,
    totalsSchema,
    undefined,
    mode === 'visit-totals',
  );
  const active = mode === 'visits' ? visits : totals;
  return (
    <>
      <PageHeading
        title={selected ? selected.name : 'Menü ziyaretleri'}
        description={
          selected
            ? 'Bu menünün son 30 günlük ziyaretçi kayıtları. Anonim kod bir tarayıcıyı temsil eder; kişi kimliği değildir.'
            : 'Menülerin son ziyaret tarihi ve son 30 gündeki farklı anonim ziyaretçi sayısı. Ayrıntıları görmek için menü adına tıklayın.'
        }
      />
      {selected && (
        <div className="mb-5">
          <Button
            variant="secondary"
            onClick={() => {
              setSelected(null);
              setMode('visit-totals');
              setFilter(summaryFilter);
              setHistory(summaryHistory);
            }}
          >
            Menülere dön
          </Button>
        </div>
      )}
      <form
        key={mode + (selected?.menuId ?? '')}
        className="mb-5 flex flex-wrap items-end gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          const params = new URLSearchParams();
          for (const [key, raw] of data.entries()) {
            const value = String(raw).trim();
            if (value)
              params.set(
                key,
                key === 'from' || key === 'to' ? new Date(value).toISOString() : value,
              );
          }
          setFilter(params.toString());
          setHistory([]);
        }}
      >
        <Input
          label="İşletme domaini"
          name="hostname"
          defaultValue={new URLSearchParams(filter).get('hostname') ?? ''}
          placeholder="ornek-dine.huzstudio.com"
        />
        <Input
          label="Menü adı"
          name="menuName"
          defaultValue={new URLSearchParams(filter).get('menuName') ?? ''}
          maxLength={100}
        />
        {mode === 'visits' && (
          <>
            <Input label="Anonim ziyaretçi kodu" name="visitor" maxLength={64} />
            <Input label="Başlangıç" name="from" type="datetime-local" />
            <Input label="Bitiş" name="to" type="datetime-local" />
          </>
        )}
        <Button type="submit">Filtrele</Button>
        <Button type="button" variant="secondary" onClick={active.reload}>
          Yenile
        </Button>
      </form>
      {active.error || !active.data ? (
        <DataState loading={active.loading} error={active.error} retry={active.reload} />
      ) : (
        <>
          {mode === 'visits' && visits.data && (
            <DataTable
              rows={visits.data.items}
              rowKey={(row) => row.id}
              empty="Seçilen aralıkta ziyaret kaydı bulunamadı."
              columns={[
                {
                  label: 'Zaman (İstanbul)',
                  render: (row) =>
                    new Date(row.createdAt).toLocaleString('tr-TR', {
                      timeZone: 'Europe/Istanbul',
                    }),
                },
                {
                  label: 'İşletme / domain',
                  render: (row) => (
                    <span title={row.restaurantId}>
                      {row.businessName} · {row.hostname}
                    </span>
                  ),
                },
                {
                  label: 'Menü',
                  render: (row) => <span title={row.menuId}>{row.menu ?? row.menuId}</span>,
                },
                {
                  label: 'Anonim ziyaretçi',
                  render: (row) => (
                    <Button
                      variant="secondary"
                      title={row.visitor}
                      onClick={() => {
                        const params = new URLSearchParams(filter);
                        params.set('visitor', row.visitor);
                        params.set('restaurantId', row.restaurantId);
                        setFilter(params.toString());
                        setHistory([]);
                      }}
                    >
                      {row.visitor.slice(0, 12)}
                    </Button>
                  ),
                },
                { label: 'Ziyaretçi / 30 gün', render: (row) => row.visitorCount },
                { label: 'Cihaz', render: (row) => deviceLabels[row.device] ?? row.device },
                {
                  label: 'Tarayıcı / sistem',
                  render: (row) =>
                    [row.browser, row.os]
                      .map((x) => (x === 'unknown' ? 'Bilinmiyor' : x))
                      .join(' / '),
                },
              ]}
            />
          )}
          {mode === 'visit-totals' && totals.data && (
            <DataTable
              rows={totals.data.items}
              rowKey={(row) => row.menuId}
              empty="Henüz görüntülenme kaydedilmedi."
              columns={[
                {
                  label: 'Son ziyaret tarihi (İstanbul)',
                  render: (row) =>
                    row.lastVisitedAt
                      ? new Date(row.lastVisitedAt).toLocaleString('tr-TR', {
                          timeZone: 'Europe/Istanbul',
                        })
                      : 'Son 30 günde ziyaret yok',
                },
                {
                  label: 'Menü',
                  render: (row) => (
                    <Button
                      variant="secondary"
                      title={row.businessName}
                      onClick={() => {
                        setSummaryFilter(filter);
                        setSummaryHistory(history);
                        setSelected({
                          menuId: row.menuId,
                          restaurantId: row.restaurantId,
                          name: row.menu ?? row.menuId,
                        });
                        setMode('visits');
                        setFilter('');
                        setHistory([]);
                      }}
                    >
                      {row.menu ?? row.menuId}
                    </Button>
                  ),
                },
                {
                  label: 'Ziyaretçi sayısı / 30 gün',
                  render: (row) => row.visitorCount.toLocaleString('tr-TR'),
                },
              ]}
            />
          )}
          <CursorPager
            count={active.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((values) => values.slice(0, -1))}
            next={
              active.data.nextCursor
                ? () => setHistory((values) => [...values, active.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
      <p className="mt-4 text-sm text-kumo-subtle">
        Ziyaretçi sayısı, son 30 gündeki farklı anonim tarayıcı kodlarını gösterir. Farklı cihazlar
        ve silinen çerezler yeni anonim ziyaretçi oluşturur. Ziyaret ayrıntılarında aynı tarayıcının
        tekrarları da listelenir. Cihaz bilgisi tarayıcının bildiriminden tahmin edilir.
      </p>
    </>
  );
}
