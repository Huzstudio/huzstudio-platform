'use client';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { numericSample } from '@/lib/contracts/operations';
import { SeriesChart } from './series-chart';
export function MetricSeries({
  title,
  unit,
  values,
  scale = 1,
  compact = false,
}: {
  title: string;
  unit: string;
  values: [number, string][];
  scale?: number;
  compact?: boolean;
}) {
  const latest = values.at(-1);
  const lastValue = latest ? numericSample(latest[1]) : null;
  const points = values.map(([time, value]): [number, number] => [
    time * 1000,
    (numericSample(value) ?? Number.NaN) * scale,
  ]);
  const hasData = points.some(([, value]) => Number.isFinite(value));
  return (
    <LayerCard className="min-w-0 space-y-3 p-5">
      <h3 className="text-base font-semibold">{title}</h3>
      <p>
        {lastValue === null
          ? 'Ölçüm yok'
          : new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 }).format(lastValue * scale) +
            ' ' +
            unit}
      </p>
      {latest && (
        <p className="text-sm text-kumo-subtle">
          Örnek zamanı: {new Date(latest[0] * 1000).toLocaleString('tr-TR')}
        </p>
      )}
      {!compact &&
        (hasData ? (
          <SeriesChart title={title} unit={unit} data={points} />
        ) : (
          <p className="text-sm text-kumo-subtle">
            Seçili aralıkta ölçüm yok. Telemetri ve toplama bağlantısını kontrol edin.
          </p>
        ))}
    </LayerCard>
  );
}
