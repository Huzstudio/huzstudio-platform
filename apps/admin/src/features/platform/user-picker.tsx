'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema, publicUserSchema } from '@/lib/contracts/admin';
const schema = pageSchema(publicUserSchema);
export function UserPicker({
  value,
  onChange,
  disabled = false,
}: {
  value: string;
  onChange: (id: string) => void;
  disabled?: boolean;
}) {
  const [draft, setDraft] = useState('');
  const [search, setSearch] = useState('');
  const [cursor, setCursor] = useState('');
  const state = useResource(
    'admin/v1/users?' +
      new URLSearchParams({ pageSize: '25', search, ...(cursor ? { cursor } : {}) }),
    schema,
  );
  return (
    <div className="space-y-3">
      <Input
        label="Kullanıcı ara (e-posta başlangıcı)"
        value={draft}
        maxLength={100}
        disabled={disabled}
        onChange={(e) => {
          setDraft(e.target.value);
        }}
      />
      <Button
        disabled={disabled}
        onClick={() => {
          setSearch(draft);
          setCursor('');
          onChange('');
        }}
      >
        Kullanıcıları ara
      </Button>
      {state.error || !state.data ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <Choice
            label="Doğrulanmış etkin kullanıcı"
            value={value}
            onChange={onChange}
            disabled={disabled}
            options={state.data.items
              .filter((u) => u.emailConfirmed && !u.disabled)
              .map((u) => ({ value: u.id, label: u.email ?? u.id }))}
          />
          {!state.data.items.some((u) => u.emailConfirmed && !u.disabled) && (
            <p className="text-sm text-kumo-subtle">Bu sayfada uygun kullanıcı bulunamadı.</p>
          )}
          <div className="flex gap-3">
            {cursor && (
              <Button
                disabled={disabled}
                onClick={() => {
                  setCursor('');
                  onChange('');
                }}
              >
                İlk sayfa
              </Button>
            )}
            {state.data.nextCursor && (
              <Button
                disabled={disabled}
                onClick={() => {
                  setCursor(state.data!.nextCursor!);
                  onChange('');
                }}
              >
                Sonraki kullanıcılar
              </Button>
            )}
          </div>
        </>
      )}
    </div>
  );
}
