'use client';
import { Select } from '@cloudflare/kumo/components/select';
export function Choice({
  label,
  value,
  onChange,
  options,
  disabled = false,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  options: { value: string; label: string }[];
  disabled?: boolean;
}) {
  return (
    <Select
      label={label}
      placeholder="Seçin…"
      renderValue={(selected) =>
        options.find((option) => option.value === selected)?.label ?? String(selected)
      }
      value={value}
      onValueChange={(value) => {
        if (typeof value === 'string') onChange(value);
      }}
      disabled={disabled}
    >
      {options.map((option) => (
        <Select.Option key={option.value} value={option.value}>
          {option.label}
        </Select.Option>
      ))}
    </Select>
  );
}
