'use client';
import { z } from 'zod';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { useResource } from '@/lib/api/use-resource';
const schema = z.object({
  emailConfirmed: z.boolean(),
  disabled: z.boolean(),
  mfaEnabled: z.boolean(),
  lockedUntil: z.string().nullable(),
  activeSessions: z.number().int().nonnegative(),
});
export function UserSecurity({ id }: { id: string }) {
  const state = useResource('admin/v1/users/' + id + '/security', schema);
  return (
    <>
      <PageHeading
        title="Kullanıcı güvenliği"
        description="Doğrulama, erişim ve oturum durumu. Kimlik sırları görüntülenmez."
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={[
            {
              name: 'E-posta doğrulaması',
              value: state.data.emailConfirmed ? 'Doğrulandı' : 'Bekliyor',
            },
            { name: 'Hesap erişimi', value: state.data.disabled ? 'Devre dışı' : 'Etkin' },
            { name: 'MFA', value: state.data.mfaEnabled ? 'Etkin' : 'Kapalı' },
            {
              name: 'Geçici giriş kilidi',
              value: state.data.lockedUntil
                ? new Date(state.data.lockedUntil).toLocaleString('tr-TR')
                : 'Yok',
            },
            { name: 'Etkin oturum', value: String(state.data.activeSessions) },
          ]}
          rowKey={(row) => row.name}
          columns={[
            { label: 'Alan', render: (row) => row.name },
            { label: 'Durum', render: (row) => row.value },
          ]}
        />
      )}
    </>
  );
}
