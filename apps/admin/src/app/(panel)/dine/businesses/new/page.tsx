import { PermissionGate } from '@/components/permission-gate';
import { SupportCreate } from '@/features/dine/support/support-create';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.content.manage">
      <SupportCreate />
    </PermissionGate>
  );
}
