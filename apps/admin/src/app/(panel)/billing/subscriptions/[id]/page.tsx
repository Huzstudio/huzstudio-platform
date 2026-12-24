import { BillingDetail } from '@/features/billing/billing-detail';
import { PermissionGate } from '@/components/permission-gate';
import { notFound } from 'next/navigation';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id)) notFound();
  return (
    <PermissionGate permission="products.dine.billing.read">
      <BillingDetail id={id} />
    </PermissionGate>
  );
}
