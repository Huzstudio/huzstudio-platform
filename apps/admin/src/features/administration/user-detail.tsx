'use client';
import { useSession } from '@/components/panel-shell';
import { DataState } from '@/components/data-state';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { userDetailSchema } from '@/lib/contracts/platform';
import { UserEditor } from './user-editor';
export function UserDetail({ id }: { id: string }) {
  const state = useVersionedResource('admin/v1/users/' + id, userDetailSchema);
  const session = useSession();
  if (!state.data || !state.etag || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  return (
    <UserEditor
      key={state.etag}
      user={state.data}
      etag={state.etag}
      reload={state.reload}
      editable={session.permissions.includes('platform.users.manage')}
      canReadLocations={session.permissions.includes('platform.locations.read')}
    />
  );
}
