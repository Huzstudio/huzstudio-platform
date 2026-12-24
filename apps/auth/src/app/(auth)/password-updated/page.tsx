import { getTranslations } from '@/lib/i18n/server';
import { MessageScreen } from '@/components/auth/message-screen';

export default async function PasswordUpdatedPage() {
  const t = await getTranslations();
  return (
    <MessageScreen
      action={t('Sign In')}
      description={
        <>
          {t(
            'Your password has been reset. You can now sign in to Huzstudio with your new password.',
          )}
        </>
      }
      href="/signin"
      icon="/brand/auth-check.svg"
      title={<>{t('Password updated successfully')}</>}
    />
  );
}
