import { Administrators } from '@/features/administration/administrators';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="administration.administrators.read">
      <Administrators />
    </PermissionGate>
  );
}
