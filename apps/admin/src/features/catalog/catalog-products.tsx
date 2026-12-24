'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { readManaged } from '@/lib/api/operational-read';
import {
  catalogProductsSchema,
  catalogHistorySchema,
  type CatalogProduct,
} from '@/lib/contracts/catalog';
import { money, minor, period } from '@/features/billing/format';
import { CatalogOperation } from './catalog-operation';
export function CatalogProducts() {
  const session = useSession();
  const manage = session.permissions.includes('products.dine.billing.catalog.manage');
  const state = useResource(
    'admin/v1/dine/billing/catalog/products',
    catalogProductsSchema,
    readManaged,
  );
  const history = useResource(
    'admin/v1/dine/billing/catalog/commands',
    catalogHistorySchema,
    readManaged,
  );
  const [selected, setSelected] = useState<CatalogProduct>();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [amount, setAmount] = useState('');
  const [locked, setLocked] = useState(false);
  const value = selected ? minor(amount, selected.currency) : null;
  function choose(product: CatalogProduct) {
    setSelected(product);
    setName(product.name);
    setDescription(product.description);
    setAmount(
      String(
        product.amount /
          10 **
            (new Intl.NumberFormat('tr-TR', {
              style: 'currency',
              currency: product.currency,
            }).resolvedOptions().maximumFractionDigits ?? 2),
      ),
    );
  }
  return (
    <div className="space-y-5">
      <PageHeading
        title="Ürünler ve fiyatlar"
        description="Dine Pro aylık/yıllık ürün adları, açıklamaları ve yeni satış fiyatları."
        action={<LinkButton href="/billing/catalog-history">İşlem geçmişi</LinkButton>}
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data.items}
          rowKey={(x) => x.id}
          columns={[
            { label: 'Ürün', render: (x) => x.name },
            { label: 'Dönem', render: (x) => period(x.period) },
            { label: 'Güncel fiyat', render: (x) => money(x.amount, x.currency) },
            { label: 'Açıklama', render: (x) => x.description || '—' },
            {
              label: 'Eylem',
              render: (x) =>
                manage ? (
                  <Button disabled={locked} onClick={() => choose(x)}>
                    Düzenle
                  </Button>
                ) : (
                  'Salt okunur'
                ),
            },
          ]}
        />
      )}
      <p className="text-sm text-kumo-subtle">
        Yeni fiyat aynı ürün için yeni fiyat kaydı oluşturur. Eski fiyat yeni satıştan kaldırılır;
        mevcut aboneliklerin tutarı korunur. Vergi ve indirimler ödeme sırasında hesaplanır.
      </p>
      {manage && (!history.data || history.error) && (
        <DataState loading={history.loading} error={history.error} retry={history.reload} />
      )}
      {manage && selected && (
        <section className="space-y-4">
          <h2 className="text-lg font-semibold">{period(selected.period)} ürününü düzenle</h2>
          <fieldset disabled={locked} className="grid min-w-0 gap-4 md:grid-cols-2">
            <Input
              label="Ürün adı"
              value={name}
              maxLength={100}
              onChange={(e) => setName(e.target.value)}
            />
            <Input
              label={'Yeni fiyat (' + selected.currency + ')'}
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
            />
            <Input
              label="Ürün açıklaması"
              value={description}
              maxLength={2000}
              onChange={(e) => setDescription(e.target.value)}
            />
          </fieldset>
          {history.data?.pending && (
            <p role="status">Sonucu bekleyen katalog işlemi var. İşlem geçmişinden kontrol edin.</p>
          )}
          <CatalogOperation
            key={selected.id}
            disabled={!history.data || !!history.error || history.data.pending}
            onLocked={setLocked}
            draft={
              value && name.trim()
                ? {
                    action: 'product-update',
                    period: selected.period,
                    name,
                    description,
                    amountMinor: value,
                  }
                : null
            }
            summary={[
              ['Ürün', period(selected.period)],
              ['Ürün adı', selected.name + ' → ' + name],
              [
                'Fiyat',
                money(selected.amount, selected.currency) +
                  ' → ' +
                  (value ? money(value, selected.currency) : 'Geçersiz tutar'),
              ],
              ['Açıklama', description || '—'],
            ]}
            reload={() => {
              state.reload();
              history.reload();
            }}
          />
        </section>
      )}
    </div>
  );
}
