import { SiteVisits } from '@/features/site-visits/site-visits';
import { PermissionGate } from '@/components/permission-gate';
export default function Page() {
  return (
    <PermissionGate permission="platform.site-visits.read">
      <SiteVisits />
    </PermissionGate>
  );
}
