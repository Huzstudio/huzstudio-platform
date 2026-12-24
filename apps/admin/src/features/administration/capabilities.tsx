'use client';
import { z } from 'zod';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useResource } from '@/lib/api/use-resource';
import { capabilitySchema } from '@/lib/contracts/admin';
const names: Record<string, string> = {
  'admin.access': 'Yönetici erişimi ve roller',
  'public.directory': 'Genel kullanıcı dizini',
  'public.management': 'Kullanıcı profili ve hesap erişimi',
  'identity.turnstile': 'Ortak bot koruması (Turnstile)',
  'identity.mfa': 'İsteğe bağlı iki adımlı doğrulama',
  'platform.locations': 'Küresel lokasyon kataloğu',
  'platform.organizations': 'Organizasyonlar ve üyelikler',
  'platform.products': 'Ürün kataloğu ve organizasyon erişimi',
  'platform.operations': 'Operasyon metrikleri ve güvenli loglar',
  'public.identity': 'Genel kullanıcı kimliği ve güvenlik durumu',
  'public.profile': 'Ortak kullanıcı profili',
  media: 'WebP görseller ve moderasyon',
  'host.health': 'Servis sağlık kontrolleri',
};
const schema = z.array(capabilitySchema);
export function Capabilities() {
  const state = useResource('admin/v1/capabilities', schema);
  return (
    <>
      <PageHeading
        title="Platform yetenekleri"
        description="Her özelliğin backend, panel ve yönetim kapsamını takip edin."
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data}
          rowKey={(row) => row.id}
          columns={[
            {
              label: 'Özellik',
              render: (row) => (
                <div>
                  <p className="font-medium">{names[row.id] ?? row.name}</p>
                  <p className="mt-1 text-xs text-kumo-subtle">{row.id}</p>
                </div>
              ),
            },
            {
              label: 'Backend',
              render: (row) => (
                <Badge variant={row.backendState === 'implemented' ? 'success' : 'secondary'}>
                  {row.backendState === 'implemented' ? 'Mevcut' : 'Planlandı'}
                </Badge>
              ),
            },
            {
              label: 'Panel',
              render: (row) => (
                <Badge variant={row.panelState === 'implemented' ? 'success' : 'secondary'}>
                  {row.panelState === 'implemented' ? 'Mevcut' : 'Planlandı'}
                </Badge>
              ),
            },
            {
              label: 'Yönetim kapsamı',
              render: (row) =>
                row.managementState === 'implemented'
                  ? 'Görüntüleme ve yönetim'
                  : row.managementState === 'read_only'
                    ? 'Yalnızca görüntüleme'
                    : row.managementState === 'self_service'
                      ? 'Hesap sahibi yönetir'
                      : 'Henüz eklenmedi',
            },
            {
              label: 'API alanı',
              render: (row) => (
                <div className="space-y-1 font-mono text-xs text-kumo-subtle">
                  {row.apiPaths.map((path) => (
                    <p key={path}>{path}</p>
                  ))}
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  );
}
