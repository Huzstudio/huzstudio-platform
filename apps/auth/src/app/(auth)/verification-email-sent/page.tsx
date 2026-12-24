import { getTranslations } from '@/lib/i18n/server';
import { MessageScreen } from '@/components/auth/message-screen';

export default async function VerificationEmailSentPage() {
  const t = await getTranslations();
  return (
    <MessageScreen
      action={t('Resend verification email')}
      description={
        <>
          {t(
            "We've sent a verification link to your email address. Please check your inbox to continue.",
          )}
        </>
      }
      footer={{
        href: '/signin',
        linkText: t('Sign In'),
        text: t('Already verified?'),
      }}
      href="/resend-verification-email"
      icon="/brand/auth-verification-email.svg"
      title={t('Check your email')}
    />
  );
}
