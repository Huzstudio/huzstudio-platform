'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import { useEffect, useState } from 'react';
import { Notice } from '@/components/ui/notice';
import { Button } from '@/components/ui/button';
import {
  listLocations,
  lookupLocation,
  type LocationEntry as Entry,
} from '@/lib/account/locations';
export type LocationSelection = {
  countryId: number | null;
  administrativeAreaId: number | null;
  administrativeDistrictId: number | null;
};
function Picker({
  label,
  value,
  onChange,
  parentId,
  countryCode,
  level,
}: {
  label: string;
  value: number | null;
  onChange: (entry: Entry | null) => void;
  parentId?: number | null;
  countryCode?: string;
  level: number;
}) {
  const t = useTranslations();
  const [items, setItems] = useState<Entry[]>([]);
  const [selected, setSelected] = useState<Entry | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    if (value)
      lookupLocation('/' + value)
        .then((entry) => {
          if (active) setSelected(entry);
        })
        .catch(() => {});

    return () => {
      active = false;
    };
  }, [value]);
  const enabled = level === 0 || Boolean(parentId && countryCode);
  const [loaded, setLoaded] = useState(false);
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    if (!enabled) return;
    const controller = new AbortController();
    async function load() {
      setBusy(true);
      setError('');
      try {
        const entries = await listLocations(level, parentId, countryCode, controller.signal);
        if (!controller.signal.aborted) {
          setItems(entries);
          setLoaded(true);
        }
      } catch (error) {
        if (!controller.signal.aborted)
          setError(error instanceof Error ? error.message : t('Konum listesi yüklenemedi.'));
      } finally {
        if (!controller.signal.aborted) setBusy(false);
      }
    }
    void load();
    return () => controller.abort();
  }, [enabled, level, parentId, countryCode, attempt, t]);
  return (
    <div className="flex flex-col gap-2.5">
      <label htmlFor={'location-' + level} className="text-sm">
        {label}
      </label>
      <select
        id={'location-' + level}
        disabled={!enabled || busy || !loaded}
        value={value ?? ''}
        onChange={(event) => {
          const id = Number(event.target.value);
          onChange(
            items.find((entry) => entry.id === id) ?? (selected?.id === id ? selected : null),
          );
        }}
        className="h-11 min-w-0 rounded-xl border border-[var(--border)] bg-white px-3 text-sm disabled:bg-[var(--surface)]"
      >
        <option value="">
          {enabled && (busy || !loaded) && !error ? t('Yükleniyor…') : t('Seçilmedi')}
        </option>
        {selected && selected.id === value && !items.some((entry) => entry.id === selected.id) && (
          <option value={selected.id}>{selected.name}</option>
        )}
        {items.map((entry) => (
          <option key={entry.id} value={entry.id}>
            {entry.name}
          </option>
        ))}
      </select>
      {error && (
        <Button type="button" tone="secondary" onClick={() => setAttempt((value) => value + 1)}>
          {t('Tekrar dene')}
        </Button>
      )}
      <Notice error={error} />
    </div>
  );
}
export function LocationFields({
  value,
  onChange,
}: {
  value: LocationSelection;
  onChange: (value: LocationSelection) => void;
}) {
  const t = useTranslations();
  const [countryCode, setCountryCode] = useState('');
  useEffect(() => {
    let active = true;
    if (value.countryId)
      lookupLocation('/' + value.countryId)
        .then((entry) => {
          if (active) setCountryCode(entry.countryCode);
        })
        .catch(() => {});

    return () => {
      active = false;
    };
  }, [value.countryId]);
  return (
    <fieldset className="flex flex-col gap-5">
      <legend className="mb-4 text-sm font-medium">{t('Konum')}</legend>
      <Picker
        label={t('Ülke / bölge')}
        level={0}
        value={value.countryId}
        onChange={(entry) => {
          setCountryCode(entry?.countryCode ?? '');
          onChange({
            countryId: entry?.id ?? null,
            administrativeAreaId: null,
            administrativeDistrictId: null,
          });
        }}
      />
      <Picker
        key={'area-' + value.countryId}
        label={t('İl / birinci idari bölge')}
        level={1}
        value={value.administrativeAreaId}
        countryCode={countryCode}
        parentId={value.countryId}
        onChange={(entry) =>
          onChange({
            ...value,
            administrativeAreaId: entry?.id ?? null,
            administrativeDistrictId: null,
          })
        }
      />
      <Picker
        key={'district-' + value.administrativeAreaId}
        label={t('İlçe / ikinci idari bölge')}
        level={2}
        value={value.administrativeDistrictId}
        countryCode={countryCode}
        parentId={value.administrativeAreaId}
        onChange={(entry) => onChange({ ...value, administrativeDistrictId: entry?.id ?? null })}
      />
    </fieldset>
  );
}
