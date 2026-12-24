import { PermissionGate } from '@/components/permission-gate';
import { MailCenter } from '@/features/mail/mail-center';
export default function Page() {
  return (
    <PermissionGate permission="platform.mail.read">
      <MailCenter />
    </PermissionGate>
  );
}
