'use client';
import { useResource } from '@/lib/api/use-resource';
import { roleSchema } from '@/lib/contracts/admin';
import { DataState } from '@/components/data-state';
import { RoleEditor } from './role-editor';
export function RoleDetail({ id }: { id: string }) {
  const state = useResource('admin/v1/roles/' + id, roleSchema);
  return state.data ? (
    <RoleEditor key={state.data.version} role={state.data} />
  ) : (
    <DataState loading={state.loading} error={state.error} retry={state.reload} />
  );
}
