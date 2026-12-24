import { CatalogDiscounts } from '@/features/catalog/catalog-discounts';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.billing.read">
      <CatalogDiscounts />
    </PermissionGate>
  );
}
