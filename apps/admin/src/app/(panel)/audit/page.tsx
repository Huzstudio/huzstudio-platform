import { Audit } from '@/features/administration/audit';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="administration.audit.read">
      <Audit />
    </PermissionGate>
  );
}
