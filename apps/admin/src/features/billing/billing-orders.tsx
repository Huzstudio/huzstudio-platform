'use client';
import { useState } from 'react';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { Choice } from '@/components/choice';
import { readManaged } from '@/lib/api/operational-read';
import { useResource } from '@/lib/api/use-resource';
import { ordersSchema, type BillingOrder } from '@/lib/contracts/billing';
import { date, money, status } from './format';
export function BillingOrders({
  businessId,
  onOrders,
}: {
  businessId?: string;
  onOrders?: (orders: BillingOrder[]) => void;
}) {
  const [page, setPage] = useState(1);
  const [filter, setFilter] = useState('');
  const state = useResource(
    'admin/v1/dine/billing/orders?' +
      new URLSearchParams({
        page: String(page),
        status: filter,
        ...(businessId ? { businessId } : {}),
      }),
    ordersSchema,
    readManaged,
  );
  return (
    <section className="space-y-5">
      {!businessId && (
        <PageHeading
          title="Ödemeler ve iadeler"
          description="Polar’dan okunan Dine siparişleri: tutar, vergi, indirim, ödeme ve iade durumu."
          action={<LinkButton href="/billing/subscriptions">Abonelikler</LinkButton>}
        />
      )}
      <div className="flex flex-wrap items-end gap-3">
        <Choice
          label="Ödeme durumu"
          value={filter}
          onChange={(v) => {
            setFilter(v);
            setPage(1);
          }}
          options={[
            { value: '', label: 'Tümü' },
            { value: 'paid', label: 'Ödendi' },
            { value: 'pending', label: 'Bekliyor' },
            { value: 'refunded', label: 'İade edildi' },
            { value: 'partially_refunded', label: 'Kısmen iade edildi' },
          ]}
        />
        <Button onClick={state.reload}>Yenile</Button>
      </div>
      {!state.data || state.error ? (
        <div className="space-y-3">
          <DataState loading={state.loading} error={state.error} retry={state.reload} />
          {state.error && (
            <LinkButton href="/billing/settings">
              Ödeme altyapısını ve sağlayıcı yetkilerini kontrol et
            </LinkButton>
          )}
        </div>
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(x) => x.id}
            columns={[
              {
                label: 'Fatura / sipariş',
                render: (x) => (
                  <div>
                    {x.number ?? x.id}
                    {businessId && x.invoiceAvailable && (
                      <LinkButton
                        href={
                          '/api/admin/v1/dine/billing/businesses/' +
                          businessId +
                          '/orders/' +
                          x.id +
                          '/invoice'
                        }
                      >
                        Faturayı indir
                      </LinkButton>
                    )}
                    {businessId && onOrders && x.paid && x.refundableBase > 0 && (
                      <Button onClick={() => onOrders([x])}>İade önizlemesine seç</Button>
                    )}
                  </div>
                ),
              },
              {
                label: 'Müşteri',
                render: (x) => (
                  <div>
                    {x.customerName}
                    <p className="text-kumo-subtle">{x.customerEmail}</p>
                  </div>
                ),
              },
              { label: 'Tarih', render: (x) => date(x.date) },
              { label: 'Durum', render: (x) => status(x.status) },
              { label: 'Ara toplam', render: (x) => money(x.subtotal, x.currency) },
              { label: 'İndirim', render: (x) => money(x.discount, x.currency) },
              { label: 'Vergi', render: (x) => money(x.tax, x.currency) },
              { label: 'Toplam', render: (x) => money(x.total, x.currency) },
              { label: 'İade edilen', render: (x) => money(x.refunded, x.currency) },
              { label: 'Organizasyon', render: (x) => x.organizationId ?? 'Eşleşmeyen müşteri' },
            ]}
          />
          <div className="flex items-center justify-between text-sm">
            <p>
              {state.data.total} ödeme · Sayfa {state.data.page} / {state.data.pages}
            </p>
            <div className="flex gap-2">
              <Button disabled={page <= 1} onClick={() => setPage((v) => v - 1)}>
                Önceki
              </Button>
              <Button disabled={page >= state.data.pages} onClick={() => setPage((v) => v + 1)}>
                Sonraki
              </Button>
            </div>
          </div>
        </>
      )}
    </section>
  );
}
