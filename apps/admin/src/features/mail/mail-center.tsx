'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Tabs } from '@cloudflare/kumo/components/tabs';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { DataState } from '@/components/data-state';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { mailOverviewSchema, mailPurposes, mailStatuses } from '@/lib/contracts/mail';
import { MailMessages } from './mail-messages';
import { MailComposer } from './mail-composer';
export function MailCenter() {
  const [tab, setTab] = useState('messages');
  const [notice, setNotice] = useState('');
  const [revision, setRevision] = useState(0);
  const overview = useResource('admin/v1/mail/overview', mailOverviewSchema);
  const session = useSession();
  const count = (status: string) =>
    overview.data?.counts.find((entry) => entry.status === status)?.count ?? 0;
  function reload() {
    overview.reload();
    setRevision((value) => value + 1);
  }
  return (
    <>
      <PageHeading
        title="Mail merkezi"
        description="Genel kullanıcılara gönderim yapın; otomatik mailleri, kuyruğu ve gönderim sorunlarını yönetin."
        action={<Button onClick={reload}>Yenile</Button>}
      />
      {!overview.data || overview.error ? (
        <DataState loading={overview.loading} error={overview.error} retry={overview.reload} />
      ) : (
        <>
          <LayerCard className="mb-6 divide-y divide-kumo-line">
            <div className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div>
                <h2 className="text-base font-semibold">Gönderim durumu</h2>
                <p className="mt-1 text-sm text-kumo-subtle">
                  Son 24 saatte oluşturulan mailler · Kayıtlar {overview.data.retentionDays} gün
                  saklanır
                </p>
              </div>
              <Badge variant={overview.data.transport === 'Local' ? 'warning' : 'secondary'}>
                {overview.data.transport === 'Local'
                  ? 'Yerel taşıyıcı · Dışarıya mail gönderilmez'
                  : overview.data.transport}
              </Badge>
            </div>
            <dl className="grid grid-cols-2 gap-4 p-4 lg:grid-cols-4">
              {['queued', 'accepted', 'retrying', 'failed'].map((status) => (
                <div key={status}>
                  <dt className="text-sm text-kumo-subtle">{mailStatuses[status]}</dt>
                  <dd className="mt-1 text-lg font-semibold tabular-nums">{count(status)}</dd>
                </div>
              ))}
            </dl>
          </LayerCard>
          <p className="mb-4 text-sm text-kumo-subtle">
            Taşıyıcının kabulü, alıcının gelen kutusuna teslim edildiği anlamına gelmez. Teslim,
            geri sekme ve açılma takibi henüz bağlı değil.
          </p>
          <Tabs
            variant="underline"
            value={tab}
            onValueChange={setTab}
            tabs={[
              { value: 'messages', label: 'Tüm gönderimler' },
              { value: 'queue', label: 'Gönderim kuyruğu' },
              { value: 'failures', label: 'Gönderilemeyenler' },
              { value: 'automatic', label: 'Otomatik mailler' },
              ...(session.permissions.includes('platform.mail.send')
                ? [{ value: 'compose', label: 'Yeni mail' }]
                : []),
            ]}
          />
          <Feedback success>{notice}</Feedback>
          <div className="mt-6">
            {tab === 'compose' ? (
              <MailComposer
                onQueued={(count) => {
                  setNotice(count + ' mail kuyruğa alındı.');
                  reload();
                  setTab('queue');
                }}
              />
            ) : tab === 'automatic' ? (
              <>
                <h2 className="mb-3 text-base font-semibold">Hesap güvenliği mailleri</h2>
                <LayerCard className="mb-6 divide-y divide-kumo-line">
                  {overview.data.automaticPurposes.map((purpose) => (
                    <div
                      key={purpose}
                      className="flex flex-wrap items-center justify-between gap-3 p-4"
                    >
                      <div>
                        <h3 className="font-medium">{mailPurposes[purpose] ?? purpose}</h3>
                        <p className="mt-1 text-sm text-kumo-subtle">
                          {purpose === 'confirmation'
                            ? 'Kayıt ve yeniden doğrulama isteğinde oluşturulur.'
                            : purpose === 'password-reset'
                              ? 'Etkin ve doğrulanmış hesapların kurtarma isteğinde oluşturulur.'
                              : 'Kullanıcı yeni e-posta adresini doğrulamak istediğinde oluşturulur.'}
                        </p>
                      </div>
                      <Badge>Otomatik</Badge>
                    </div>
                  ))}
                </LayerCard>
                <p className="mb-4 text-sm text-kumo-subtle">
                  Güvenlik kodları ve işlem bağlantıları gösterilmez. Süresi dolan veya
                  geçersizleşen güvenlik mailleri yeniden gönderilmez; kullanıcı ilgili akıştan yeni
                  istek başlatır.
                </p>
                <MailMessages key={'automatic-' + revision} mode="automatic" />
              </>
            ) : (
              <MailMessages key={tab + revision} mode={tab} />
            )}
          </div>
        </>
      )}
    </>
  );
}
