import { BillingOrders } from '@/features/billing/billing-orders';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.billing.read">
      <BillingOrders />
    </PermissionGate>
  );
}
