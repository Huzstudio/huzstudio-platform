import { notFound } from 'next/navigation';
import { UserSecurity } from '@/features/administration/user-security';
import { PermissionGate } from '@/components/permission-gate';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[0-9a-f-]{36}$/i.test(id)) notFound();
  return (
    <PermissionGate permission="platform.users.security.read">
      <UserSecurity id={id} />
    </PermissionGate>
  );
}
