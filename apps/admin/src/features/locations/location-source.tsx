'use client';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { locationSourceSchema } from '@/lib/contracts/locations';
export function LocationSource() {
  const state = useResource('admin/v1/locations/source', locationSourceSchema);
  if (!state.data || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const data = state.data;
  return (
    <LayerCard className="mb-6 space-y-2 p-5 text-sm">
      <h2 className="text-base font-semibold">Veri kaynağı ve kapsam</h2>
      <p>
        <a
          href="https://www.geonames.org/"
          className="text-kumo-link"
          target="_blank"
          rel="noreferrer"
        >
          GeoNames
        </a>{' '}
        ·{' '}
        <a
          href="https://creativecommons.org/licenses/by/4.0/"
          className="text-kumo-link"
          target="_blank"
          rel="noreferrer"
        >
          CC BY 4.0
        </a>{' '}
        · Huzstudio tarafından filtrelenip ilişkilendirildi.
      </p>
      <p>
        {data.manifest.counts.country.toLocaleString('tr-TR')} ülke/bölge ·{' '}
        {data.manifest.counts.administrative.toLocaleString('tr-TR')} idari birim ·{' '}
        {data.manifest.counts.locality.toLocaleString('tr-TR')} yerleşim
      </p>
      <p className="text-kumo-subtle">
        Aktarım: {new Date(data.importedAt).toLocaleString('tr-TR')}. Eksik ara idari basamakla
        ilişkilendirilen kayıt: {data.manifest.counts.incompleteParents.toLocaleString('tr-TR')}.
        Kaynak eksiksizlik garantisi vermez.
      </p>
      <p className="text-kumo-subtle">
        ADM1–ADM4 ve güncel yerleşimler. ADM5, sınır poligonları, adres doğrulaması ve tam dil
        çevirileri bu sürümde yoktur. İçe aktarma operatör komutudur.
      </p>
    </LayerCard>
  );
}
