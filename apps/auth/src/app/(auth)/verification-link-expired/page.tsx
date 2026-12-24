import { getTranslations } from '@/lib/i18n/server';
import { MessageScreen } from '@/components/auth/message-screen';

export default async function VerificationLinkExpiredPage() {
  const t = await getTranslations();
  return (
    <MessageScreen
      action={t('Request a new verification link')}
      description={
        <>
          {t(
            'This verification link is invalid or has expired. Request a new link to verify your email address.',
          )}
        </>
      }
      href="/resend-verification-email"
      icon="/brand/auth-expired.svg"
      title={t('Verification link expired')}
    />
  );
}
