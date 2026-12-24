'use client';
import { DataState } from '@/components/data-state';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { organizationDetailSchema } from '@/lib/contracts/platform';
import { OrganizationEditor } from './organization-editor';
export function OrganizationDetail({ id }: { id: string }) {
  const state = useVersionedResource('admin/v1/organizations/' + id, organizationDetailSchema);
  if (!state.data || !state.etag || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  return (
    <OrganizationEditor
      key={state.etag}
      detail={state.data}
      etag={state.etag}
      reload={state.reload}
    />
  );
}
