'use client';
import { useSession } from '@/components/panel-shell';
import { read } from '@/lib/api/client';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { administratorSchema, pageSchema, roleSchema } from '@/lib/contracts/admin';
import { AdministratorEditor } from './administrator-editor';
const rolesSchema = pageSchema(roleSchema);
export function AdministratorDetail({ id }: { id: string }) {
  const state = useResource('admin/v1/administrators/' + id, administratorSchema);
  const canReadRoles = useSession().permissions.includes('administration.roles.read');
  const roles = useResource('admin/v1/roles?pageSize=100', rolesSchema, read, canReadRoles);
  if (!state.data || state.error || (canReadRoles && (!roles.data || roles.error)))
    return (
      <DataState
        loading={state.loading || roles.loading}
        error={state.error ?? roles.error}
        retry={() => {
          state.reload();
          roles.reload();
        }}
      />
    );
  return (
    <AdministratorEditor
      key={state.data.version}
      user={state.data}
      roles={roles.data?.items ?? []}
      reload={state.reload}
    />
  );
}
