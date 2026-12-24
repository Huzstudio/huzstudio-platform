import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

export default async function RecoveryCodePage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="recovery">
      <HeaderContent
        description={t(
          'Enter one of your recovery codes to securely access your Huzstudio account.',
        )}
        title={t('Use a recovery code')}
      />
      <FormFields>
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'one-time-code',
            id: 'recovery-code',
            name: 'recoveryCode',
            placeholder: 'XXXX-XXXX-XXXX',
            maxLength: 32,
          }}
          label={t('Recovery Code')}
        />
      </FormFields>
      <SubmitButton>{t('Verify and Sign In')}</SubmitButton>
      <TextLinkPrompt
        href="/two-factor"
        linkText={t('Use authentication code')}
        orientation="vertical"
        text={t('Have access to your authenticator?')}
      />
    </AuthForm>
  );
}
