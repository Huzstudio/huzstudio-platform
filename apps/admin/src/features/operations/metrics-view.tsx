'use client';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { readOperational } from '@/lib/api/operational-read';
import { matrixSchema } from '@/lib/contracts/operations';
import { metricDefinitions } from './metric-definitions';
import { MetricSeries } from './metric-series';
export function MetricsView({
  service,
  window,
  view,
  compact = false,
}: {
  service: string;
  window: string;
  view: 'traffic' | 'resources' | 'database';
  compact?: boolean;
}) {
  const state = useResource(
    'admin/v1/operations/metrics?' + new URLSearchParams({ service, window, view }),
    matrixSchema,
    readOperational,
  );
  if (!state.data || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const definitions = compact
    ? metricDefinitions[view].filter((item) => ['requests', 'errors', 'p95'].includes(item.id))
    : metricDefinitions[view];
  return (
    <section className="space-y-4">
      <h2 className="text-lg font-semibold">
        {view === 'traffic'
          ? 'Trafik ve performans'
          : view === 'resources'
            ? 'Uygulama kaynakları'
            : 'PostgreSQL ölçümleri'}
      </h2>
      {view === 'resources' && (
        <p className="text-sm text-kumo-subtle">
          CPU, sürece atanmış işlemci kapasitesinin yüzdesidir. Bellek süreç çalışma kümesidir;
          fiziksel sunucunun toplam CPU/RAM kullanımı değildir. Readiness: 1 hazır, 0 hazır değil.
        </p>
      )}
      {view === 'database' && (
        <p className="text-sm text-kumo-subtle">
          Her servis yalnız kendi veritabanının toplu istatistiklerini yayınlar. Sorgu metinleri ve
          kullanıcı tabloları okunmaz. Hızlar son 5 dakikanın örneklerinden hesaplanır.
        </p>
      )}
      <div className="grid min-w-0 gap-5 lg:grid-cols-2 xl:grid-cols-3">
        {definitions.map((definition) => (
          <MetricSeries
            key={definition.id}
            {...definition}
            scale={
              'scale' in definition && typeof definition.scale === 'number' ? definition.scale : 1
            }
            compact={compact}
            values={
              state.data!.data.result.find((item) => item.metric.panel_metric === definition.id)
                ?.values ?? []
            }
          />
        ))}
      </div>
    </section>
  );
}
