import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

export default async function ResendVerificationEmailPage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="resend">
      <HeaderContent
        description={t('Enter your email address to receive a new verification link.')}
        title={t('Resend verification email')}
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
      <SubmitButton>{t('Resend verification email')}</SubmitButton>
      <TextLinkPrompt href="/signin" linkText={t('Sign In')} text={t('Back to')} />
    </AuthForm>
  );
}
