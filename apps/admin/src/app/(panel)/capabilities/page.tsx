import { Capabilities } from '@/features/administration/capabilities';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="administration.overview.read">
      <Capabilities />
    </PermissionGate>
  );
}
