'use client';
import { useState, useRef } from 'react';
import type { z } from 'zod';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { useSession } from '@/components/panel-shell';
import { Choice } from '@/components/choice';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { DataTable } from '@/components/data-table';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { readManaged } from '@/lib/api/operational-read';
import {
  billingQuoteSchema,
  billingCommandSchema,
  type BillingSubscription,
  type BillingOrder,
} from '@/lib/contracts/billing';
import { actions, date, minor, money, period, status } from './format';
export function BillingActions({
  subscription,
  selectedOrder,
  reload,
}: {
  subscription: BillingSubscription;
  selectedOrder?: BillingOrder;
  reload: () => void;
}) {
  const session = useSession();
  const manage = session.permissions.includes('products.dine.billing.manage');
  const refund = session.permissions.includes('products.dine.billing.refund');
  const [action, setAction] = useState(manage ? 'cancel-renewal' : 'refund');
  const [target, setTarget] = useState(subscription.period === 'annual' ? 'monthly' : 'annual');
  const [amount, setAmount] = useState('');
  const [reason, setReason] = useState('');
  const [quote, setQuote] = useState<z.infer<typeof billingQuoteSchema>>();
  const [outcome, setOutcome] = useState('');
  const commandId = useRef('');
  const mutation = useMutation();
  const path = 'admin/v1/dine/billing/businesses/' + subscription.id;
  if (!manage && !refund) return null;
  const options = Object.entries(actions)
    .filter(([key]) => key !== 'reconcile' && (key === 'refund' ? refund : manage))
    .map(([value, label]) => ({ value, label }));
  const refundMinor = selectedOrder ? minor(amount, selectedOrder.currency) : null;
  return (
    <section className="space-y-4">
      <h2 className="text-lg font-semibold">Kontrollü abonelik işlemleri</h2>
      <p className="text-sm text-kumo-subtle">
        Her işlem için güncel sağlayıcı önizlemesi ve gerekçe gerekir. İade aboneliği otomatik
        kapatmaz. Vergi iadesi Polar tarafından hesaplanır. Sonucu belirsiz işlem tekrar
        gönderilmez.
      </p>
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      {subscription.pendingCommand && (
        <Feedback>
          Bekleyen veya sonucu belirsiz komut var. Geçmişi ve sağlayıcı durumunu inceleyin; yeni
          para hareketi göndermeyin.
        </Feedback>
      )}
      {outcome && (
        <p role="status" className="text-sm">
          Son işlem: {outcome}
        </p>
      )}
      <div className="flex flex-wrap items-end gap-3">
        <Choice
          label="İşlem"
          value={action}
          onChange={(value) => {
            setAction(value);
            setQuote(undefined);
          }}
          disabled={mutation.busy || !!quote}
          options={options}
        />
        {action === 'change-plan' && (
          <Choice
            label="Yeni dönem"
            value={target}
            onChange={setTarget}
            disabled={mutation.busy || !!quote}
            options={[
              { value: 'monthly', label: 'Aylık' },
              { value: 'annual', label: 'Yıllık' },
            ]}
          />
        )}
        {action === 'refund' && (
          <>
            <p className="text-sm">
              Seçili ödeme:{' '}
              {selectedOrder?.number ?? selectedOrder?.id ?? 'Ödemeler tablosundan seçin'}
            </p>
            <Input
              label={
                'İade tutarı (' + (selectedOrder?.currency ?? 'para birimi') + ', vergi hariç)'
              }
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              disabled={mutation.busy || !!quote}
            />
          </>
        )}
        <Input
          label="İşlem gerekçesi"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          maxLength={500}
          disabled={mutation.busy || !!quote}
        />
        <Button
          disabled={
            mutation.busy ||
            !!quote ||
            !!subscription.pendingCommand ||
            !subscription.hasProviderCustomer ||
            reason.trim().length < 5 ||
            (action === 'refund' &&
              (!selectedOrder || !refundMinor || refundMinor > selectedOrder.refundableBase))
          }
          onClick={() =>
            mutation.run(async () => {
              const query = new URLSearchParams({
                action,
                ...(action === 'change-plan' ? { period: target } : {}),
                ...(action === 'refund' && selectedOrder && refundMinor
                  ? { orderId: selectedOrder.id, amountMinor: String(refundMinor) }
                  : {}),
              });
              const result = await readManaged(path + '/preview?' + query, billingQuoteSchema);
              commandId.current = crypto.randomUUID();
              setQuote(result);
            }, 'Önizleme hazır; henüz ödeme işlemi gönderilmedi.')
          }
        >
          Önizleme al
        </Button>
      </div>
      {action === 'refund' && selectedOrder && (
        <p className="text-sm text-kumo-subtle">
          İade edilebilir vergi hariç matrah:{' '}
          {money(selectedOrder.refundableBase, selectedOrder.currency)}. Tutar bu sınırı aşamaz.
        </p>
      )}
      {quote && (
        <>
          <DataTable
            rows={[
              ['İşletme', subscription.name],
              ['Ödeme / sipariş', quote.orderId ?? '—'],
              ['İşlem', actions[quote.action]],
              ['Yeni dönem', quote.period ? period(quote.period) : '—'],
              [
                'Tutar',
                quote.amountMinor !== null && quote.currency
                  ? money(quote.amountMinor, quote.currency)
                  : 'Mevcut abonelik tutarı değişmez',
              ],
              [
                'Yürürlük',
                quote.effectiveAt ? date(quote.effectiveAt) : 'Sağlayıcı isteği kabul ettiğinde',
              ],
              ['Önizleme son geçerlilik', date(quote.expiresAt)],
              ['Gerekçe', reason],
            ]}
            rowKey={(x) => x[0]}
            columns={[
              { label: 'Onaylanacak bilgi', render: (x) => x[0] },
              { label: 'Değer', render: (x) => x[1] },
            ]}
          />
          <div className="flex gap-3">
            <Button disabled={mutation.busy} onClick={() => setQuote(undefined)}>
              Önizlemeden vazgeç
            </Button>
            <ConfirmAction
              label={action === 'refund' ? 'İadeyi gönder' : 'İşlemi onayla'}
              title={actions[action] + ' — ' + subscription.name}
              description={
                (quote.amountMinor !== null && quote.currency
                  ? 'Tutar: ' + money(quote.amountMinor, quote.currency) + '. '
                  : '') +
                (quote.effectiveAt ? 'Yürürlük: ' + date(quote.effectiveAt) + '. ' : '') +
                (action === 'refund'
                  ? 'Vergi Polar tarafından ayrıca hesaplanır. Bu işlem gerçek para iadesi oluşturur ve aboneliği kendiliğinden iptal etmez.'
                  : 'Yukarıdaki önizleme ve gerekçeyle sağlayıcıya istek gönderilecek.')
              }
              destructive={action === 'refund' || action === 'cancel-renewal'}
              disabled={mutation.busy}
              onConfirm={() =>
                mutation.run(async () => {
                  const response = await write(path + '/commands', 'POST', {
                    commandId: commandId.current,
                    action,
                    token: quote.token,
                    reason,
                  });
                  const result = billingCommandSchema.parse(await response.json());
                  setOutcome(status(result.status) + ' · ' + result.id);
                  setQuote(undefined);
                  reload();
                }, 'İşlem kaydı alındı. Nihai durum geçmişte gösterilir.')
              }
            />
          </div>
        </>
      )}
    </section>
  );
}
