'use client';
import { useState } from 'react';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { useMutation } from '@/lib/api/use-mutation';
import { readManaged } from '@/lib/api/operational-read';
import { write } from '@/lib/api/client';
import { catalogHistorySchema, catalogCommandSchema } from '@/lib/contracts/catalog';
import { date } from '@/features/billing/format';
export const catalogActions: Record<string, string> = {
  'product-update': 'Ürün / fiyat güncelleme',
  'discount-create': 'Kupon oluşturma',
  'discount-update': 'Kupon güncelleme',
  'discount-delete': 'Kupon silme',
  reconcile: 'Sonuç mutabakatı',
};
export function CatalogHistory() {
  const session = useSession();
  const manage = session.permissions.includes('products.dine.billing.catalog.manage');
  const [now, setNow] = useState(() => Date.now());
  const [page, setPage] = useState(1);
  const [reason, setReason] = useState('');
  const [outcome, setOutcome] = useState('');
  const mutation = useMutation();
  const state = useResource(
    'admin/v1/dine/billing/catalog/commands?page=' + page,
    catalogHistorySchema,
    readManaged,
  );
  return (
    <div className="space-y-5">
      <PageHeading
        title="Katalog işlem geçmişi"
        description="Fiyat ve kupon işlemlerinin kalıcı kayıtları ve sağlayıcı sonucunun mutabakatı."
        action={<LinkButton href="/billing/discounts">İndirim kuponları</LinkButton>}
      />
      <Feedback>{mutation.error}</Feedback>
      {outcome && <p role="status">{outcome}</p>}
      <p className="text-sm text-kumo-subtle">
        Bekleyen veya sonucu belirsiz işlem yeni katalog yazmalarını engeller. Mutabakat en az iki
        dakika sonra yalnız sağlayıcıyı okuyarak sonucu doğrular; yeni kupon veya fiyat göndermez.
        Sonuç bulunamazsa kayıt belirsiz kalır.
      </p>
      {manage && (
        <Input
          label="Mutabakat gerekçesi"
          value={reason}
          maxLength={500}
          onChange={(e) => setReason(e.target.value)}
        />
      )}
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(x) => x.id}
            empty="Henüz katalog işlemi yok."
            columns={[
              {
                label: 'İşlem / kimlik',
                render: (x) => (
                  <>
                    {catalogActions[x.action] ?? x.action}
                    <br />
                    {x.id}
                  </>
                ),
              },
              {
                label: 'Durum',
                render: (x) =>
                  ({
                    completed: 'Tamamlandı',
                    checked: 'Kontrol edildi',
                    rejected: 'Sağlayıcı reddetti',
                    pending: 'İşleniyor / sonuç bekleniyor',
                    unknown: 'Sonuç belirsiz',
                  })[x.status] ?? x.status,
              },
              { label: 'Aktör', render: (x) => x.actor },
              {
                label: 'Hedef / sağlayıcı',
                render: (x) => x.targetId ?? x.providerId ?? 'Yeni kupon',
              },
              { label: 'Gerekçe', render: (x) => x.reason },
              { label: 'Zaman', render: (x) => date(x.createdAt) },
              {
                label: 'Eylem',
                render: (x) =>
                  manage && (x.status === 'pending' || x.status === 'unknown') ? (
                    <ConfirmAction
                      label="Mutabakat yap"
                      title="Sağlayıcı sonucunu kontrol et"
                      description="Yalnız okuma yapılacak. Eşleşme bulunamazsa işlem belirsiz kalır."
                      disabled={
                        mutation.busy ||
                        reason.trim().length < 5 ||
                        now - Date.parse(x.createdAt) < 120000
                      }
                      onConfirm={() =>
                        mutation.run(async () => {
                          const response = await write(
                            'admin/v1/dine/billing/catalog/commands/' + x.id + '/reconcile',
                            'POST',
                            { reason },
                          );
                          const result = catalogCommandSchema.parse(await response.json());
                          setOutcome(
                            result.status === 'completed'
                              ? 'Sağlayıcı sonucu doğrulandı.'
                              : 'Henüz kesin sonuç bulunamadı; yeni işlem gönderilmedi.',
                          );
                          state.reload();
                        })
                      }
                    />
                  ) : (
                    '—'
                  ),
              },
            ]}
          />
          <div className="flex flex-wrap gap-3">
            <Button disabled={page <= 1} onClick={() => setPage((x) => x - 1)}>
              Önceki
            </Button>
            <span className="text-sm">
              Sayfa {page} / {state.data.pages}
            </span>
            <Button disabled={page >= state.data.pages} onClick={() => setPage((x) => x + 1)}>
              Sonraki
            </Button>
            <Button
              onClick={() => {
                setNow(Date.now());
                state.reload();
              }}
            >
              Durumları yenile
            </Button>
          </div>
        </>
      )}
    </div>
  );
}
