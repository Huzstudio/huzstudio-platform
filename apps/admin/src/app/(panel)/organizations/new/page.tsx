import { OrganizationCreate } from '@/features/platform/organization-create';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.organizations.manage">
      <PermissionGate permission="platform.users.read">
        <OrganizationCreate />
      </PermissionGate>
    </PermissionGate>
  );
}
