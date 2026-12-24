import { getTranslations } from '@/lib/i18n/server';
import { MessageScreen } from '@/components/auth/message-screen';

export default async function CheckEmailPage() {
  const t = await getTranslations();
  return (
    <MessageScreen
      action={t('Sign In')}
      description={
        <>
          {t('If an account exists with this email address,')}
          <br />
          {t("we've sent a password reset link.")}
          <br />
          {t('Please check your inbox.')}
        </>
      }
      href="/signin"
      icon="/brand/auth-check.svg"
      title={t('Check your email')}
    />
  );
}
