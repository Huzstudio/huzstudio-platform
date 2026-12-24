'use client';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { useSession } from '@/components/panel-shell';
import { SupportHub } from './support/support-hub';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useResource } from '@/lib/api/use-resource';
import { dineDetailSchema } from '@/lib/contracts/dine';
import { issueLabel, planLabel, subscriptionLabel } from './dine-labels';
export function DineBusinessDetail({ id }: { id: string }) {
  const session = useSession();
  const state = useResource('admin/v1/dine/businesses/' + id, dineDetailSchema);
  if (!state.data || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const { business, menus, publications } = state.data;
  const fields = [
    ['İşletme kimliği', business.id],
    ['Organizasyon kimliği', business.organizationId],
    ['Kurulum', business.onboardingCompleted ? 'Tamamlandı' : 'Devam ediyor'],
    ['Plan', planLabel(business.plan)],
    ['Abonelik', subscriptionLabel(business.subscriptionStatus)],
    ['Alt alan adı', business.subdomain ?? 'Tanımlanmadı'],
    ['Alt alan adı kaydı', business.subdomainActive ? 'Etkin' : 'Etkin değil'],
    ['Özel domain', business.customDomain ?? 'Tanımlanmadı'],
    [
      'Özel domain durumu',
      !business.customDomain
        ? 'Tanımlanmadı'
        : business.domainStatus === 'active'
          ? 'Etkin'
          : 'Doğrulama bekliyor',
    ],
    ['Menü / yayın kaydı', business.menuCount + ' / ' + business.publishedMenuCount],
    ['Görsel / yedek sayısı', state.data.assetCount + ' / ' + state.data.backupCount],
    ['Oluşturulma', new Date(business.createdAt).toLocaleString('tr-TR')],
  ];
  return (
    <SupportHub
      id={id}
      organizationId={business.organizationId}
      name={business.name}
      reload={state.reload}
    >
      <div className="space-y-5">
        {session.permissions.includes('platform.organizations.read') && (
          <LinkButton href={'/organizations/' + business.organizationId}>
            Organizasyonu ve sahiplerini incele
          </LinkButton>
        )}
        <DataTable
          rows={fields}
          rowKey={(row) => row[0]}
          columns={[
            { label: 'Alan', render: (row) => row[0] },
            { label: 'Değer', render: (row) => row[1] },
          ]}
        />
        <h2 className="text-lg font-semibold">Kontrol gereksinimleri</h2>
        <DataTable
          rows={business.issues}
          rowKey={(row) => row}
          empty="Mevcut kayıtlarda sorun saptanmadı."
          columns={[{ label: 'Durum', render: issueLabel }]}
        />
        <h2 className="text-lg font-semibold">Menüler</h2>
        {state.data.menusTruncated && (
          <p className="text-sm text-kumo-subtle">İlk 100 menü gösteriliyor.</p>
        )}
        <DataTable
          rows={menus}
          rowKey={(row) => row.id}
          columns={[
            { label: 'Menü', render: (row) => row.name },
            { label: 'Durum', render: (row) => (row.isActive ? 'Etkin' : 'Pasif') },
            {
              label: 'Kategori / ürün',
              render: (row) => row.categoryCount + ' / ' + row.productCount,
            },
            {
              label: 'Son güncelleme',
              render: (row) => new Date(row.updatedAt).toLocaleString('tr-TR'),
            },
          ]}
        />
        <h2 className="text-lg font-semibold">Yayın kayıtları</h2>
        {state.data.publicationsTruncated && (
          <p className="text-sm text-kumo-subtle">İlk 100 yayın kaydı gösteriliyor.</p>
        )}
        <DataTable
          rows={publications}
          rowKey={(row) => row.menuId}
          columns={[
            {
              label: 'Menü',
              render: (row) => menus.find((menu) => menu.id === row.menuId)?.name ?? row.menuId,
            },
            {
              label: 'Yayın',
              render: (row) => (row.isPublished ? 'Yayında olarak kayıtlı' : 'Yayında değil'),
            },
            { label: 'Revizyon', render: (row) => row.revision },
            { label: 'Tarih', render: (row) => new Date(row.publishedAt).toLocaleString('tr-TR') },
          ]}
        />
      </div>
    </SupportHub>
  );
}
