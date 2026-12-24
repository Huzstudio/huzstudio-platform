'use client';
import { useState } from 'react';
import { ConfirmAction } from '@/components/confirm-action';
import { Button } from '@cloudflare/kumo/components/button';
import { Badge } from '@cloudflare/kumo/components/badge';
import { Feedback } from '@/components/feedback';
import { PageHeading } from '@/components/page-heading';
import { useSession } from '@/components/panel-shell';
import { write, message } from '@/lib/api/client';
import { RolePicker } from './role-picker';
import type { Administrator, Role } from '@/lib/contracts/admin';
export function AdministratorEditor({
  user,
  roles,
  reload,
}: {
  user: Administrator;
  roles: Role[];
  reload: () => void;
}) {
  const session = useSession();
  const [selected, setSelected] = useState(user.roleIds);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [busy, setBusy] = useState(false);
  const canReadRoles = session.permissions.includes('administration.roles.read');
  const editable =
    session.permissions.includes('administration.administrators.manage') &&
    !user.isRoot &&
    user.id !== session.administrator.id;
  async function mutate(action: string, payload?: unknown) {
    setBusy(true);
    setError('');
    setSuccess('');
    try {
      await write(
        'admin/v1/administrators/' + user.id + '/' + action,
        action === 'invitations' ? 'POST' : 'PUT',
        payload,
        action === 'invitations' ? undefined : user.version,
      );
      setSuccess(
        action === 'invitations'
          ? 'Davet yenileme isteği alındı.'
          : 'Değişiklik kaydedildi. İlgili oturumlar kapatıldı.',
      );
      reload();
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
        title={user.firstName + ' ' + user.lastName}
        description={user.email ?? 'Yönetici hesabı'}
      />
      <div className="max-w-2xl space-y-6">
        <section className="space-y-5 rounded-lg bg-kumo-base p-6 ring ring-kumo-line">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">Hesap erişimi</h2>
            <Badge variant={user.disabled ? 'error' : 'secondary'}>
              {user.isRoot
                ? 'Süper admin'
                : user.disabled
                  ? 'Devre dışı'
                  : user.emailConfirmed
                    ? 'Etkin'
                    : 'Davet bekliyor'}
            </Badge>
          </div>
          <p className="text-sm text-kumo-subtle">
            {user.isRoot
              ? 'Kök hesabın rolü ve durumu panelden değiştirilemez.'
              : user.id === session.administrator.id
                ? 'Kendi rolünüzü ve hesap durumunuzu değiştiremezsiniz.'
                : 'Erişim değişiklikleri bu yöneticinin mevcut oturumlarını kapatır.'}
          </p>
          {canReadRoles ? (
            <RolePicker
              roles={roles.filter((role) =>
                role.permissions.every((permission) => session.permissions.includes(permission)),
              )}
              selected={selected}
              setSelected={setSelected}
              disabled={!editable || busy}
            />
          ) : (
            <p className="text-sm text-kumo-subtle">
              Rol listesini görüntüleme izniniz bulunmuyor.
            </p>
          )}
          {editable && (
            <div className="flex flex-wrap gap-3">
              {canReadRoles && (
                <Button
                  variant="primary"
                  disabled={busy}
                  onClick={() => mutate('roles', { roleIds: selected })}
                >
                  Rolleri kaydet
                </Button>
              )}
              <ConfirmAction
                label={user.disabled ? 'Erişimi aç' : 'Erişimi kapat'}
                title={user.disabled ? 'Yönetici erişimini aç' : 'Yönetici erişimini kapat'}
                description={
                  user.disabled
                    ? 'Yönetici yeniden giriş yapabilir.'
                    : 'Yöneticinin etkin oturumları kapanacak ve yeni girişleri engellenecek.'
                }
                destructive={!user.disabled}
                disabled={busy}
                onConfirm={() => mutate('status', { disabled: !user.disabled })}
              />
              {!user.emailConfirmed && !user.disabled && (
                <Button disabled={busy} onClick={() => mutate('invitations')}>
                  Daveti yeniden gönder
                </Button>
              )}
            </div>
          )}
        </section>
        <Feedback>{error}</Feedback>
        <Feedback success>{success}</Feedback>
      </div>
    </>
  );
}
