import { PermissionGate } from '@/components/permission-gate';
import { StudioMessages } from '@/features/studio/messages';
export default function Page() {
  return (
    <PermissionGate permission="platform.studio.manage">
      <StudioMessages />
    </PermissionGate>
  );
}
