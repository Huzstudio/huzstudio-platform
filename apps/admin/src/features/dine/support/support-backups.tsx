'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useResource } from '@/lib/api/use-resource';
import { read } from '@/lib/api/client';
import {
  objectSchema,
  supportPageSchema,
  text,
  rows,
  obj,
  when,
  type SupportData,
} from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportBackups({ support }: { support: SupportActions }) {
  const [page, setPage] = useState(1),
    [preview, setPreview] = useState<SupportData | null>(null),
    [archive, setArchive] = useState<SupportData | null>(null),
    [error, setError] = useState('');
  const state = useResource(
    support.path + '/backups?page=' + page + '&pageSize=25',
    supportPageSchema,
  );
  async function inspect(id: string) {
    try {
      setPreview(await read(support.path + '/backups/' + id, objectSchema));
    } catch {
      setError('Yedek önizlemesi alınamadı.');
    }
  }
  return (
    <div className="space-y-5">
      <h2 className="text-lg font-semibold">Yedekler ve arşiv</h2>
      <p className="text-sm text-kumo-subtle">
        Geri yükleme yeni bir menü taslağı oluşturur. Mevcut menünün ve yayının üzerine yazılmaz.
        Yedek oluşturmak için Menüler → Yayın bölümünü kullanın.
      </p>
      <Feedback>{error}</Feedback>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(r) => text(r.id)}
            columns={[
              { label: 'Yedek', render: (r) => text(r.name) },
              { label: 'Tarih', render: (r) => when(r.created_at) },
              { label: 'Geri yüklenme', render: (r) => when(r.restored_at) },
              {
                label: 'İşlem',
                render: (r) => (
                  <div className="flex gap-2">
                    <Button variant="secondary" onClick={() => inspect(text(r.id))}>
                      Önizle
                    </Button>
                    <Button
                      variant="secondary"
                      onClick={async () => {
                        try {
                          const data = await read(support.path + '/backups/' + r.id, objectSchema);
                          const url = URL.createObjectURL(
                            new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' }),
                          );
                          const a = document.createElement('a');
                          a.href = url;
                          a.download = 'menu-yedegi.json';
                          a.click();
                          URL.revokeObjectURL(url);
                        } catch {
                          setError('Yedek indirilemedi.');
                        }
                      }}
                    >
                      İndir
                    </Button>
                    {support.can('backups.manage') && (
                      <ConfirmAction
                        label="Geri yükle"
                        title="Yedeği yeni taslak olarak geri yükle"
                        description="Yeni bir menü oluşturulur. Plan limitleri uygulanır; yayın ayrıca yapılır."
                        disabled={support.busy}
                        onConfirm={async () => {
                          const ok = await support.save(
                            '/backups/' + r.id + '/restore',
                            'POST',
                            {},
                          );
                          if (ok) state.reload();
                          return ok;
                        }}
                      />
                    )}
                  </div>
                ),
              },
            ]}
          />
          <div className="flex gap-3">
            <Button disabled={page === 1} onClick={() => setPage((p) => p - 1)}>
              Önceki
            </Button>
            <Button
              disabled={page * 25 >= (state.data.count ?? 0)}
              onClick={() => setPage((p) => p + 1)}
            >
              Sonraki
            </Button>
          </div>
        </>
      )}
      {preview && (
        <section className="space-y-3">
          <h3 className="text-base font-semibold">{text(obj(preview.menu).name)}</h3>
          <DataTable
            rows={rows(preview.categories)}
            rowKey={(r) => text(r.id) || text(r.name)}
            columns={[
              { label: 'Kategori', render: (r) => text(r.name) },
              { label: 'Ürün sayısı', render: (r) => rows(r.products).length },
            ]}
          />
          <Button variant="secondary" onClick={() => setPreview(null)}>
            Önizlemeyi kapat
          </Button>
        </section>
      )}
      <Input
        label="Menü arşivi içe aktar (JSON, en fazla 2 MB)"
        type="file"
        accept="application/json,.json"
        disabled={support.busy || !support.can('backups.manage')}
        onChange={async (e) => {
          setError('');
          setArchive(null);
          const file = e.target.files?.[0];
          if (!file) return;
          if (file.size > 2 * 1024 * 1024) {
            setError('Arşiv boyutu 2 MB sınırını aşıyor.');
            return;
          }
          try {
            const value = await file.text();
            const data = objectSchema.parse(JSON.parse(value));
            if (!data.menu || !Array.isArray(data.categories)) throw Error();
            setArchive(data);
          } catch {
            setError('Geçerli bir Dine menü arşivi seçin.');
          }
        }}
      />
      {archive && (
        <p className="text-sm">
          {text(obj(archive.menu).name)} · {rows(archive.categories).length} kategori
        </p>
      )}
      {support.can('backups.manage') && (
        <ConfirmAction
          label="Arşivi içe aktar"
          title="Arşivden yeni menü oluştur"
          description="Yeni taslak oluşturulur. Görsellerin bu işletmeye ait olması ve plan limitlerinin uygun olması gerekir."
          disabled={support.busy || !archive}
          onConfirm={() => support.save('/archives/import', 'POST', archive!)}
        />
      )}
    </div>
  );
}
