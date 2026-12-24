import { PermissionGate } from '@/components/permission-gate';
import { Overview } from '@/features/administration/overview';
export default function Page() {
  return (
    <PermissionGate permission="administration.overview.read">
      <Overview />
    </PermissionGate>
  );
}
