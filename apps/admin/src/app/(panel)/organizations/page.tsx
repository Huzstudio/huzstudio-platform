import { Organizations } from '@/features/platform/organizations';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.organizations.read">
      <Organizations />
    </PermissionGate>
  );
}
