import { notFound } from 'next/navigation';
import { PermissionGate } from '@/components/permission-gate';
import { LocationDetail } from '@/features/locations/location-detail';
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!/^[1-9][0-9]{0,9}$/.test(id)) notFound();
  return (
    <PermissionGate permission="platform.locations.read">
      <LocationDetail id={id} />
    </PermissionGate>
  );
}
