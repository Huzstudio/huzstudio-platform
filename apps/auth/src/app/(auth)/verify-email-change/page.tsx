import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, ChallengeFields, SubmitButton } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';

export default async function VerifyEmailChangePage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="email-change">
      <HeaderContent
        title={t('Confirm your email')}
        description={t('Confirm your new email address, then sign in again.')}
      />
      <FormFields>
        <ChallengeFields />
      </FormFields>
      <SubmitButton>{t('Confirm Email')}</SubmitButton>
    </AuthForm>
  );
}
