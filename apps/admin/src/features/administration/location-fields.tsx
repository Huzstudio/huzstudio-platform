'use client';
import { useEffect, useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataState } from '@/components/data-state';
import { read } from '@/lib/api/client';
import { locationPageSchema, type Location } from '@/lib/contracts/locations';

async function loadAll(path: string, signal: AbortSignal): Promise<Location[]> {
  const [route, query = ''] = path.split('?');
  const parameters = new URLSearchParams(query);
  parameters.set('pageSize', '100');
  const rows: Location[] = [];
  for (let pageNumber = 0; pageNumber < 100; pageNumber += 1) {
    const page = await read(route + '?' + parameters, locationPageSchema, signal);
    rows.push(...page.items);
    if (!page.nextCursor) return rows;
    parameters.set('after', page.nextCursor);
  }
  throw new Error('Lokasyon seçimi için sonuç kümesi sınırı aşıldı.');
}

function useOptions(path: string | null, revision: number) {
  const [state, setState] = useState<{
    path: string | null;
    items: Location[];
    error?: string;
    loading: boolean;
  }>({
    path,
    items: [],
    loading: Boolean(path),
  });
  useEffect(() => {
    if (!path) return;
    let active = true;
    const controller = new AbortController();
    loadAll(path, controller.signal)
      .then((items) => {
        if (active) setState({ path, items, loading: false });
      })
      .catch(() => {
        if (active)
          setState({ path, items: [], error: 'Lokasyon listesi alınamadı.', loading: false });
      });
    return () => {
      active = false;
      controller.abort();
    };
  }, [path, revision]);
  return path && state.path === path ? state : { path, items: [], loading: Boolean(path) };
}

export function LocationFields({
  countryId,
  administrativeAreaId,
  administrativeDistrictId,
  canReadLocations,
}: {
  countryId: number | null;
  administrativeAreaId: number | null;
  administrativeDistrictId: number | null;
  canReadLocations: boolean;
}) {
  const [country, setCountry] = useState(countryId ? String(countryId) : '');
  const [area, setArea] = useState(administrativeAreaId ? String(administrativeAreaId) : '');
  const [district, setDistrict] = useState(
    administrativeDistrictId ? String(administrativeDistrictId) : '',
  );
  const [countryRevision, setCountryRevision] = useState(0);
  const [areaRevision, setAreaRevision] = useState(0);
  const [districtRevision, setDistrictRevision] = useState(0);
  const countries = useOptions(
    canReadLocations ? 'admin/v1/locations/entries?kind=country' : null,
    countryRevision,
  );
  const areas = useOptions(
    canReadLocations && country
      ? 'admin/v1/locations/entries?kind=administrative&parentId=' + country
      : null,
    areaRevision,
  );
  const districts = useOptions(
    canReadLocations && area
      ? 'admin/v1/locations/entries?kind=administrative&parentId=' + area
      : null,
    districtRevision,
  );
  const areaOptions = areas.items.filter((row) => row.level === 1);
  const districtOptions = districts.items.filter((row) => row.level === 2);
  const options = (rows: Location[]) =>
    rows.map((row) => ({
      value: String(row.id),
      label: row.name + (!row.sourcePresent ? ' · Kaynakta yok' : row.disabled ? ' · Kapalı' : ''),
    }));

  return (
    <div className="space-y-3 sm:col-span-2">
      <p className="text-sm font-medium">Ortak lokasyon</p>
      <div className="grid gap-5 sm:grid-cols-2">
        <Choice
          label="Ülke / bölge"
          value={country}
          onChange={(value) => {
            setCountry(value);
            setArea('');
            setDistrict('');
          }}
          options={options(countries.items)}
          disabled={!canReadLocations || countries.loading}
        />
        <Choice
          label="İdari alan (ADM1)"
          value={area}
          onChange={(value) => {
            setArea(value);
            setDistrict('');
          }}
          options={options(areaOptions)}
          disabled={!canReadLocations || !country || areas.loading}
        />
        <Choice
          label="İdari alt alan (ADM2)"
          value={district}
          onChange={setDistrict}
          options={options(districtOptions)}
          disabled={!canReadLocations || !area || districts.loading}
        />
      </div>
      <input type="hidden" name="countryId" value={country} />
      <input type="hidden" name="administrativeAreaId" value={area} />
      <input type="hidden" name="administrativeDistrictId" value={district} />
      <p className="text-sm text-kumo-subtle">
        Seçenekler ortak GeoNames kataloğundan yüklenir. ADM1 ve ADM2 adları ülkelerin idari
        düzenine göre değişebilir.
      </p>
      {!canReadLocations && (
        <p className="text-sm text-kumo-subtle">
          Lokasyon kataloğunu görüntüleme izniniz yok. Mevcut seçiminiz korunur; değiştirmek için
          platform.locations.read izni gerekir.
        </p>
      )}
      {countries.error && (
        <DataState error={countries.error} retry={() => setCountryRevision((value) => value + 1)} />
      )}
      {areas.error && (
        <DataState error={areas.error} retry={() => setAreaRevision((value) => value + 1)} />
      )}
      {districts.error && (
        <DataState
          error={districts.error}
          retry={() => setDistrictRevision((value) => value + 1)}
        />
      )}
      {countries.loading || areas.loading || districts.loading ? (
        <div className="flex items-center gap-2 text-sm text-kumo-subtle" role="status">
          Lokasyon seçenekleri yükleniyor…
          <Button
            onClick={() => {
              setCountryRevision((value) => value + 1);
              setAreaRevision((value) => value + 1);
              setDistrictRevision((value) => value + 1);
            }}
          >
            Yenile
          </Button>
        </div>
      ) : null}
    </div>
  );
}
