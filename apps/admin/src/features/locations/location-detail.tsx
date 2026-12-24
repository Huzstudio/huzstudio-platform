'use client';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { Feedback } from '@/components/feedback';
import { ConfirmAction } from '@/components/confirm-action';
import { useSession } from '@/components/panel-shell';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { locationSchema } from '@/lib/contracts/locations';
export function LocationDetail({ id }: { id: string }) {
  const state = useVersionedResource('admin/v1/locations/entries/' + id, locationSchema);
  const mutation = useMutation();
  const editable = useSession().permissions.includes('platform.locations.manage');
  if (!state.data || !state.etag || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const row = state.data;
  return (
    <>
      <PageHeading
        title={row.name}
        description={'GeoNames #' + row.id + ' · ' + row.countryCode}
        action={<LinkButton href="/locations">Kataloğa dön</LinkButton>}
      />
      <DataTable
        rows={[
          {
            name: 'Tür / düzey',
            value:
              row.kind === 'country'
                ? 'Ülke / bölge'
                : row.kind === 'locality'
                  ? 'Yerleşim'
                  : 'ADM' + row.level,
          },
          { name: 'ASCII adı', value: row.asciiName || '—' },
          { name: 'Kaynak durumu', value: row.sourcePresent ? 'Mevcut' : 'Kaynakta kaldırılmış' },
          { name: 'Erişim', value: row.disabled ? 'Kapalı' : 'Etkin' },
          {
            name: 'Ara düzey eksikliği',
            value: row.parentIncomplete
              ? 'En yakın mevcut ataya bağlandı'
              : 'Kaynak ilişkisi mevcut',
          },
          {
            name: 'Enlem / boylam (WGS84)',
            value: row.latitude === null ? '—' : row.latitude + ', ' + row.longitude,
          },
          { name: 'Kaynak değişikliği', value: row.sourceModified ?? '—' },
        ]}
        rowKey={(item) => item.name}
        columns={[
          { label: 'Alan', render: (item) => item.name },
          { label: 'Değer', render: (item) => item.value },
        ]}
      />
      <div className="mt-5 flex flex-wrap gap-3">
        {row.parentId && (
          <LinkButton href={'/locations/' + row.parentId}>Üst kaydı görüntüle</LinkButton>
        )}
        {editable && (
          <ConfirmAction
            label={row.disabled ? 'Erişimi aç' : 'Erişimi kapat'}
            title="Lokasyon erişimini değiştir"
            description="Kapalı kayıt ve ona bağlı alt kayıtlar genel API seçimlerinde gösterilmez. Kaynak güncellemesi bu tercihi değiştirmez. Üst kaydı kapalı olan bir alt kaydı açmak tek başına erişim sağlamaz."
            destructive={!row.disabled}
            disabled={mutation.busy}
            onConfirm={() =>
              mutation.run(async () => {
                await write(
                  'admin/v1/locations/entries/' + id + '/status',
                  'PUT',
                  { disabled: !row.disabled },
                  state.etag,
                );
                state.reload();
              })
            }
          />
        )}
      </div>
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      <p className="mt-5 text-sm text-kumo-subtle">
        Veri: GeoNames · CC BY 4.0. Kaynak adı/koordinatı panelden değiştirilmez; kaynak ile yönetim
        tercihi ayrı tutulur.
      </p>
    </>
  );
}
