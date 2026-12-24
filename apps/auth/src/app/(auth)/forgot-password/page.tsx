import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

export default async function ForgotPasswordPage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="forgot">
      <HeaderContent
        description={t('Enter your email address to reset your password.')}
        title={t('Forgot your password?')}
      />
      <FormFields>
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'email',
            id: 'email',
            name: 'email',
            placeholder: 'name@example.com',
            type: 'email',
            maxLength: 254,
          }}
          label={t('Email address')}
        />
      </FormFields>
      <SubmitButton>{t('Send Reset Link')}</SubmitButton>
      <TextLinkPrompt href="/signin" linkText={t('Sign In')} text={t('Back to')} />
    </AuthForm>
  );
}
