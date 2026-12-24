'use client';
import { Checkbox } from '@cloudflare/kumo/components/checkbox';
import type { Role } from '@/lib/contracts/admin';
export function RolePicker({
  roles,
  selected,
  setSelected,
  disabled = false,
}: {
  roles: Role[];
  selected: string[];
  setSelected: (value: string[]) => void;
  disabled?: boolean;
}) {
  return (
    <fieldset disabled={disabled} className="space-y-3">
      <legend className="mb-3 font-medium">Atanacak roller</legend>
      {roles
        .filter((role) => role.name !== 'SuperAdmin')
        .map((role) => (
          <div key={role.id} className="border-b border-kumo-line py-3">
            <Checkbox
              checked={selected.includes(role.id)}
              disabled={disabled}
              onCheckedChange={(checked) =>
                setSelected(
                  checked ? [...selected, role.id] : selected.filter((id) => id !== role.id),
                )
              }
              label={
                <span>
                  <span className="font-medium">{role.name}</span>
                  <span className="mt-1 block text-sm text-kumo-subtle">{role.description}</span>
                </span>
              }
            />
          </div>
        ))}
      {roles.length === 0 && <p className="text-kumo-subtle">Atanabilir rol bulunamadı.</p>}
    </fieldset>
  );
}
