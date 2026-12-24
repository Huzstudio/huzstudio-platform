'use client';
import { Dialog } from '@cloudflare/kumo/components/dialog';
import { Button } from '@cloudflare/kumo/components/button';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { mailErrors, mailPurposes, mailStatuses, type MailMessage } from '@/lib/contracts/mail';
export function MailMessageDetail({
  message,
  onClose,
  onChanged,
}: {
  message: MailMessage | null;
  onClose: () => void;
  onChanged: () => void;
}) {
  const mutation = useMutation();
  const session = useSession();
  const manageable =
    message?.purpose === 'manual' &&
    session.permissions.includes('platform.mail.manage') &&
    message.canManage;
  return (
    <Dialog.Root
      open={!!message}
      onOpenChange={(open) => {
        if (!open && !mutation.busy) onClose();
      }}
    >
      <Dialog className="p-6" size="lg">
        <Dialog.Title>Mail ayrıntıları</Dialog.Title>
        <Dialog.Description className="mt-2 text-sm">
          Gönderim kaydı ve kuyruk işlemleri. Mail içeriği ve güvenlik kodları bu kayıtta
          gösterilmez.
        </Dialog.Description>
        {message && (
          <>
            <dl className="mt-5 grid grid-cols-1 gap-4 text-sm sm:grid-cols-2">
              {[
                ['Alıcı', message.recipient],
                ['Konu', message.subject],
                ['Tür', mailPurposes[message.purpose] ?? message.purpose],
                ['Durum', mailStatuses[message.status] ?? message.status],
                ['Deneme sayısı', String(message.attempts)],
                ['Oluşturulma', new Date(message.createdAt).toLocaleString('tr-TR')],
                [
                  'Planlanan / sonraki deneme',
                  new Date(message.nextAttemptAt).toLocaleString('tr-TR'),
                ],
                ['Son geçerlilik', new Date(message.expiresAt).toLocaleString('tr-TR')],
                [
                  'Taşıyıcı kabul zamanı',
                  message.acceptedAt ? new Date(message.acceptedAt).toLocaleString('tr-TR') : '—',
                ],
                ['Gönderim grubu', message.batchId ?? 'Otomatik gönderim'],
              ].map(([label, value]) => (
                <div key={label}>
                  <dt className="text-kumo-subtle">{label}</dt>
                  <dd className="mt-1 break-words">{value}</dd>
                </div>
              ))}
            </dl>
            {message.lastError && (
              <p role="status" className="mt-5 text-sm">
                {mailErrors[message.lastError] ?? 'Gönderim tamamlanamadı.'}
              </p>
            )}
            {message.purpose !== 'manual' &&
              ['expired', 'failed', 'cancelled'].includes(message.status) && (
                <p className="mt-3 text-sm text-kumo-subtle">
                  Kullanıcıdan e-posta onayı veya parola kurtarma ekranında yeni bir istek
                  başlatmasını isteyin.
                </p>
              )}
            <Feedback>{mutation.error}</Feedback>
            <div className="mt-6 flex flex-wrap justify-end gap-3">
              {manageable && message.status === 'failed' && (
                <ConfirmAction
                  label="Yeniden dene"
                  title="Maili yeniden kuyruğa al"
                  description="Aynı gönderim kimliğiyle tekrar denenir. Süresi dolmuş güvenlik bağlantıları yenilenmez."
                  disabled={mutation.busy}
                  onConfirm={() =>
                    mutation.run(async () => {
                      await write(
                        'admin/v1/mail/messages/' + message.id + '/retry',
                        'POST',
                        undefined,
                        message.version,
                      );
                      onChanged();
                    })
                  }
                />
              )}
              {manageable && ['queued', 'retrying', 'failed'].includes(message.status) && (
                <ConfirmAction
                  label="Gönderimi iptal et"
                  title="Bekleyen maili iptal et"
                  description="Bu alıcının maili kuyruktan çıkarılır. Taşıyıcının daha önce kabul ettiği bir gönderim geri alınamaz."
                  destructive
                  disabled={mutation.busy}
                  onConfirm={() =>
                    mutation.run(async () => {
                      await write(
                        'admin/v1/mail/messages/' + message.id + '/cancel',
                        'POST',
                        undefined,
                        message.version,
                      );
                      onChanged();
                    })
                  }
                />
              )}
              <Button disabled={mutation.busy} onClick={onClose}>
                Kapat
              </Button>
            </div>
          </>
        )}
      </Dialog>
    </Dialog.Root>
  );
}
