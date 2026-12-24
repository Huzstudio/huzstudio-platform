'use client';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { DataState } from '@/components/data-state';
import { readOperational } from '@/lib/api/operational-read';
import { useResource } from '@/lib/api/use-resource';
import { vectorSchema, numericSample } from '@/lib/contracts/operations';
export function Metric({
  service,
  kind,
  title,
}: {
  service: string;
  kind: 'requests' | 'duration';
  title: string;
}) {
  const state = useResource(
    'admin/v1/operations/' + kind + '?service=' + service,
    vectorSchema,
    readOperational,
  );
  return (
    <LayerCard className="space-y-3 p-5">
      <h2 className="text-base font-semibold">{title}</h2>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : state.data.data.result.length ? (
        state.data.data.result.map((entry, index) => {
          const value = numericSample(entry.value[1]);
          return (
            <div key={index}>
              <p>
                {value === null
                  ? 'Ölçüm yok'
                  : new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 }).format(value) +
                    (kind === 'requests' ? ' istek/sn' : ' saniye')}
              </p>
              <p className="text-sm text-kumo-subtle">
                Örnek zamanı: {new Date(entry.value[0] * 1000).toLocaleString('tr-TR')}
              </p>
            </div>
          );
        })
      ) : (
        <p>Henüz ölçüm yok.</p>
      )}
    </LayerCard>
  );
}
