'use client';
import { useState } from 'react';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { useSession } from '@/components/panel-shell';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { Input } from '@cloudflare/kumo/components/input';
import { Feedback } from '@/components/feedback';
import { ConfirmAction } from '@/components/confirm-action';
import { billingCustomerSchema } from '@/lib/contracts/billing';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { readManaged } from '@/lib/api/operational-read';
import { useResource } from '@/lib/api/use-resource';
import {
  billingDetailSchema,
  billingProviderSchema,
  type BillingOrder,
} from '@/lib/contracts/billing';
import { BillingActions } from './billing-actions';
import { BillingOrders } from './billing-orders';
import { actions, date, money, period, status } from './format';
export function BillingDetail({ id }: { id: string }) {
  const session = useSession();
  const reconciliation = useMutation();
  const [reconcileReason, setReconcileReason] = useState('');
  const customer = useResource(
    'admin/v1/dine/billing/businesses/' + id + '/customer',
    billingCustomerSchema,
    readManaged,
  );
  const state = useResource(
    'admin/v1/dine/billing/businesses/' + id,
    billingDetailSchema,
    readManaged,
  );
  const provider = useResource(
    'admin/v1/dine/billing/businesses/' + id + '/provider',
    billingProviderSchema,
    readManaged,
  );
  const [selectedOrder, setSelectedOrder] = useState<BillingOrder>();
  const [revision, setRevision] = useState(0);
  if (!state.data || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const sub = state.data.subscription;
  function reload() {
    state.reload();
    provider.reload();
    customer.reload();
    setRevision((v) => v + 1);
  }
  return (
    <div className="space-y-6">
      <PageHeading
        title={sub.name + ' — abonelik'}
        description="Yerel erişim kaydı, Polar doğrulaması, ödeme geçmişi ve denetlenebilir yönetim işlemleri."
        action={<LinkButton href="/billing/subscriptions">Aboneliklere dön</LinkButton>}
      />
      <Button onClick={reload}>Tüm bilgileri yenile</Button>
      <DataTable
        rows={[
          ['Mevcut erişim', sub.tier === 'pro' ? 'Pro' : 'Free'],
          ['Kayıtlı dönem', period(sub.period)],
          ['Yerel durum', status(sub.status)],
          ['Sağlayıcıdaki kayıtlı durum', status(sub.providerStatus)],
          [
            'Sahip kullanıcılar',
            sub.ownersState === 'unavailable'
              ? 'Sahip bilgisi alınamadı'
              : sub.owners.map((x) => x.email ?? x.id).join(', ') || 'Sahip kaydı yok',
          ],
          ['Organizasyon kimliği', sub.organizationId],
          ['Müşteri kimliği', sub.customerId ?? '—'],
          ['Abonelik kimliği', sub.subscriptionId ?? '—'],
          ['Başlangıç', date(sub.startedAt)],
          ['Dönem sonu', date(sub.periodEnd)],
          ['Sonraki ödeme', sub.cancelAtPeriodEnd ? 'Yenileme kapalı' : date(sub.nextBilledAt)],
          [
            'Planlanan dönem',
            sub.pendingPlan ? period(sub.pendingPlan) + ' · ' + date(sub.pendingPlanAt) : '—',
          ],
          ['Son sağlayıcı eşitlemesi', date(sub.syncedAt)],
          ['Bekleyen komut', sub.pendingCommand ?? 'Yok'],
        ]}
        rowKey={(x) => x[0]}
        columns={[
          { label: 'Abonelik alanı', render: (x) => x[0] },
          { label: 'Değer', render: (x) => x[1] },
        ]}
      />
      <h2 className="text-lg font-semibold">Polar’dan anlık doğrulama</h2>
      {!provider.data || provider.error ? (
        <DataState loading={provider.loading} error={provider.error} retry={provider.reload} />
      ) : provider.data.subscription ? (
        <DataTable
          rows={[
            ['Sağlayıcı durumu', status(provider.data.subscription.status)],
            ['Dönem', period(provider.data.subscription.period)],
            [
              'Dönem tutarı',
              money(provider.data.subscription.amount, provider.data.subscription.currency),
            ],
            ['Dönem sonu', date(provider.data.subscription.periodEnd)],
            ['Yenileme', provider.data.subscription.cancelAtPeriodEnd ? 'Kapalı' : 'Açık'],
            [
              'Faturalama müşterisi',
              provider.data.subscription.customerName +
                ' · ' +
                provider.data.subscription.customerEmail,
            ],
            ['Kontrol zamanı', date(provider.data.checkedAt)],
          ]}
          rowKey={(x) => x[0]}
          columns={[
            { label: 'Sağlayıcı bilgisi', render: (x) => x[0] },
            { label: 'Değer', render: (x) => x[1] },
          ]}
        />
      ) : (
        <p className="text-sm text-kumo-subtle">
          Bu işletmede bağlı sağlayıcı aboneliği bulunmuyor.
        </p>
      )}
      <h2 className="text-lg font-semibold">Faturalama müşterisi ve ödeme yöntemi</h2>
      {!customer.data || customer.error ? (
        <DataState loading={customer.loading} error={customer.error} retry={customer.reload} />
      ) : (
        <DataTable
          rows={[
            ['Faturalama adı', customer.data.customer?.name ?? 'Yok'],
            ['E-posta', customer.data.customer?.email ?? 'Yok'],
            ['Adres', customer.data.customer?.address.join(', ') ?? 'Yok'],
            ['Vergi bilgisi', customer.data.customer?.tax_id ?? 'Yok'],
            [
              'Kart özeti',
              customer.data.card
                ? customer.data.card.brand +
                  ' •••• ' +
                  customer.data.card.last4 +
                  ' · ' +
                  customer.data.card.month +
                  '/' +
                  customer.data.card.year
                : 'Kayıtlı kart bulunmuyor',
            ],
            ['Ödeme yöntemi sayısı', String(customer.data.methodsCount)],
          ]}
          rowKey={(x) => x[0]}
          columns={[
            { label: 'Faturalama bilgisi', render: (x) => x[0] },
            { label: 'Değer', render: (x) => x[1] },
          ]}
        />
      )}
      {sub.pendingCommand && session.permissions.includes('products.dine.billing.manage') && (
        <section className="space-y-3">
          <h2 className="text-lg font-semibold">Bekleyen komutu sağlayıcıdan kontrol et</h2>
          <p className="text-sm text-kumo-subtle">
            Bu kontrol yeni iade veya tahsilat göndermez. Sağlayıcıda eşleşen sonuç bulunamazsa
            komut beklemede kalır.
          </p>
          <Input
            label="Mutabakat gerekçesi"
            value={reconcileReason}
            maxLength={500}
            onChange={(e) => setReconcileReason(e.target.value)}
          />
          <Feedback>{reconciliation.error}</Feedback>
          <Feedback success>{reconciliation.success}</Feedback>
          <ConfirmAction
            label="Komut durumunu kontrol et"
            title="Sağlayıcı sonucuyla mutabakat"
            description="Yalnız mevcut komutun sağlayıcı sonucu sorgulanır. Yeni para hareketi oluşturulmaz."
            disabled={reconciliation.busy || reconcileReason.trim().length < 5}
            onConfirm={() =>
              reconciliation.run(async () => {
                await write(
                  'admin/v1/dine/billing/businesses/' +
                    id +
                    '/commands/' +
                    sub.pendingCommand +
                    '/reconcile',
                  'POST',
                  { reason: reconcileReason },
                );
                reload();
              }, 'Sağlayıcı sonucu kontrol edildi; güncel komut durumunu inceleyin.')
            }
          />
        </section>
      )}
      <BillingActions
        key={sub.version + ':' + (selectedOrder?.id ?? '')}
        subscription={sub}
        selectedOrder={selectedOrder}
        reload={reload}
      />
      <h2 className="text-lg font-semibold">Ödemeler ve iadeler</h2>
      <BillingOrders
        key={revision}
        businessId={id}
        onOrders={
          session.permissions.includes('products.dine.billing.refund')
            ? (orders) => setSelectedOrder(orders[0])
            : undefined
        }
      />
      <h2 className="text-lg font-semibold">Yönetim işlem geçmişi</h2>
      <DataTable
        rows={state.data.commands}
        rowKey={(x) => x.id}
        columns={[
          { label: 'Komut', render: (x) => x.id },
          { label: 'Yönetici', render: (x) => x.actorId },
          { label: 'İşlem', render: (x) => actions[x.action] ?? x.action },
          { label: 'Gerekçe', render: (x) => x.reason },
          { label: 'Durum', render: (x) => status(x.status) },
          {
            label: 'Tutar',
            render: (x) =>
              x.amountMinor !== null && x.currency ? money(x.amountMinor, x.currency) : '—',
          },
          { label: 'Zaman', render: (x) => date(x.createdAt) },
          { label: 'Sağlayıcı referansı', render: (x) => x.providerId ?? '—' },
        ]}
      />
      <h2 className="text-lg font-semibold">Son yerel ödeme olayları</h2>
      <DataTable
        rows={state.data.events}
        rowKey={(x) => x.createdAt + x.code}
        columns={[
          { label: 'Olay', render: (x) => x.code },
          { label: 'Tarih', render: (x) => date(x.createdAt) },
        ]}
      />
      <p className="text-sm text-kumo-subtle">
        İlk 100 yönetim komutu ve son 50 ödeme olayı gösterilir. Sonucu belirsiz veya sağlayıcıda
        bekleyen komutlar otomatik tekrar edilmez.
      </p>
    </div>
  );
}
