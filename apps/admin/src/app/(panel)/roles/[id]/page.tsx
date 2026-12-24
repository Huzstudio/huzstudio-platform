import { RoleDetail } from '@/features/administration/role-detail';
import { PermissionGate } from '@/components/permission-gate';
import { notFound } from 'next/navigation';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[0-9a-f-]{36}$/i.test(id)) notFound();
  return (
    <PermissionGate permission="administration.roles.read">
      <RoleDetail id={id} />
    </PermissionGate>
  );
}
