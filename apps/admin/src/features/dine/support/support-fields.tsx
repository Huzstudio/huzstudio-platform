'use client';
import { Input, Textarea } from '@cloudflare/kumo/components/input';
import { Checkbox } from '@cloudflare/kumo/components/checkbox';
import { Button } from '@cloudflare/kumo/components/button';
import { SupportAssetPicker } from './support-asset-picker';
import { Choice } from '@/components/choice';
import { obj, rows, initialValues, type SupportData, type SupportField } from './support-contracts';
export function SupportFields({
  fields,
  value,
  onChange,
  disabled = false,
  prefix = '',
}: {
  fields: SupportField[];
  value: SupportData;
  onChange: (value: SupportData) => void;
  disabled?: boolean;
  prefix?: string;
}) {
  return (
    <div className="grid gap-4 sm:grid-cols-2">
      {fields.map((f) => {
        const label = prefix + f.label;
        const change = (next: unknown) => onChange({ ...value, [f.key]: next });
        if (f.type === 'object')
          return (
            <fieldset
              key={f.key}
              className="col-span-full space-y-3 border-t border-kumo-line pt-4"
            >
              <legend className="text-sm font-medium">{f.label}</legend>
              <SupportFields
                fields={f.fields ?? []}
                value={obj(value[f.key])}
                onChange={change}
                disabled={disabled}
                prefix={label + ' · '}
              />
            </fieldset>
          );
        if (f.type === 'array')
          return (
            <fieldset
              key={f.key}
              className="col-span-full space-y-4 border-t border-kumo-line pt-4"
            >
              <legend className="text-sm font-medium">{f.label}</legend>
              {rows(value[f.key]).map((item, index) => (
                <div key={index} className="space-y-3">
                  <SupportFields
                    fields={f.fields ?? []}
                    value={item}
                    onChange={(next) =>
                      change(rows(value[f.key]).map((x, i) => (i === index ? next : x)))
                    }
                    disabled={disabled}
                    prefix={label + ' ' + (index + 1) + ' · '}
                  />
                  <Button
                    type="button"
                    variant="secondary"
                    disabled={disabled}
                    onClick={() => change(rows(value[f.key]).filter((_, i) => i !== index))}
                  >
                    {f.label} {index + 1} kaldır
                  </Button>
                </div>
              ))}
              <Button
                type="button"
                variant="secondary"
                disabled={disabled || rows(value[f.key]).length >= (f.max ?? 100)}
                onClick={() => change([...rows(value[f.key]), initialValues(f.fields ?? [], {})])}
              >
                {f.label} ekle
              </Button>
            </fieldset>
          );
        if (f.type === 'asset')
          return (
            <SupportAssetPicker
              key={f.key}
              label={label}
              value={String(value[f.key] ?? '')}
              onChange={change}
              kind={f.kind ?? 'product'}
              disabled={disabled}
            />
          );
        if (f.type === 'boolean')
          return (
            <Checkbox
              key={f.key}
              label={label}
              checked={!!value[f.key]}
              onCheckedChange={(v) => change(!!v)}
              disabled={disabled}
            />
          );
        if (f.type === 'select')
          return (
            <Choice
              key={f.key}
              label={label}
              value={String(value[f.key] ?? '')}
              options={(f.choices ?? []).map((x) => ({ value: x, label: x }))}
              onChange={change}
              disabled={disabled}
            />
          );
        if (f.type === 'textarea')
          return (
            <Textarea
              key={f.key}
              label={label}
              value={String(value[f.key] ?? '')}
              onChange={(e) => change(e.target.value)}
              disabled={disabled}
              required={f.required}
            />
          );
        return (
          <Input
            key={f.key}
            label={label}
            type={f.type === 'number' ? 'number' : 'text'}
            min={f.type === 'number' ? 0 : undefined}
            step={f.type === 'number' ? 1 : undefined}
            value={
              f.type === 'list'
                ? Array.isArray(value[f.key])
                  ? (value[f.key] as unknown[]).join(', ')
                  : ''
                : String(value[f.key] ?? '')
            }
            onChange={(e) =>
              change(
                f.type === 'number'
                  ? Number(e.target.value)
                  : f.type === 'list'
                    ? e.target.value
                        .split(',')
                        .map((x) => x.trim())
                        .filter(Boolean)
                    : e.target.value,
              )
            }
            disabled={disabled}
            required={f.required}
          />
        );
      })}
    </div>
  );
}
