'use client';
import { useState } from 'react';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { Choice } from '@/components/choice';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { useResource } from '@/lib/api/use-resource';
import { locationPageSchema, type Location } from '@/lib/contracts/locations';
import { LocationSource } from './location-source';
export function Locations() {
  const [filter, setFilter] = useState({ country: '', kind: 'country', q: '' });
  const [kind, setKind] = useState('country');
  const [trail, setTrail] = useState<Location[]>([]);
  const [history, setHistory] = useState<string[]>([]);
  const parent = trail.at(-1);
  const query = new URLSearchParams({
    pageSize: '50',
    ...filter,
    ...(parent ? { parentId: String(parent.id), kind: '' } : {}),
    ...(history.at(-1) ? { after: history.at(-1)! } : {}),
  });
  const state = useResource('admin/v1/locations/entries?' + query, locationPageSchema);
  return (
    <>
      <PageHeading
        title="Lokasyon kataloğu"
        description="Ülkeleri, idari birimleri ve yerleşimleri ortak kaynaktan inceleyin. İdari düzeyler ülkeye göre değişir."
      />
      <LocationSource />
      <form
        className="mb-5 flex flex-wrap items-start gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          setFilter({
            country: String(data.get('country') ?? '').toUpperCase(),
            kind,
            q: String(data.get('q') ?? '').trim(),
          });
          setTrail([]);
          setHistory([]);
        }}
      >
        <Input
          label="Ülke kodu"
          name="country"
          placeholder="TR"
          maxLength={2}
          pattern="[A-Za-z]{2}"
        />
        <Input
          label="Ad başlangıcı"
          name="q"
          maxLength={100}
          description="En az 2 karakter. Ülke dışındaki türlerde ülke kodu gerekir."
        />
        <Choice
          label="Kayıt türü"
          value={kind}
          onChange={setKind}
          options={[
            { value: 'country', label: 'Ülkeler / bölgeler' },
            { value: 'administrative', label: 'İdari birimler' },
            { value: 'locality', label: 'Yerleşimler' },
            { value: '', label: 'Tüm türler' },
          ]}
        />
        <Button className="mt-8" type="submit">
          Filtrele
        </Button>
      </form>
      {trail.length > 0 && (
        <div className="mb-4 flex flex-wrap items-center gap-2 text-sm">
          <Button
            onClick={() => {
              setTrail([]);
              setHistory([]);
            }}
          >
            Filtreye dön
          </Button>
          {trail.map((row, index) => (
            <Button
              key={row.id}
              onClick={() => {
                setTrail((value) => value.slice(0, index + 1));
                setHistory([]);
              }}
            >
              {row.name}
            </Button>
          ))}
        </div>
      )}
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => String(row.id)}
            empty="Bu filtre veya üst kayıt için lokasyon bulunamadı."
            columns={[
              {
                label: 'Ad',
                render: (row) => <LinkButton href={'/locations/' + row.id}>{row.name}</LinkButton>,
              },
              {
                label: 'Ülke / kıta',
                render: (row) => row.countryCode + ' / ' + row.continentCode,
              },
              {
                label: 'Tür / düzey',
                render: (row) =>
                  row.kind === 'country'
                    ? 'Ülke / bölge'
                    : row.kind === 'locality'
                      ? 'Yerleşim'
                      : 'ADM' + row.level,
              },
              {
                label: 'Durum',
                render: (row) =>
                  !row.sourcePresent ? 'Kaynakta kaldırılmış' : row.disabled ? 'Kapalı' : 'Etkin',
              },
              {
                label: 'Alt kayıtlar',
                render: (row) =>
                  row.kind === 'locality' ? (
                    '—'
                  ) : (
                    <Button
                      onClick={() => {
                        setTrail((value) => [...value, row]);
                        setHistory([]);
                      }}
                    >
                      Alt kayıtları göster
                    </Button>
                  ),
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((value) => value.slice(0, -1))}
            next={
              state.data.nextCursor
                ? () => setHistory((value) => [...value, state.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
      <p className="mt-5 text-sm text-kumo-subtle">
        Alt kayıtlar listesi idari birimler ve yerleşimleri birlikte içerebilir. Katalog kimlikleri
        GeoNames kimliğidir; koordinatlar merkez noktasıdır.
      </p>
    </>
  );
}
