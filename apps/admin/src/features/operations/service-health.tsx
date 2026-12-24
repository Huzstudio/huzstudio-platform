'use client';
import { Badge } from '@cloudflare/kumo/components/badge';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { readOperational } from '@/lib/api/operational-read';
import { healthSchema } from '@/lib/contracts/operations';
import { services } from './service-options';
const labels = {
  healthy: 'Sağlıklı',
  unhealthy: 'Hazır değil',
  unreachable: 'Ulaşılamıyor',
  unconfigured: 'Yapılandırılmamış',
};
export function ServiceHealth({ service }: { service: string }) {
  const state = useResource(
    'admin/v1/operations/health?service=' + service,
    healthSchema,
    readOperational,
  );
  return (
    <section className="space-y-3">
      <h2 className="text-lg font-semibold">Servis sağlığı</h2>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data}
          rowKey={(row) => row.service}
          columns={[
            {
              label: 'Servis',
              render: (row) =>
                services.find((item) => item.value === row.service)?.label ?? row.service,
            },
            {
              label: 'Liveness',
              render: (row) => (
                <Badge variant={row.liveness === 'healthy' ? 'success' : 'warning'}>
                  {labels[row.liveness]}
                </Badge>
              ),
            },
            {
              label: 'Readiness',
              render: (row) => (
                <Badge variant={row.readiness === 'healthy' ? 'success' : 'warning'}>
                  {labels[row.readiness]}
                </Badge>
              ),
            },
            {
              label: 'Kontrol zamanı',
              render: (row) => new Date(row.checkedAt).toLocaleString('tr-TR'),
            },
          ]}
        />
      )}
      <p className="text-sm text-kumo-subtle">
        Readiness uygulamanın hazır olma ve yapılandırılmış bağımlılık kontrolleridir. Tek başına
        bütün altyapının sağlıklı olduğunu kanıtlamaz.
      </p>
    </section>
  );
}
