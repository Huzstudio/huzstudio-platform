import { CatalogHistory } from '@/features/catalog/catalog-history';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="products.dine.billing.read">
      <CatalogHistory />
    </PermissionGate>
  );
}
