import { InviteAdministrator } from '@/features/administration/invite-administrator';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="administration.administrators.manage">
      <InviteAdministrator />
    </PermissionGate>
  );
}
