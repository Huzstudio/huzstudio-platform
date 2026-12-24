'use client';
import { useSession } from './panel-shell';
export function PermissionGate({
  permission,
  children,
}: {
  permission: string;
  children: React.ReactNode;
}) {
  const session = useSession();
  return session.permissions.includes(permission) ? (
    children
  ) : (
    <div role="alert" className="rounded-lg bg-kumo-base p-8 ring ring-kumo-line">
      <h1 className="text-xl font-semibold">Bu alana erişim yetkiniz yok</h1>
      <p className="mt-2 text-kumo-subtle">
        Gerekli izni bir platform yöneticisinden talep edebilirsiniz.
      </p>
    </div>
  );
}
