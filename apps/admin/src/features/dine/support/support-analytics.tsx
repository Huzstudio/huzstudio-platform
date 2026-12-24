'use client';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { MenuVisits } from '@/features/menu-visits/menu-visits';
import { objectSchema, rows, text } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportAnalytics({
  support,
  businessId,
}: {
  support: SupportActions;
  businessId: string;
}) {
  const state = useResource(support.path + '/analytics', objectSchema);
  return (
    <div className="space-y-6">
      <h2 className="text-lg font-semibold">Ziyaret istatistikleri</h2>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <p className="text-sm">
            Son 30 günde {Number(state.data.visitors)} farklı anonim ziyaretçi. Son 7 gün{' '}
            {Number(state.data.last_week)} ziyaret; önceki 7 gün {Number(state.data.previous_week)}{' '}
            ziyaret.
          </p>
          <DataTable
            rows={rows(state.data.daily)}
            rowKey={(r) => text(r.day)}
            columns={[
              {
                label: 'Gün (İstanbul)',
                render: (r) =>
                  new Date(text(r.day)).toLocaleDateString('tr-TR', {
                    timeZone: 'Europe/Istanbul',
                  }),
              },
              { label: 'Ziyaret', render: (r) => Number(r.visits) },
              { label: 'Farklı ziyaretçi', render: (r) => Number(r.visitors) },
            ]}
          />
          <DataTable
            rows={rows(state.data.devices)}
            rowKey={(r) => text(r.device)}
            columns={[
              {
                label: 'Cihaz',
                render: (r) =>
                  ({
                    mobile: 'Telefon',
                    tablet: 'Tablet',
                    desktop: 'Bilgisayar',
                    bot: 'Bot',
                    unknown: 'Bilinmiyor',
                  })[text(r.device)] ?? text(r.device),
              },
              { label: 'Ziyaret', render: (r) => Number(r.visits) },
            ]}
          />
        </>
      )}
      {support.can('visits.read') && <MenuVisits restaurantId={businessId} />}
    </div>
  );
}
