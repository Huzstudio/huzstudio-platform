import { Users } from '@/features/administration/users';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.users.read">
      <Users />
    </PermissionGate>
  );
}
