'use client';
import { useSyncExternalStore } from 'react';
import { TimeseriesChart, ChartPalette } from '@cloudflare/kumo/components/chart';
import * as echarts from 'echarts/core';
import { LineChart } from 'echarts/charts';
import {
  GridComponent,
  TooltipComponent,
  BrushComponent,
  ToolboxComponent,
  AriaComponent,
} from 'echarts/components';
import { CanvasRenderer } from 'echarts/renderers';
echarts.use([
  LineChart,
  GridComponent,
  TooltipComponent,
  BrushComponent,
  ToolboxComponent,
  AriaComponent,
  CanvasRenderer,
]);
function subscribe(callback: () => void) {
  const observer = new MutationObserver(callback);
  observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-mode'] });
  return () => observer.disconnect();
}
export function SeriesChart({
  title,
  unit,
  data,
}: {
  title: string;
  unit: string;
  data: [number, number][];
}) {
  const dark = useSyncExternalStore(
    subscribe,
    () => document.documentElement.dataset.mode === 'dark',
    () => false,
  );
  return (
    <TimeseriesChart
      echarts={echarts}
      height={200}
      data={[{ name: title, data, color: ChartPalette.categorical(0, dark) }]}
      isDarkMode={dark}
      yAxisName={unit}
      yAxisTickFormat={(value) =>
        new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 2 }).format(value)
      }
      tooltipValueFormat={(value) =>
        new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 }).format(value) + ' ' + unit
      }
      tooltipTimestampFormat={(value) => new Date(value).toLocaleString('tr-TR')}
      ariaDescription={title + ' zaman içindeki ölçümleri'}
    />
  );
}
