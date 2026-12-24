'use client';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useResource } from '@/lib/api/use-resource';
import { readOperational } from '@/lib/api/operational-read';
import { vectorSchema, numericSample } from '@/lib/contracts/operations';
export function SlowEndpoints({ service }: { service: string }) {
  const state = useResource(
    'admin/v1/operations/endpoints?service=' + service,
    vectorSchema,
    readOperational,
  );
  return (
    <section className="space-y-3">
      <h2 className="text-lg font-semibold">En yavaş uç noktalar</h2>
      <p className="text-sm text-kumo-subtle">
        Son 5 dakikanın p95 süresine göre en fazla 10 route şablonu. Kullanıcı kimliği veya gerçek
        URL içermez.
      </p>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data.data.result.filter((row) => numericSample(row.value[1]) !== null)}
          rowKey={(row) => (row.metric.method ?? '') + (row.metric.route ?? '')}
          columns={[
            { label: 'Yöntem', render: (row) => row.metric.method },
            {
              label: 'Route şablonu',
              render: (row) => <code className="break-all">{row.metric.route}</code>,
            },
            { label: 'p95 (sn)', render: (row) => numericSample(row.value[1])?.toFixed(3) },
            {
              label: 'Örnek zamanı',
              render: (row) => new Date(row.value[0] * 1000).toLocaleString('tr-TR'),
            },
          ]}
        />
      )}
    </section>
  );
}
