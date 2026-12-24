import { BillingSubscriptions } from '@/features/billing/billing-subscriptions';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.billing.read">
      <BillingSubscriptions />
    </PermissionGate>
  );
}
