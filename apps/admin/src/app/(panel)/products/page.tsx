import { Products } from '@/features/platform/products';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.products.read">
      <Products />
    </PermissionGate>
  );
}
