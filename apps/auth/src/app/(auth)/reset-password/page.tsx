import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton, ChallengeFields } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { Link } from '@/components/auth/link';

export default async function ResetPasswordPage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="reset">
      <HeaderContent
        description={t('Create a new password to secure your Huzstudio account.')}
        title={t('Set a new password')}
      />
      <FormFields>
        <ChallengeFields />
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'new-password',
            id: 'new-password',
            name: 'newPassword',
            placeholder: t('Enter your new password'),
            type: 'password',
            minLength: 15,
            maxLength: 128,
          }}
          label={t('New Password')}
        />
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'new-password',
            id: 'confirm-new-password',
            name: 'confirmNewPassword',
            placeholder: t('Re-enter your new password'),
            type: 'password',
            minLength: 15,
            maxLength: 128,
          }}
          label={t('Confirm New Password')}
        />
      </FormFields>
      <SubmitButton>{t('Reset Password')}</SubmitButton>
      <Link href="/forgot-password" className="text-center">
        {t('Request a New Reset Link')}
      </Link>
    </AuthForm>
  );
}
