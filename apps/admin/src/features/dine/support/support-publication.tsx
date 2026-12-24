'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { ConfirmAction } from '@/components/confirm-action';
import { useResource } from '@/lib/api/use-resource';
import { objectsSchema, obj, rows, text, when, type SupportData } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportPublication({
  support,
  menuId,
  draft,
  reload,
}: {
  support: SupportActions;
  menuId: string;
  draft: SupportData;
  reload: () => void;
}) {
  const versions = useResource(support.path + '/menus/' + menuId + '/versions', objectsSchema);
  const publication = obj(draft.publication);
  const [preview, setPreview] = useState(false);
  const snapshot = obj(draft.snapshot),
    published = obj(draft.published_snapshot);
  const products = rows(snapshot.categories).flatMap((c) => rows(c.products));
  const old = rows(published.categories).flatMap((c) => rows(c.products));
  const changes = products.filter(
    (p) => JSON.stringify(p) !== JSON.stringify(old.find((o) => o.id === p.id)),
  ).length;
  return (
    <div className="space-y-5">
      <p className="text-sm">
        {publication.is_published ? 'Menü yayında.' : 'Menü yayında değil.'} Yayın revizyonu:{' '}
        {Number(publication.revision ?? 0)}. Son yayına göre {changes} yeni veya değişmiş,{' '}
        {old.filter((p) => !products.some((n) => n.id === p.id)).length} kaldırılmış ürün var.
      </p>
      <div className="flex flex-wrap gap-3">
        <Button variant="secondary" onClick={() => setPreview(!preview)}>
          Taslağı önizle
        </Button>
        {support.can('publication.manage') &&
          ['publish', 'unpublish'].map((operation) => (
            <ConfirmAction
              key={operation}
              label={operation === 'publish' ? 'Menüyü yayınla' : 'Yayından kaldır'}
              title={operation === 'publish' ? 'Menüyü yayınla' : 'Yayından kaldır'}
              description={
                operation === 'publish'
                  ? 'Bu taslak müşterilere gösterilecek. İşletmedeki diğer menünün yayını kapanabilir.'
                  : 'Müşteriler bu menüyü göremeyecek.'
              }
              disabled={support.busy || (operation === 'unpublish' && !publication.is_published)}
              destructive={operation === 'unpublish'}
              onConfirm={async () => {
                const ok = await support.save('/menus/' + menuId + '/publication', 'POST', {
                  operation,
                  expected_source_token: draft.source_token,
                  expected_revision: publication.revision ?? 0,
                });
                if (ok) reload();
                return ok;
              }}
            />
          ))}
        {support.can('content.manage') && (
          <ConfirmAction
            label="Yedek oluştur"
            title="Menü yedeği oluştur"
            description="Menünün güncel taslağı yedeklenir."
            disabled={support.busy}
            onConfirm={() => support.save('/menus/' + menuId + '/backups', 'POST', {})}
          />
        )}
      </div>
      {preview && (
        <section className="space-y-3">
          <h3 className="text-base font-semibold">Taslak önizlemesi</h3>
          <p>
            {text(snapshot.name)} · {text(snapshot.description)}
          </p>
          {rows(snapshot.categories).map((c) => (
            <div key={text(c.id)}>
              <h4 className="font-medium">{text(c.name)}</h4>
              <DataTable
                rows={rows(c.products)}
                rowKey={(p) => text(p.id)}
                columns={[
                  { label: 'Ürün', render: (p) => text(p.name) },
                  { label: 'Açıklama', render: (p) => text(p.description) },
                  {
                    label: 'Fiyat',
                    render: (p) =>
                      (Number(p.price_minor) / 100).toLocaleString('tr-TR') +
                      ' ' +
                      text(snapshot.currency),
                  },
                ]}
              />
            </div>
          ))}
        </section>
      )}
      <h3 className="text-base font-semibold">Önceki yayınlar</h3>
      {!versions.data || versions.error ? (
        <DataState loading={versions.loading} error={versions.error} retry={versions.reload} />
      ) : (
        <DataTable
          rows={versions.data}
          rowKey={(r) => text(r.id)}
          columns={[
            { label: 'Sürüm', render: (r) => Number(r.version) },
            { label: 'Tarih', render: (r) => when(r.created_at) },
            {
              label: 'İşlem',
              render: (r) =>
                support.can('backups.manage') && (
                  <ConfirmAction
                    label="Taslak olarak geri yükle"
                    title="Önceki yayını geri yükle"
                    description="Bu yayın yeni bir menü taslağı olarak oluşturulur. Mevcut yayın korunur; yayınlama ayrıca yapılmalıdır. Plan limitleri uygulanır."
                    disabled={support.busy}
                    onConfirm={() =>
                      support.save(
                        '/menus/' + menuId + '/versions/' + r.id + '/restore',
                        'POST',
                        {},
                      )
                    }
                  />
                ),
            },
          ]}
        />
      )}
    </div>
  );
}
