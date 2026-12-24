import { PermissionGate } from '@/components/permission-gate';
import { Locations } from '@/features/locations/locations';
export default function Page() {
  return (
    <PermissionGate permission="platform.locations.read">
      <Locations />
    </PermissionGate>
  );
}
