import { CatalogProducts } from '@/features/catalog/catalog-products';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.billing.read">
      <CatalogProducts />
    </PermissionGate>
  );
}
