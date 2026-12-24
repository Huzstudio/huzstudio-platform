'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useResource } from '@/lib/api/use-resource';
import { readOperational } from '@/lib/api/operational-read';
import { logsSchema } from '@/lib/contracts/operations';
export function Logs({ service, window }: { service: string; window: string }) {
  const [draft, setDraft] = useState('');
  const [search, setSearch] = useState('');
  const [level, setLevel] = useState('all');
  const state = useResource(
    'admin/v1/operations/logs?' + new URLSearchParams({ service, window, level, search }),
    logsSchema,
    readOperational,
  );
  const rows =
    state.data?.data.result
      .flatMap((stream, streamIndex) =>
        stream.values.map(([time, line], index) => ({
          id: streamIndex + '-' + time + '-' + index,
          time,
          line,
          labels: stream.stream,
        })),
      )
      .sort((a, b) => b.time.localeCompare(a.time))
      .slice(0, 100) ?? [];
  return (
    <section className="space-y-4">
      <h2 className="text-lg font-semibold">Operasyon kayıtları</h2>
      <form
        className="flex flex-wrap items-end gap-4"
        onSubmit={(e) => {
          e.preventDefault();
          setSearch(draft);
        }}
      >
        <Input
          label="Log metninde ara"
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          maxLength={100}
        />
        <Choice
          label="Log seviyesi"
          value={level}
          onChange={setLevel}
          options={[
            { value: 'all', label: 'Tüm seviyeler' },
            { value: 'info', label: 'Bilgi' },
            { value: 'warning', label: 'Uyarı' },
            { value: 'error', label: 'Hata' },
          ]}
        />
        <Button type="submit">Logları ara</Button>
      </form>
      <p className="text-sm text-kumo-subtle">
        Seçili zaman aralığının en yeni 100 kaydı. 100 kayda ulaşıldığında aralığı veya aramayı
        daraltın. Denetim olayları bu listeye dahil değildir.
      </p>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={rows}
          rowKey={(row) => row.id}
          empty="Seçili filtrelerde operasyon kaydı bulunamadı."
          columns={[
            {
              label: 'Zaman',
              render: (row) =>
                new Date(Number(BigInt(row.time) / 1000000n)).toLocaleString('tr-TR'),
            },
            {
              label: 'Seviye',
              render: (row) =>
                ({ Information: 'Bilgi', Warning: 'Uyarı', Error: 'Hata' })[
                  row.labels.severity_text
                ] ??
                row.labels.detected_level ??
                'Bilinmiyor',
            },
            {
              label: 'Yöntem / durum',
              render: (row) => [row.labels.Method, row.labels.Status].filter(Boolean).join(' · '),
            },
            {
              label: 'Operasyon kaydı',
              render: (row) => (
                <div className="max-w-2xl break-all">
                  <code>{row.labels.Route ?? row.line}</code>
                  {row.labels.Route && (
                    <p className="text-sm text-kumo-subtle">
                      {row.labels.Method} isteği {row.labels.Status} durumuyla tamamlandı.
                    </p>
                  )}
                </div>
              ),
            },
          ]}
        />
      )}
    </section>
  );
}
