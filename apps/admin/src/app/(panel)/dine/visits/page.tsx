import { MenuVisits } from '@/features/menu-visits/menu-visits';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.visits.read">
      <MenuVisits />
    </PermissionGate>
  );
}
