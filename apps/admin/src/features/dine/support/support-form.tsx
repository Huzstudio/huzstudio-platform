'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { ConfirmAction } from '@/components/confirm-action';
import { SupportFields } from './support-fields';
import { initialValues, type SupportData, type SupportField } from './support-contracts';
export function SupportForm({
  fields,
  initial = {},
  onSave,
  label = 'Değişiklikleri kaydet',
  disabled = false,
  description = 'Değişiklikler bu müşteri işletmesine uygulanacak ve yönetici hesabınızla kaydedilecektir.',
}: {
  fields: SupportField[];
  initial?: SupportData;
  onSave: (data: SupportData) => Promise<boolean>;
  label?: string;
  disabled?: boolean;
  description?: string;
}) {
  const [value, setValue] = useState(() => initialValues(fields, initial));
  const [review, setReview] = useState(false);
  return (
    <form
      className="space-y-4"
      onSubmit={(e) => {
        e.preventDefault();
        setReview(true);
      }}
    >
      <SupportFields
        fields={fields}
        value={value}
        onChange={(v) => {
          setValue(v);
          setReview(false);
        }}
        disabled={disabled}
      />
      <div className="flex flex-wrap gap-3">
        <Button type="submit" disabled={disabled}>
          Değişiklikleri gözden geçir
        </Button>
        {review && (
          <ConfirmAction
            label={label}
            title={label}
            description={description}
            disabled={disabled}
            onConfirm={() => onSave(value)}
          />
        )}
      </div>
    </form>
  );
}
