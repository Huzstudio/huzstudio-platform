'use client';
import { useState } from 'react';
import type { z } from 'zod';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { DataTable } from '@/components/data-table';
import { useMutation } from '@/lib/api/use-mutation';
import { write, ApiError } from '@/lib/api/client';
import {
  catalogCommandSchema,
  catalogQuoteSchema,
  type CatalogDraft,
} from '@/lib/contracts/catalog';
import { date, money } from '@/features/billing/format';
export function CatalogOperation({
  draft,
  summary,
  disabled,
  onLocked,
  reload,
}: {
  draft: CatalogDraft | null;
  summary: [string, string][];
  disabled: boolean;
  onLocked: (locked: boolean) => void;
  reload: () => void;
}) {
  const [reason, setReason] = useState('');
  const [quote, setQuote] = useState<z.infer<typeof catalogQuoteSchema>>();
  const [commandId, setCommandId] = useState('');
  const [attempted, setAttempted] = useState(false);
  const [result, setResult] = useState('');
  const mutation = useMutation();
  return (
    <section className="space-y-4">
      <Input
        label="İşlem gerekçesi"
        value={reason}
        maxLength={500}
        disabled={!!quote || mutation.busy}
        onChange={(e) => setReason(e.target.value)}
      />
      <Feedback>{mutation.error}</Feedback>
      {result && (
        <p role="status" className="text-sm">
          {result}
        </p>
      )}
      {!quote ? (
        <Button
          variant="primary"
          disabled={disabled || !draft || reason.trim().length < 5 || mutation.busy}
          onClick={() =>
            mutation.run(async () => {
              onLocked(true);
              try {
                const response = await write(
                  'admin/v1/dine/billing/catalog/preview',
                  'POST',
                  draft,
                );
                setQuote(catalogQuoteSchema.parse(await response.json()));
              } catch (error) {
                onLocked(false);
                throw error;
              }
              setCommandId(crypto.randomUUID());
              setAttempted(false);
              setResult('');
              onLocked(true);
            }, 'Önizleme hazır.')
          }
        >
          Önizleme al
        </Button>
      ) : (
        <>
          <h3 className="text-base font-semibold">Onaylanacak değişiklik</h3>
          <DataTable
            rows={[
              ...summary,
              ...(quote.before &&
              typeof quote.before.amount === 'number' &&
              typeof quote.before.currency === 'string'
                ? [
                    [
                      'Sağlayıcıdaki güncel fiyat',
                      money(quote.before.amount, quote.before.currency),
                    ] as [string, string],
                  ]
                : []),
              ['Gerekçe', reason],
              ['Önizleme son geçerlilik', date(quote.expiresAt)],
            ]}
            rowKey={(x) => x[0]}
            columns={[
              { label: 'Alan', render: (x) => x[0] },
              { label: 'Değer', render: (x) => x[1] },
            ]}
          />
          <p className="text-sm text-kumo-subtle">
            Değişiklik Polar’a gönderilir. Katalog fiyatı yeni satışlar içindir; mevcut abonelik
            tutarları topluca değiştirilmez. Kuponun kapatılması veya silinmesi mevcut abonelik
            indirimlerini kaldırmaz.
          </p>
          {attempted && (
            <p role="status" className="text-sm">
              Gönderim denendi. Yanıt alınamadıysa aynı işlem kimliğiyle sonucu sorgulayın veya
              işlem geçmişinden mutabakat yapın. Yeni bir işlem başlatmayın.
            </p>
          )}
          <div className="flex flex-wrap gap-3">
            <Button
              disabled={mutation.busy || attempted}
              onClick={() => {
                setQuote(undefined);
                onLocked(false);
              }}
            >
              Önizlemeden vazgeç
            </Button>
            <ConfirmAction
              label={attempted ? 'Aynı işlemin sonucunu al' : 'Değişikliği uygula'}
              title="Katalog değişikliğini onayla"
              description="Yukarıdaki kapsam ve gerekçeyle gerçek katalog değişikliği gönderilecek."
              destructive={draft?.action === 'discount-delete'}
              disabled={mutation.busy}
              onConfirm={() =>
                mutation.run(async () => {
                  if (!attempted && Date.parse(quote.expiresAt) <= Date.now())
                    throw new ApiError(409);
                  setAttempted(true);
                  try {
                    const response = await write('admin/v1/dine/billing/catalog/commands', 'POST', {
                      commandId,
                      action: quote.action,
                      token: quote.token,
                      reason,
                    });
                    const command = catalogCommandSchema.parse(await response.json());
                    setResult(
                      (command.status === 'completed'
                        ? 'Değişiklik tamamlandı: '
                        : command.status === 'rejected'
                          ? 'Sağlayıcı isteği reddetti; izinleri ve alanları kontrol edin: '
                          : 'Sonuç bekleniyor; işlem geçmişinden kontrol edin: ') + command.id,
                    );
                    setQuote(undefined);
                    onLocked(false);
                  } finally {
                    reload();
                  }
                }, 'İşlem kaydı güncellendi.')
              }
            />
          </div>
        </>
      )}
    </section>
  );
}
