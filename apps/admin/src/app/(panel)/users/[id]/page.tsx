import { notFound } from 'next/navigation';
import { UserDetail } from '@/features/administration/user-detail';
import { PermissionGate } from '@/components/permission-gate';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[0-9a-f-]{36}$/i.test(id)) notFound();
  return (
    <PermissionGate permission="platform.users.profile.read">
      <UserDetail id={id} />
    </PermissionGate>
  );
}
