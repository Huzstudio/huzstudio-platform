'use client';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { ConfirmAction } from '@/components/confirm-action';
import { useResource } from '@/lib/api/use-resource';
import { SupportForm } from './support-form';
import { objectSchema, obj, rows, text } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportDomain({ support }: { support: SupportActions }) {
  const workspace = useResource(support.path + '/workspace', objectSchema);
  const setup = useResource(support.path + '/domains/setup', objectSchema);
  if (!workspace.data || workspace.error)
    return (
      <DataState loading={workspace.loading} error={workspace.error} retry={workspace.reload} />
    );
  const domain = obj(workspace.data.domains),
    restaurant = obj(workspace.data.restaurant);
  const reload = () => {
    workspace.reload();
    setup.reload();
  };
  const publicUrl = text(domain.public_url);
  return (
    <div className="space-y-5">
      <h2 className="text-lg font-semibold">Domain ve QR</h2>
      <p className="text-sm">
        Platform domaini: {text(domain.platform_hostname) || 'Tanımlanmadı'} · Durum:{' '}
        {domain.subdomain_active ? 'Etkin' : 'Bekliyor'}
      </p>
      {publicUrl && /^https:\/\//.test(publicUrl) && (
        <LinkButton href={publicUrl} target="_blank" rel="noreferrer">
          Müşteri menüsünü aç
        </LinkButton>
      )}
      <p className="text-sm">
        Özel domain: {text(domain.custom_domain) || 'Tanımlanmadı'} · Doğrulama:{' '}
        {domain.domain_status === 'active' ? 'DNS ve sertifika doğrulandı' : 'Doğrulama bekliyor'}
      </p>
      <SupportForm
        key={text(domain.version)}
        fields={[
          { key: 'subdomain', label: 'Alt alan adı', required: true },
          { key: 'custom_domain', label: 'Özel domain (kaldırmak için boş bırakın)' },
        ]}
        initial={domain}
        disabled={support.busy || !support.can('domains.manage')}
        description="Domain adresi değişebilir ve mevcut QR/bağlantıların erişimi etkilenebilir. DNS ve sertifika hazır olmadan etkinleşmez."
        onSave={async (data) => {
          const ok = await support.save('/domains', 'PUT', {
            ...data,
            expected_subdomain: domain.subdomain,
            expected_version: domain.version ?? '',
            expected_domain: domain.custom_domain ?? '',
            confirmed: true,
          });
          if (ok) reload();
          return ok;
        }}
      />
      <div className="flex flex-wrap gap-3">
        {support.can('domains.manage') && (
          <>
            <ConfirmAction
              label="Platform domainini etkinleştir"
              title="Platform domainini etkinleştir"
              description="Domain ve sertifika durumu kontrol edilerek etkinleştirilir."
              disabled={support.busy}
              onConfirm={async () => {
                const ok = await support.save('/domains/activate', 'POST', {});
                if (ok) reload();
                return ok;
              }}
            />
            <ConfirmAction
              label="Özel domaini doğrula"
              title="Özel domaini doğrula"
              description="DNS doğrulanır ve yapılandırılmış domain sağlayıcısında sertifika hazırlığı başlatılır."
              disabled={support.busy || !domain.custom_domain}
              onConfirm={async () => {
                const ok = await support.save('/domains/verify', 'POST', { prepare: true });
                if (ok) reload();
                return ok;
              }}
            />
          </>
        )}
        <Button variant="secondary" onClick={reload}>
          Durumu yenile
        </Button>
      </div>
      {setup.data && (
        <DataTable
          rows={rows(setup.data.records)}
          rowKey={(r) => text(r.type) + text(r.name)}
          columns={[
            { label: 'DNS türü', render: (r) => text(r.type) },
            { label: 'Ad', render: (r) => text(r.name) },
            { label: 'Değer', render: (r) => text(r.value) },
          ]}
        />
      )}
      {setup.error && <DataState error={setup.error} retry={setup.reload} />}
      <h3 className="text-base font-semibold">QR bağlantısı</h3>
      <p className="break-all text-sm">
        {text(restaurant.qr_url) || 'QR adresi yapılandırılmamış.'}
      </p>
      {text(restaurant.qr_url) && (
        <Button
          variant="secondary"
          onClick={async () => {
            const qr = await import('qrcode');
            const url = await qr.toDataURL(text(restaurant.qr_url), { width: 1024, margin: 4 });
            const a = document.createElement('a');
            a.href = url;
            a.download = 'menu-qr.png';
            a.click();
          }}
        >
          QR indir (PNG)
        </Button>
      )}
    </div>
  );
}
