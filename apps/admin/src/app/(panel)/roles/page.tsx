import { Roles } from '@/features/administration/roles';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="administration.roles.read">
      <Roles />
    </PermissionGate>
  );
}
