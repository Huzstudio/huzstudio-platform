'use client';
import { DataState } from '@/components/data-state';
import { OrganizationMembers } from '@/features/platform/organization-members';
import { OrganizationProducts } from '@/features/platform/organization-products';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { organizationDetailSchema } from '@/lib/contracts/platform';
import { useSession } from '@/components/panel-shell';
export function SupportTeam({ organizationId }: { organizationId: string }) {
  const session = useSession();
  const state = useVersionedResource(
    'admin/v1/organizations/' + organizationId,
    organizationDetailSchema,
  );
  if (!state.data || !state.etag || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const editable = session.permissions.includes('platform.organizations.manage');
  return (
    <div className="space-y-6">
      <p className="text-sm text-kumo-subtle">
        Sahiplik devrinde önce yeni sahibi ekleyin, ardından önceki sahibin rolünü değiştirin. Dine
        erişimini kapatmak için ürün erişimini kaldırabilirsiniz; işletme verileri korunur.
      </p>
      <OrganizationMembers
        detail={state.data}
        etag={state.etag}
        reload={state.reload}
        editable={editable}
      />
      <OrganizationProducts
        detail={state.data}
        etag={state.etag}
        reload={state.reload}
        editable={editable}
      />
    </div>
  );
}
