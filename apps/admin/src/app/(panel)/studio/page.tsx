import { PermissionGate } from '@/components/permission-gate';
import { Studio } from '@/features/studio/studio';
export default function Page() {
  return (
    <PermissionGate permission="platform.studio.manage">
      <Studio />
    </PermissionGate>
  );
}
