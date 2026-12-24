import { ProductEditor } from '@/features/platform/product-editor';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.products.manage">
      <ProductEditor />
    </PermissionGate>
  );
}
