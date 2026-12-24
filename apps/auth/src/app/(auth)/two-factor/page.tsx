import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

export default async function TwoFactorPage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="two-factor">
      <HeaderContent
        description={t('Enter the 6-digit code from your authenticator app to securely sign in.')}
        title={t('Two-factor authentication')}
      />
      <FormFields>
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'one-time-code',
            id: 'authentication-code',
            inputMode: 'numeric',
            name: 'authenticationCode',
            placeholder: '000000',
            maxLength: 6,
            pattern: '[0-9]{6}',
          }}
          label={t('Authentication Code')}
        />
      </FormFields>
      <SubmitButton>{t('Verify and Sign In')}</SubmitButton>
      <TextLinkPrompt
        href="/recovery-code"
        linkText={t('Use a recovery code')}
        orientation="vertical"
        text={t('Can’t access your authenticator?')}
      />
    </AuthForm>
  );
}
