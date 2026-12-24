'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { Choice } from '@/components/choice';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { readManaged } from '@/lib/api/operational-read';
import {
  catalogProductsSchema,
  catalogDiscountsSchema,
  catalogHistorySchema,
  type CatalogDiscount,
  type CatalogDraft,
} from '@/lib/contracts/catalog';
import { money, minor, date, period } from '@/features/billing/format';
import { CatalogOperation } from './catalog-operation';
const durations = { once: 'İlk ödeme', forever: 'Her ödeme', repeating: 'Belirli ay sayısı' };
const initial = {
  name: '',
  code: '',
  type: 'percentage',
  percent: '20',
  amount: '',
  duration: 'once',
  months: '3',
  scope: 'both',
  max: '',
  perCustomer: '',
  starts: '',
  ends: '',
};
function localTime(value: string | null) {
  if (!value) return '';
  const d = new Date(value);
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}
function stamp(value: string) {
  return value ? new Date(value).toISOString() : null;
}
function number(value: string) {
  return value ? Number(value) : null;
}
export function CatalogDiscounts() {
  const session = useSession();
  const manage = session.permissions.includes('products.dine.billing.catalog.manage');
  const [now, setNow] = useState(() => Date.now());
  const [page, setPage] = useState(1);
  const [form, setForm] = useState(initial);
  const [selected, setSelected] = useState<CatalogDiscount>();
  const [mode, setMode] = useState('discount-update');
  const [locked, setLocked] = useState(false);
  const [generation, setGeneration] = useState(0);
  const state = useResource(
    'admin/v1/dine/billing/discounts?page=' + page,
    catalogDiscountsSchema,
    readManaged,
  );
  const products = useResource(
    'admin/v1/dine/billing/catalog/products',
    catalogProductsSchema,
    readManaged,
  );
  const history = useResource(
    'admin/v1/dine/billing/catalog/commands',
    catalogHistorySchema,
    readManaged,
  );
  const periods = form.scope === 'both' ? ['monthly', 'annual'] : [form.scope];
  const currencies = [
    ...new Set(
      products.data?.items.filter((x) => periods.includes(x.period)).map((x) => x.currency) ?? [],
    ),
  ];
  const currency = currencies[0] ?? '';
  const amount = currency ? minor(form.amount, currency) : null;
  const basis = minor(form.percent, 'USD');
  const datesValid =
    (!form.starts || Number.isFinite(Date.parse(form.starts))) &&
    (!form.ends || Number.isFinite(Date.parse(form.ends)));
  const valid =
    !!form.name.trim() &&
    /^[a-zA-Z0-9-]{3,32}$/.test(form.code) &&
    datesValid &&
    (form.type === 'percentage'
      ? basis !== null && basis <= 10000
      : !!amount && currencies.length === 1) &&
    (form.duration !== 'repeating' ||
      (Number.isInteger(Number(form.months)) &&
        Number(form.months) >= 1 &&
        Number(form.months) <= 999)) &&
    [form.max, form.perCustomer].every(
      (v) => !v || (Number.isInteger(Number(v)) && Number(v) > 0 && Number(v) <= 2147483647),
    );
  let draft: CatalogDraft | null =
    selected && mode === 'discount-delete'
      ? { action: 'discount-delete', targetId: selected.id }
      : valid
        ? {
            action: selected ? 'discount-update' : 'discount-create',
            targetId: selected?.id,
            name: form.name,
            code: form.code,
            type: form.type,
            ...(form.type === 'percentage' ? { basisPoints: basis! } : { amountMinor: amount! }),
            duration: form.duration,
            ...(form.duration === 'repeating' ? { durationInMonths: Number(form.months) } : {}),
            periods,
            maxRedemptions: number(form.max),
            maxRedemptionsPerCustomer: number(form.perCustomer),
            startsAt: datesValid ? stamp(form.starts) : null,
            endsAt: datesValid ? stamp(form.ends) : null,
          }
        : null;
  if (draft && selected && mode === 'close')
    draft = { ...draft, startsAt: null, endsAt: new Date(now).toISOString() };
  function reset() {
    setSelected(undefined);
    setForm(initial);
    setMode('discount-update');
    setGeneration((x) => x + 1);
  }
  function edit(row: CatalogDiscount) {
    const fixedCurrency = Object.keys(row.amounts ?? {})[0] ?? row.currency ?? '';
    const fixedAmount = row.amounts?.[fixedCurrency] ?? row.amount;
    setSelected(row);
    setMode('discount-update');
    setGeneration((x) => x + 1);
    setForm({
      name: row.name,
      code: row.code ?? '',
      type: row.type,
      percent: String((row.basis_points ?? 2000) / 100),
      amount:
        fixedAmount != null && fixedCurrency
          ? String(
              fixedAmount /
                10 **
                  (new Intl.NumberFormat('tr-TR', {
                    style: 'currency',
                    currency: fixedCurrency,
                  }).resolvedOptions().maximumFractionDigits ?? 2),
            )
          : '',
      duration: row.duration,
      months: String(row.duration_in_months ?? 3),
      scope: row.periods.length === 2 ? 'both' : row.periods[0],
      max: row.max_redemptions?.toString() ?? '',
      perCustomer: row.max_redemptions_per_customer?.toString() ?? '',
      starts: localTime(row.starts_at),
      ends: localTime(row.ends_at),
    });
  }
  function discount(row: CatalogDiscount) {
    return row.type === 'percentage'
      ? '%' + (row.basis_points ?? 0) / 100
      : Object.entries(
          row.amounts ??
            (row.currency && row.amount !== null ? { [row.currency]: row.amount } : {}),
        )
          .map(([c, a]) => money(a, c.toUpperCase()))
          .join(' · ');
  }
  function status(row: CatalogDiscount) {
    return row.ends_at && Date.parse(row.ends_at) <= now
      ? 'Sona erdi / kapalı'
      : row.starts_at && Date.parse(row.starts_at) > now
        ? 'Planlandı'
        : row.max_redemptions !== null && row.redemptions_count >= row.max_redemptions
          ? 'Kullanım sınırına ulaştı'
          : 'Aktif';
  }
  const summary: [string, string][] = [
    [
      'İşlem',
      selected
        ? mode === 'discount-delete'
          ? 'Kuponu sil'
          : mode === 'close'
            ? 'Yeni kullanımlara kapat'
            : 'Kuponu güncelle'
        : 'Kupon oluştur',
    ],
    ['Kod', form.code.toUpperCase()],
    ['Ad', form.name],
    ['Ürün kapsamı', periods.map(period).join(', ')],
    [
      'İndirim',
      form.type === 'percentage'
        ? '%' + form.percent
        : amount && currency
          ? money(amount, currency)
          : 'Geçersiz tutar',
    ],
    [
      'Süre',
      durations[form.duration as keyof typeof durations] +
        (form.duration === 'repeating' ? ' · ' + form.months + ' ay' : ''),
    ],
    ['Toplam kullanım sınırı', form.max || 'Sınırsız'],
    ['Müşteri başına sınır', form.perCustomer || 'Sınırsız'],
    [
      'Başlangıç',
      mode === 'close'
        ? 'Değişiklik kabul edildiğinde'
        : form.starts
          ? new Date(form.starts).toLocaleString('tr-TR')
          : 'Hemen',
    ],
    [
      'Bitiş',
      mode === 'close'
        ? 'Hemen'
        : form.ends
          ? new Date(form.ends).toLocaleString('tr-TR')
          : 'Süresiz',
    ],
  ];
  return (
    <div className="space-y-5">
      <PageHeading
        title="İndirim kuponları"
        description="Yalnız Dine Pro ürünlerine ait kuponlar, kullanım sınırları ve geçerlilik tarihleri."
        action={<LinkButton href="/billing/catalog-history">İşlem geçmişi</LinkButton>}
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(x) => x.id}
            empty="Bu sayfada yalnız Dine ürünlerine ait kupon bulunmuyor."
            columns={[
              {
                label: 'Kod / ad',
                render: (x) => (
                  <>
                    {x.code ?? 'Kodsuz'} · {x.name}
                  </>
                ),
              },
              { label: 'Durum', render: status },
              { label: 'İndirim', render: discount },
              { label: 'Ürünler', render: (x) => x.periods.map(period).join(', ') },
              {
                label: 'Süre',
                render: (x) =>
                  durations[x.duration] +
                  (x.duration_in_months ? ' · ' + x.duration_in_months + ' ay' : ''),
              },
              {
                label: 'Kullanım',
                render: (x) => x.redemptions_count + ' / ' + (x.max_redemptions ?? 'Sınırsız'),
              },
              {
                label: 'Müşteri başına',
                render: (x) => x.max_redemptions_per_customer ?? 'Sınırsız',
              },
              {
                label: 'Başlangıç / bitiş',
                render: (x) =>
                  (x.starts_at ? date(x.starts_at) : 'Hemen') +
                  ' / ' +
                  (x.ends_at ? date(x.ends_at) : 'Süresiz'),
              },
              {
                label: 'Eylem',
                render: (x) =>
                  manage ? (
                    <Button disabled={locked} onClick={() => edit(x)}>
                      Yönet
                    </Button>
                  ) : (
                    'Salt okunur'
                  ),
              },
            ]}
          />
          <div className="flex gap-3">
            <Button disabled={page <= 1 || locked} onClick={() => setPage((x) => x - 1)}>
              Önceki
            </Button>
            <span className="text-sm">
              Sayfa {page} / {state.data.pages}
            </span>
            <Button
              disabled={page >= state.data.pages || locked}
              onClick={() => setPage((x) => x + 1)}
            >
              Sonraki
            </Button>
            <Button
              onClick={() => {
                setNow(Date.now());
                state.reload();
              }}
            >
              Yenile
            </Button>
          </div>
        </>
      )}
      {manage && (!products.data || products.error) && (
        <DataState loading={products.loading} error={products.error} retry={products.reload} />
      )}
      {manage && (!history.data || history.error) && (
        <DataState loading={history.loading} error={history.error} retry={history.reload} />
      )}
      {manage && (
        <section className="space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="text-lg font-semibold">
              {selected ? 'Kuponu yönet: ' + selected.code : 'Kupon oluştur'}
            </h2>
            {selected && (
              <Button disabled={locked} onClick={reset}>
                Yeni kupon
              </Button>
            )}
          </div>
          <fieldset disabled={locked} className="grid min-w-0 gap-4 md:grid-cols-2 xl:grid-cols-3">
            {selected && (
              <Choice
                label="İşlem"
                value={mode}
                onChange={(value) => {
                  setNow(Date.now());
                  setMode(value);
                }}
                options={[
                  { value: 'discount-update', label: 'Düzenle' },
                  { value: 'close', label: 'Yeni kullanımlara kapat' },
                  { value: 'discount-delete', label: 'Sil' },
                ]}
              />
            )}
            <Input
              label="Kupon adı"
              value={form.name}
              maxLength={100}
              onChange={(e) => setForm({ ...form, name: e.target.value })}
            />
            <Input
              label="Kupon kodu (A-Z, 0-9, -)"
              value={form.code}
              maxLength={32}
              onChange={(e) => setForm({ ...form, code: e.target.value })}
            />
            <Choice
              label="Ürün kapsamı"
              value={form.scope}
              onChange={(scope) => setForm({ ...form, scope })}
              options={[
                { value: 'both', label: 'Aylık ve yıllık' },
                { value: 'monthly', label: 'Yalnız aylık' },
                { value: 'annual', label: 'Yalnız yıllık' },
              ]}
            />
            <Choice
              label="İndirim türü"
              value={form.type}
              onChange={(type) => setForm({ ...form, type })}
              options={[
                { value: 'percentage', label: 'Yüzde' },
                { value: 'fixed', label: 'Sabit tutar' },
              ]}
            />
            {form.type === 'percentage' ? (
              <Input
                label="İndirim yüzdesi (0,01–100)"
                value={form.percent}
                onChange={(e) => setForm({ ...form, percent: e.target.value })}
              />
            ) : (
              <Input
                label={'İndirim tutarı (' + (currency || 'ürün para birimi') + ')'}
                value={form.amount}
                onChange={(e) => setForm({ ...form, amount: e.target.value })}
              />
            )}
            <Choice
              label="İndirim süresi"
              value={form.duration}
              onChange={(duration) => setForm({ ...form, duration })}
              options={Object.entries(durations).map(([value, label]) => ({ value, label }))}
            />
            {form.duration === 'repeating' && (
              <Input
                label="Ay sayısı (1–999)"
                type="number"
                min={1}
                max={999}
                value={form.months}
                onChange={(e) => setForm({ ...form, months: e.target.value })}
              />
            )}
            <Input
              label="Toplam kullanım sınırı (boş: sınırsız)"
              type="number"
              min={1}
              value={form.max}
              onChange={(e) => setForm({ ...form, max: e.target.value })}
            />
            <Input
              label="Müşteri başına sınır (boş: sınırsız)"
              type="number"
              min={1}
              value={form.perCustomer}
              onChange={(e) => setForm({ ...form, perCustomer: e.target.value })}
            />
            <Input
              label="Başlangıç (yerel saat, boş: hemen)"
              type="datetime-local"
              value={form.starts}
              onChange={(e) => setForm({ ...form, starts: e.target.value })}
            />
            <Input
              label="Bitiş (yerel saat, boş: süresiz)"
              type="datetime-local"
              value={form.ends}
              onChange={(e) => setForm({ ...form, ends: e.target.value })}
            />
          </fieldset>
          <p className="text-sm text-kumo-subtle">
            Belirli süre ay cinsindendir: yıllık planda iki yıl için 24 ay seçin. Tarihler
            tarayıcınızın yerel saatinden UTC’ye çevrilir. Kullanım sınırları yeni kullanımları
            denetler; mevcut abonelik indirimlerini kaldırmaz.
          </p>
          {form.type === 'fixed' && currencies.length > 1 && (
            <p role="alert">
              Seçilen ürünlerin para birimleri farklı. Sabit tutar için tek ürün seçin.
            </p>
          )}
          {history.data?.pending && (
            <p role="status">
              Sonucu bekleyen katalog işlemi var. İşlem geçmişinden mutabakat yapın.
            </p>
          )}
          <CatalogOperation
            key={generation}
            draft={draft}
            summary={summary}
            disabled={
              !products.data ||
              !!products.error ||
              !history.data ||
              !!history.error ||
              history.data.pending
            }
            onLocked={setLocked}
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
