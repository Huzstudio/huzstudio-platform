import { BillingSettings } from '@/features/billing/billing-settings';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.billing.read">
      <BillingSettings />
    </PermissionGate>
  );
}
