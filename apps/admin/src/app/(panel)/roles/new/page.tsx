import { RoleEditor } from '@/features/administration/role-editor';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="administration.roles.manage">
      <RoleEditor />
    </PermissionGate>
  );
}
