import { ProductDetail } from '@/features/platform/product-detail';
import { PermissionGate } from '@/components/permission-gate';
import { notFound } from 'next/navigation';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[a-z][a-z0-9-]{1,63}$/.test(id)) notFound();
  return (
    <PermissionGate permission="platform.products.read">
      <ProductDetail id={id} />
    </PermissionGate>
  );
}
