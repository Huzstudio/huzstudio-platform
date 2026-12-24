import { DineBusinesses } from '@/features/dine/businesses';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.read">
      <DineBusinesses issuesOnly />
    </PermissionGate>
  );
}
