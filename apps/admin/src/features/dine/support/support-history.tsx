'use client';
import { Button } from '@cloudflare/kumo/components/button';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { objectsSchema, text, when } from './support-contracts';
function operationLabel(operation: string): string {
  const method = operation.split(' ')[0],
    path = operation.split('/').slice(7).join('/');
  if (path.includes('support-notes'))
    return method === 'POST' ? 'Destek notu ekle' : 'Destek durumunu değiştir';
  if (path === 'workspace')
    return method === 'POST' ? 'İşletme oluştur' : 'İşletme bilgilerini güncelle';
  if (path.includes('restore')) return 'Yedeği veya yayını taslak olarak geri yükle';
  if (path.includes('publication')) return 'Yayın durumunu değiştir';
  if (path.includes('backups')) return 'Menü yedeği oluştur';
  if (path.includes('domains')) return 'Domain yönetimi';
  if (path.includes('assets')) return 'Medya yönetimi';
  if (path.includes('experience')) return 'Görünüm ve çevirileri güncelle';
  if (path.includes('duplicate')) return 'İçeriği kopyala';
  if (path.includes('reorder') || path.includes('shift')) return 'İçerik sıralamasını değiştir';
  const target = path.includes('products')
    ? 'Ürün'
    : path.includes('categories')
      ? 'Kategori'
      : 'Menü';
  return target + (method === 'POST' ? ' oluştur' : method === 'DELETE' ? ' sil' : ' güncelle');
}
import type { SupportActions } from './use-support';
export function SupportHistory({ support }: { support: SupportActions }) {
  const state = useResource(support.path + '/support-history', objectsSchema);
  return (
    <div className="space-y-4">
      <h2 className="text-lg font-semibold">Destek işlem geçmişi</h2>
      <p className="text-sm text-kumo-subtle">
        Son 100 işlem. Bekleyen veya sonucu belirsiz bir işlemi tekrar oluşturmadan önce müşteri
        kaydını kontrol edin.
      </p>
      <Button variant="secondary" onClick={state.reload}>
        Geçmişi yenile
      </Button>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data}
          rowKey={(r) => text(r.id)}
          columns={[
            { label: 'Zaman (İstanbul)', render: (r) => when(r.created_at) },
            {
              label: 'Yönetici',
              render: (r) => <span className="break-all">{text(r.actor)}</span>,
            },
            {
              label: 'İşlem',
              render: (r) => operationLabel(text(r.operation)),
            },
            { label: 'Gerekçe', render: (r) => text(r.reason) },
            {
              label: 'Sonuç',
              render: (r) =>
                ({
                  completed: 'Tamamlandı',
                  pending: 'Bekliyor',
                  unknown: 'Sonuç belirsiz',
                  rejected: 'Reddedildi',
                })[text(r.status)] ?? text(r.status),
            },
          ]}
        />
      )}
    </div>
  );
}
