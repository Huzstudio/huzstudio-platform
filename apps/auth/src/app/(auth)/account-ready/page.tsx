import { getTranslations } from '@/lib/i18n/server';
import { MessageScreen } from '@/components/auth/message-screen';

export default async function AccountReadyPage() {
  const t = await getTranslations();
  return (
    <MessageScreen
      action={t('Sign In')}
      description={
        <>
          {t(
            'Your email address has been verified successfully. You can now sign in to Huzstudio.',
          )}
        </>
      }
      href="/signin"
      icon="/brand/auth-check.svg"
      title={t('Your account is ready')}
    />
  );
}
