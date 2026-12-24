import { Operations } from '@/features/operations/operations';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.operations.read">
      <Operations />
    </PermissionGate>
  );
}
