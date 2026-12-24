import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton, ChallengeFields } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';

export default async function VerifyEmailPage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="verify">
      <HeaderContent
        description={t(
          'Open the verification link in your email, then enter your password to complete verification.',
        )}
        title={t('Verify your email address')}
      />
      <FormFields>
        <ChallengeFields />
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'current-password',
            id: 'password',
            name: 'password',
            placeholder: t('Enter your password'),
            type: 'password',
            minLength: 15,
            maxLength: 128,
          }}
          label={t('Password')}
        />
      </FormFields>
      <SubmitButton>{t('Verify Email')}</SubmitButton>
    </AuthForm>
  );
}
