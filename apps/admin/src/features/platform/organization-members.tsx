'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Choice } from '@/components/choice';
import { DataTable } from '@/components/data-table';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import type { OrganizationDetail } from '@/lib/contracts/platform';
import { UserPicker } from './user-picker';
const roles = [
  { value: 'Owner', label: 'Sahip' },
  { value: 'Administrator', label: 'Yönetici' },
  { value: 'Member', label: 'Üye' },
];
export function OrganizationMembers({
  detail,
  etag,
  reload,
  editable,
}: {
  detail: OrganizationDetail;
  etag: string;
  reload: () => void;
  editable: boolean;
}) {
  const session = useSession();
  const [user, setUser] = useState('');
  const [role, setRole] = useState('Member');
  const [changes, setChanges] = useState<Record<string, string>>({});
  const mutation = useMutation();
  const path = 'admin/v1/organizations/' + detail.organization.id + '/members/';
  const lastOwner = detail.members.filter((m) => m.role === 'Owner').length === 1;
  return (
    <section className="mb-8 space-y-4">
      <h2 className="text-lg font-semibold">Üyeler</h2>
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      <DataTable
        rows={detail.members}
        rowKey={(row) => row.userId}
        columns={[
          {
            label: 'Kullanıcı kimliği',
            render: (row) => <span className="break-all">{row.userId}</span>,
          },
          {
            label: 'Rol',
            render: (row) =>
              editable ? (
                <Choice
                  label="Üye rolü"
                  value={changes[row.userId] ?? row.role}
                  onChange={(value) => setChanges((v) => ({ ...v, [row.userId]: value }))}
                  options={roles}
                  disabled={mutation.busy}
                />
              ) : (
                roles.find((r) => r.value === row.role)?.label
              ),
          },
          {
            label: 'İşlem',
            render: (row) =>
              editable ? (
                <div className="flex flex-wrap gap-2">
                  <ConfirmAction
                    label="Rolü uygula"
                    title="Üye rolünü değiştir"
                    description="Sahiplik devrinde önce yeni sahibi ekleyin. Son sahip düşürülemez."
                    disabled={
                      mutation.busy ||
                      !changes[row.userId] ||
                      changes[row.userId] === row.role ||
                      (lastOwner && row.role === 'Owner')
                    }
                    onConfirm={() =>
                      mutation.run(async () => {
                        await write(path + row.userId, 'PUT', { role: changes[row.userId] }, etag);
                        reload();
                      })
                    }
                  />
                  <ConfirmAction
                    label="Üyeliği kaldır"
                    title="Üyeliği kaldır"
                    description="Kullanıcı hesabı korunur; organizasyon üyeliği kaldırılır."
                    disabled={mutation.busy || (lastOwner && row.role === 'Owner')}
                    destructive
                    onConfirm={() =>
                      mutation.run(async () => {
                        await write(path + row.userId, 'DELETE', undefined, etag);
                        reload();
                      })
                    }
                  />
                </div>
              ) : (
                'Salt okunur'
              ),
          },
        ]}
      />
      {editable && session.permissions.includes('platform.users.read') && (
        <LayerCard className="max-w-xl p-6">
          <form
            className="space-y-4"
            onSubmit={(e) => {
              e.preventDefault();
              void mutation.run(async () => {
                await write(path + user, 'PUT', { role }, etag);
                reload();
              });
            }}
          >
            <h3 className="text-base font-semibold">Üye ekle veya rol ata</h3>
            <UserPicker value={user} onChange={setUser} disabled={mutation.busy} />
            <Choice
              label="Üyelik rolü"
              value={role}
              onChange={setRole}
              options={roles}
              disabled={mutation.busy}
            />
            <Button
              type="submit"
              variant="primary"
              disabled={mutation.busy || !user || detail.members.some((m) => m.userId === user)}
            >
              Üye ekle
            </Button>
          </form>
        </LayerCard>
      )}
    </section>
  );
}
