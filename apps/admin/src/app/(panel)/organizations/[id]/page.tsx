import { OrganizationDetail } from '@/features/platform/organization-detail';
import { PermissionGate } from '@/components/permission-gate';
import { notFound } from 'next/navigation';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[0-9a-f-]{36}$/.test(id)) notFound();
  return (
    <PermissionGate permission="platform.organizations.read">
      <OrganizationDetail id={id} />
    </PermissionGate>
  );
}
