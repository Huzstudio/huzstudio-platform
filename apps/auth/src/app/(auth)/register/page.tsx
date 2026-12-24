import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton } from '@/components/auth/auth-form';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { SocialOptions } from '@/components/auth/social-options';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

export default async function RegisterPage() {
  const t = await getTranslations();
  return (
    <AuthForm mode="register">
      <HeaderContent
        description={t('Get started with Huzstudio.')}
        title={<>{t('Create your account')}</>}
      />
      <FormFields>
        <div className="flex w-full gap-3">
          <InputGroup
            className="min-w-0 flex-1"
            inputProps={{
              id: 'first-name',
              name: 'firstName',
              placeholder: t('First Name'),
              autoComplete: 'given-name',
              required: true,
              maxLength: 100,
            }}
            label={t('First Name')}
          />
          <InputGroup
            className="min-w-0 flex-1"
            inputProps={{
              id: 'last-name',
              name: 'lastName',
              placeholder: t('Last Name'),
              autoComplete: 'family-name',
              required: true,
              maxLength: 100,
            }}
            label={t('Last Name')}
          />
        </div>
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'email',
            id: 'email',
            name: 'email',
            placeholder: t('Email address'),
            type: 'email',
            maxLength: 254,
          }}
          label={t('Email')}
        />
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'new-password',
            id: 'password',
            name: 'password',
            placeholder: t('Enter your password'),
            type: 'password',
            minLength: 15,
            maxLength: 128,
          }}
          label={t('Password')}
        />
        <InputGroup
          inputProps={{
            required: true,
            autoComplete: 'new-password',
            id: 'confirm-password',
            name: 'confirmPassword',
            placeholder: t('Re-enter your password'),
            type: 'password',
            minLength: 15,
            maxLength: 128,
          }}
          label={t('Confirm Password')}
        />
      </FormFields>
      <SubmitButton>{t('Create Account')}</SubmitButton>
      <SocialOptions mode="signup" />
      <TextLinkPrompt href="/signin" linkText={t('Sign In')} text={t('Already have an account?')} />
    </AuthForm>
  );
}
