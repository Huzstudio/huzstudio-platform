'use client';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { z } from 'zod';
import { ConfirmAction } from '@/components/confirm-action';
import { Checkbox } from '@cloudflare/kumo/components/checkbox';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { permissionSchema } from '@/lib/contracts/admin';
import type { Role } from '@/lib/contracts/admin';
import { write, message } from '@/lib/api/client';
const schema = z.array(permissionSchema);
export function RoleEditor({ role }: { role?: Role }) {
  const session = useSession();
  const router = useRouter();
  const permissions = useResource('admin/v1/permissions', schema);
  const [selected, setSelected] = useState(role?.permissions ?? []);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [success, setSuccess] = useState('');
  const [version, setVersion] = useState(role?.version);
  const editable =
    session.permissions.includes('administration.roles.manage') &&
    !role?.isBuiltIn &&
    (!role || !session.administrator.roleIds.includes(role.id));
  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      const response = await write(
        'admin/v1/roles' + (role ? '/' + role.id + '/permissions' : ''),
        role ? 'PUT' : 'POST',
        {
          ...(role ? {} : { name: data.get('name') }),
          description: data.get('description'),
          permissions: selected,
        },
        version,
      );
      if (role) {
        setVersion(response.headers.get('etag')?.replaceAll('"', ''));
        setSuccess('Rol izinleri kaydedildi. Bu role bağlı oturumlar kapatıldı.');
      } else {
        router.push('/roles');
        router.refresh();
      }
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  async function remove() {
    if (!role) return false;
    setBusy(true);
    setError('');
    try {
      await write('admin/v1/roles/' + role.id, 'DELETE', undefined, version);
      router.push('/roles');
      return true;
    } catch (error) {
      setError(message(error));
      return false;
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        title={role ? role.name : 'Rol oluştur'}
        description={
          role?.isBuiltIn
            ? 'Yerleşik roller korunur ve değiştirilemez.'
            : role && session.administrator.roleIds.includes(role.id)
              ? 'Kendinize atanmış rolün izinlerini değiştiremezsiniz.'
              : 'Yalnızca sahip olduğunuz izinleri başka bir role verebilirsiniz.'
        }
      />
      {!permissions.data ? (
        <DataState
          loading={permissions.loading}
          error={permissions.error}
          retry={permissions.reload}
        />
      ) : (
        <form
          onSubmit={submit}
          className="max-w-3xl space-y-6 rounded-lg bg-kumo-base p-6 ring ring-kumo-line"
        >
          <fieldset disabled={busy || !editable} className="space-y-5">
            <Input
              label="Rol adı"
              name="name"
              defaultValue={role?.name}
              disabled={Boolean(role)}
              required={!role}
              pattern="[A-Za-z][A-Za-z0-9_-]{2,63}"
              description="3–64 karakter; harf, rakam, tire ve alt çizgi."
            />
            <Input
              label="Açıklama"
              name="description"
              defaultValue={role?.description}
              maxLength={250}
            />
            <fieldset>
              <legend className="mb-3 font-medium">İzinler</legend>
              <div className="divide-y divide-kumo-line rounded-lg ring ring-kumo-line">
                {permissions.data.map((permission) => (
                  <div key={permission.id} className="p-4">
                    <Checkbox
                      checked={selected.includes(permission.id)}
                      disabled={!editable || !session.permissions.includes(permission.id)}
                      onCheckedChange={(checked) =>
                        setSelected(
                          checked
                            ? [...selected, permission.id]
                            : selected.filter((value) => value !== permission.id),
                        )
                      }
                      label={
                        <span>
                          <span className="font-medium">{permission.id}</span>
                          <span className="mt-1 block text-sm text-kumo-subtle">
                            {permission.description}
                          </span>
                        </span>
                      }
                    />
                  </div>
                ))}
              </div>
            </fieldset>
          </fieldset>
          <Feedback>{error}</Feedback>
          <Feedback success>{success}</Feedback>
          {editable && (
            <div className="flex flex-wrap gap-3">
              <Button type="submit" variant="primary" disabled={busy}>
                {busy ? 'Kaydediliyor…' : 'Rolü kaydet'}
              </Button>
              {role && (
                <ConfirmAction
                  label="Rolü sil"
                  title="Özel rolü sil"
                  description="Bu rol kalıcı olarak silinecek. Yöneticilere atanmış roller silinemez."
                  destructive
                  disabled={busy}
                  onConfirm={remove}
                />
              )}
            </div>
          )}
        </form>
      )}
    </>
  );
}
