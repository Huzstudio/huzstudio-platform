'use client';
import { useState } from 'react';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { readManaged } from '@/lib/api/operational-read';
import { useResource } from '@/lib/api/use-resource';
import {
  billingSettingsSchema,
  billingCatalogSchema,
  billingWebhooksSchema,
} from '@/lib/contracts/billing';
import { date, money } from './format';
const accessStatus = (value: string) =>
  ({
    available: 'Erişim doğrulandı',
    missing_permission: 'Sağlayıcı anahtarında yetki eksik',
    unavailable: 'Doğrulanamadı',
    unconfigured: 'Yapılandırılmamış',
  })[value] ?? value;
export function BillingSettings() {
  const [page, setPage] = useState(1);
  const webhooks = useResource(
    'admin/v1/dine/billing/webhooks?page=' + page,
    billingWebhooksSchema,
    readManaged,
  );
  const state = useResource('admin/v1/dine/billing/settings', billingSettingsSchema, readManaged);
  const prices = useResource('admin/v1/dine/billing/catalog', billingCatalogSchema, readManaged);
  return (
    <div className="space-y-5">
      <PageHeading
        title="Ödeme altyapısı"
        description="Polar bağlantısı, satış kapısı, ürünler ve yerel ödeme işleme göstergeleri. Anahtarlar ve webhook sırları görüntülenmez."
        action={<LinkButton href="/billing/subscriptions">Abonelikler</LinkButton>}
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={[
            ['Sağlayıcı', state.data.provider],
            ['Ortam', state.data.environment],
            ['Merchant erişimi yapılandırılmış', state.data.configured ? 'Evet' : 'Hayır'],
            ['Canlı satış izni', state.data.liveSalesEnabled ? 'Açık' : 'Kapalı'],
            ['Ödemeleri okuma (orders:read)', accessStatus(state.data.ordersReadAccess)],
            [
              'Abonelikleri okuma (subscriptions:read)',
              accessStatus(state.data.subscriptionsReadAccess),
            ],
            ['İadeleri okuma (refunds:read)', accessStatus(state.data.refundsReadAccess)],
            [
              'Webhook imza anahtarı yapılandırılmış',
              state.data.webhookConfigured ? 'Evet' : 'Hayır',
            ],
            ['Webhook yolu', state.data.webhookPath],
            ['Aylık ürün kimliği', state.data.monthlyProductId || 'Tanımlanmadı'],
            ['Yıllık ürün kimliği', state.data.annualProductId || 'Tanımlanmadı'],
            ['Sonucu bekleyen komutlar', String(state.data.pendingCommands)],
            [
              'Son 24 saatte hatalı webhook işlemleri',
              String(state.data.failedWebhooksLast24Hours),
            ],
            [
              'Son doğrulanmış webhook',
              state.data.lastWebhook
                ? state.data.lastWebhook.code + ' · ' + date(state.data.lastWebhook.createdAt)
                : 'Henüz gözlem yok',
            ],
            [
              'Son yerel ödeme olayı',
              state.data.lastBillingEvent
                ? state.data.lastBillingEvent.code +
                  ' · ' +
                  date(state.data.lastBillingEvent.createdAt)
                : 'Henüz kayıt yok',
            ],
            ['Kontrol zamanı', date(state.data.checkedAt)],
          ]}
          rowKey={(x) => x[0]}
          columns={[
            { label: 'Ayar', render: (x) => x[0] },
            { label: 'Durum', render: (x) => x[1] },
          ]}
        />
      )}
      <p className="text-sm text-kumo-subtle">
        Anahtarın tanımlı olması tüm ödeme yetkilerinin açık olduğu anlamına gelmez. Eksik kapsamlar
        Polar’daki mevcut anahtarın yetkileri korunarak tamamlanmalıdır. Yönetim işlemleri ayrıca
        subscriptions:write ve iadeler refunds:write gerektirir; yazma yetkileri gerçek para
        hareketiyle test edilmez.
      </p>
      <h2 className="text-lg font-semibold">Güncel ürün fiyatları</h2>
      {!prices.data || prices.error ? (
        <DataState loading={prices.loading} error={prices.error} retry={prices.reload} />
      ) : (
        <DataTable
          rows={[
            ['Aylık Pro', money(prices.data.monthly.amount, prices.data.monthly.currency)],
            ['Yıllık Pro', money(prices.data.annual.amount, prices.data.annual.currency)],
          ]}
          rowKey={(x) => x[0]}
          columns={[
            { label: 'Ürün', render: (x) => x[0] },
            { label: 'Katalog fiyatı', render: (x) => x[1] },
          ]}
        />
      )}
      <h2 className="text-lg font-semibold">Webhook işleme geçmişi</h2>
      {!webhooks.data || webhooks.error ? (
        <DataState loading={webhooks.loading} error={webhooks.error} retry={webhooks.reload} />
      ) : (
        <>
          <DataTable
            rows={webhooks.data.items}
            rowKey={(x) => x.id}
            empty="Henüz doğrulanmış webhook teslim kaydı bulunmuyor."
            columns={[
              { label: 'Teslim kaydı', render: (x) => x.id },
              {
                label: 'Sonuç',
                render: (x) =>
                  ({
                    processing: 'İşleniyor / sonuç bekleniyor',
                    processed: 'İşlendi',
                    no_change: 'Eşleşen değişiklik yok',
                    ignored: 'Abonelik dışı olay',
                    failed: 'İşleme başarısız',
                  })[x.code] ?? x.code,
              },
              { label: 'Alınma zamanı', render: (x) => date(x.createdAt) },
            ]}
          />
          <div className="flex gap-3">
            <Button disabled={page <= 1} onClick={() => setPage((v) => v - 1)}>
              Önceki
            </Button>
            <Button disabled={page >= webhooks.data.pages} onClick={() => setPage((v) => v + 1)}>
              Sonraki
            </Button>
            <Button onClick={webhooks.reload}>Teslimleri yenile</Button>
          </div>
        </>
      )}
      <p className="text-sm text-kumo-subtle">
        Yapılandırma bilgisi, webhook tesliminin veya ödeme başarısının kanıtı değildir. Son yerel
        olay yalnız başarılı işlenen kayıtları kapsar. Fiyatlar vergi ve indirim öncesi katalog
        tutarıdır.
      </p>
    </div>
  );
}
