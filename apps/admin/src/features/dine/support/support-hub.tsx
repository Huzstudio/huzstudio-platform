'use client';
import { useState, type ReactNode } from 'react';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { SupportWorkspace } from './support-workspace';
import { SupportMenus } from './support-menus';
import { SupportDomain } from './support-domain';
import { SupportMedia } from './support-media';
import { SupportBackups } from './support-backups';
import { SupportHistory } from './support-history';
import { SupportNotes } from './support-notes';
import { SupportAnalytics } from './support-analytics';
import { SupportTeam } from './support-team';
import { SupportAssetContext } from './support-asset-context';
import { useSupport } from './use-support';
export function SupportHub({
  id,
  organizationId,
  name,
  children,
  reload,
}: {
  id: string;
  organizationId: string;
  name: string;
  children: ReactNode;
  reload: () => void;
}) {
  const [tab, setTab] = useState('Genel bakış');
  const support = useSupport(organizationId, reload);
  const session = useSession();
  const tabs = [
    'Genel bakış',
    ...(support.can('support.read')
      ? [
          'İşletme bilgileri',
          'Menüler',
          'Domain ve QR',
          'Medya',
          'Ziyaretler',
          'Yedekler',
          'Destek notları',
          'İşlem geçmişi',
        ]
      : []),
    ...(session.permissions.includes('platform.organizations.read') ? ['Ekip ve erişim'] : []),
    ...(support.can('billing.read') ? ['Abonelik ve ödemeler'] : []),
  ];
  return (
    <SupportAssetContext.Provider value={support.path}>
      <div className="space-y-5">
        <PageHeading
          title={name}
          description="Müşteri işletmesini yönetici hesabınızla yönetin. Destek değişiklikleri gerekçe ve sonuçlarıyla kaydedilir."
          action={<LinkButton href="/dine/businesses">İşletmelere dön</LinkButton>}
        />
        <div className="flex flex-wrap gap-2" aria-label="İşletme yönetim bölümleri">
          {tabs.map((value) => (
            <Button
              key={value}
              variant={tab === value ? 'primary' : 'secondary'}
              aria-pressed={tab === value}
              disabled={support.busy}
              onClick={() => setTab(value)}
            >
              {value}
            </Button>
          ))}
        </div>
        {support.can('support.read') &&
          tab !== 'Genel bakış' &&
          tab !== 'Ekip ve erişim' &&
          tab !== 'Abonelik ve ödemeler' && (
            <Input
              label="İşlem gerekçesi"
              value={support.reason}
              onChange={(e) => support.setReason(e.target.value)}
              minLength={5}
              maxLength={500}
              placeholder="Örneğin: Müşterinin talebiyle fiyat güncellemesi"
              disabled={support.busy}
            />
          )}
        <Feedback>{support.error}</Feedback>
        <Feedback success>{support.success}</Feedback>
        {tab === 'Genel bakış' && children}
        {tab === 'İşletme bilgileri' && <SupportWorkspace support={support} />}
        {tab === 'Menüler' && <SupportMenus support={support} />}
        {tab === 'Domain ve QR' && <SupportDomain support={support} />}
        {tab === 'Medya' && <SupportMedia support={support} />}
        {tab === 'Ziyaretler' && <SupportAnalytics support={support} businessId={id} />}
        {tab === 'Yedekler' && <SupportBackups support={support} />}
        {tab === 'Destek notları' && <SupportNotes support={support} />}
        {tab === 'İşlem geçmişi' && <SupportHistory support={support} />}
        {tab === 'Ekip ve erişim' && <SupportTeam organizationId={organizationId} />}
        {tab === 'Abonelik ve ödemeler' && (
          <div className="flex flex-wrap gap-3">
            <LinkButton href={'/billing/subscriptions/' + id}>
              Bu işletmenin abonelik ve ödemelerini yönet
            </LinkButton>
            <LinkButton href="/billing/settings">Ödeme altyapısı ve webhook durumu</LinkButton>
          </div>
        )}
      </div>
    </SupportAssetContext.Provider>
  );
}
