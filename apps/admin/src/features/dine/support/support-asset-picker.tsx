'use client';
import { useContext, useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { supportPageSchema, text } from './support-contracts';
import { SupportAssetContext } from './support-asset-context';
export function SupportAssetPicker({
  label,
  value,
  onChange,
  kind,
  disabled,
}: {
  label: string;
  value: string;
  onChange: (key: string) => void;
  kind: string;
  disabled: boolean;
}) {
  const path = useContext(SupportAssetContext),
    [page, setPage] = useState(1);
  const state = useResource(
    path + '/assets?page=' + page + '&kind=' + kind,
    supportPageSchema,
    undefined,
    !!path,
  );
  if (!state.data || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const options = [
    { value: '', label: 'Görsel yok' },
    ...state.data.items.map((r, i) => ({
      value: text(r.key),
      label:
        'Görsel ' + ((page - 1) * 25 + i + 1) + ' · ' + (Number(r.size) / 1024).toFixed(0) + ' KB',
    })),
  ];
  if (value && !options.some((x) => x.value === value))
    options.push({ value, label: 'Mevcut görsel' });
  return (
    <div className="space-y-2">
      <Choice
        label={label}
        value={value}
        options={options}
        onChange={onChange}
        disabled={disabled}
      />
      {value && (
        <div>
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img
            src={'/api/' + path + '/assets/preview?key=' + encodeURIComponent(value)}
            alt={label}
            className="max-h-32 max-w-full object-contain"
          />
        </div>
      )}
      <div className="flex gap-2">
        <Button
          type="button"
          variant="secondary"
          disabled={page === 1}
          onClick={() => setPage((p) => p - 1)}
        >
          Önceki görseller
        </Button>
        <Button
          type="button"
          variant="secondary"
          disabled={state.data.items.length < 25}
          onClick={() => setPage((p) => p + 1)}
        >
          Sonraki görseller
        </Button>
        <Button type="button" variant="secondary" onClick={state.reload}>
          Görselleri yenile
        </Button>
      </div>
    </div>
  );
}
