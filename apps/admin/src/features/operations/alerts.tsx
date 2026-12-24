'use client';
import { Badge } from '@cloudflare/kumo/components/badge';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useResource } from '@/lib/api/use-resource';
import { readOperational } from '@/lib/api/operational-read';
import { alertsSchema, matrixSchema, numericSample } from '@/lib/contracts/operations';
const names: Record<string, string> = {
  HuzstudioNotReady: 'Servis hazır değil',
  HuzstudioTelemetryMissing: 'Telemetri kesildi',
  HuzstudioHighErrorRate: 'Yüksek 5xx oranı',
  HuzstudioSlowRequests: 'Yavaş yanıtlar',
  HuzstudioHighCpu: 'Yüksek CPU',
  HuzstudioHighMemory: 'Yüksek bellek',
  HuzstudioDatabaseUnavailable: 'Veritabanı ölçümü yok',
};
const summaries: Record<string, string> = {
  HuzstudioNotReady: 'Readiness değeri 0.',
  HuzstudioTelemetryMissing: 'En az 2 dakikadır kaynak ölçümü gelmiyor.',
  HuzstudioHighErrorRate: 'Son 5 dakikanın 5xx oranı %5 üzerinde.',
  HuzstudioSlowRequests: 'p95 yanıt süresi 1 saniye üzerinde.',
  HuzstudioHighCpu: 'Uygulama CPU kullanımı %80 üzerinde.',
  HuzstudioHighMemory: 'Uygulama belleği 1 GiB üzerinde.',
  HuzstudioDatabaseUnavailable: 'Kendi veritabanı istatistikleri okunamıyor.',
};
export function Alerts({ service, window }: { service: string; window: string }) {
  const state = useResource(
    'admin/v1/operations/alerts?service=' + service,
    alertsSchema,
    readOperational,
  );
  const history = useResource(
    'admin/v1/operations/alert-history?' + new URLSearchParams({ service, window }),
    matrixSchema,
    readOperational,
  );
  return (
    <section className="space-y-5">
      <h2 className="text-lg font-semibold">Uyarı kuralları ve durumları</h2>
      <p className="text-sm text-kumo-subtle">
        Kurallar Prometheus tarafından 30 saniyede bir değerlendirilir. Bekleme süresi dolunca uyarı
        etkinleşir. Eşikler sürümlenen altyapı yapılandırmasında tutulur. Henüz e-posta/SMS
        bildirimi gönderilmez.
      </p>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data.items}
          rowKey={(row) => row.name}
          empty="Bu servis için uyarı kuralı bulunamadı. Kural yapılandırmasını kontrol edin."
          columns={[
            {
              label: 'Kural / eşik',
              render: (row) => (
                <div>
                  <p>{names[row.name] ?? row.name}</p>
                  <p className="text-sm text-kumo-subtle">{summaries[row.name] ?? row.summary}</p>
                </div>
              ),
            },
            {
              label: 'Durum',
              render: (row) => (
                <Badge
                  variant={
                    row.health !== 'ok'
                      ? 'warning'
                      : row.state === 'firing'
                        ? 'error'
                        : row.state === 'pending'
                          ? 'warning'
                          : 'secondary'
                  }
                >
                  {row.health !== 'ok'
                    ? 'Değerlendirilemedi'
                    : ({ firing: 'Etkin', pending: 'Bekliyor', inactive: 'Eşik aşılmadı' }[
                        row.state
                      ] ?? row.state)}
                </Badge>
              ),
            },
            { label: 'Önem', render: (row) => (row.severity === 'critical' ? 'Kritik' : 'Uyarı') },
            { label: 'Bekleme', render: (row) => row.holdSeconds + ' sn' },
            {
              label: 'Son değerlendirme',
              render: (row) => new Date(row.lastEvaluation).toLocaleString('tr-TR'),
            },
          ]}
        />
      )}
      <h2 className="text-lg font-semibold">Seçili aralıkta etkin uyarılar</h2>
      {!history.data || history.error ? (
        <DataState loading={history.loading} error={history.error} retry={history.reload} />
      ) : (
        <DataTable
          rows={history.data.data.result.filter((row) =>
            row.values.some(([, value]) => numericSample(value) === 1),
          )}
          rowKey={(row) => row.metric.alertname}
          empty="Seçili aralıkta etkin uyarı örneği bulunamadı. Bu sonuç eksik telemetriyi sağlıklı kabul etmez."
          columns={[
            {
              label: 'Uyarı',
              render: (row) => names[row.metric.alertname] ?? row.metric.alertname,
            },
            {
              label: 'İlk örnek',
              render: (row) =>
                new Date(
                  row.values.find(([, value]) => numericSample(value) === 1)![0] * 1000,
                ).toLocaleString('tr-TR'),
            },
            {
              label: 'Son örnek',
              render: (row) =>
                new Date(
                  row.values.filter(([, value]) => numericSample(value) === 1).at(-1)![0] * 1000,
                ).toLocaleString('tr-TR'),
            },
          ]}
        />
      )}
    </section>
  );
}
