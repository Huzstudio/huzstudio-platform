import { getTranslations } from '@/lib/i18n/server';
import { AuthForm, SubmitButton } from '@/components/auth/auth-form';
import { cookies } from 'next/headers';
import { redirect } from 'next/navigation';
import { readSession } from '@/lib/server/session';
import { FormFields } from '@/components/auth/form-fields';
import { HeaderContent } from '@/components/auth/header-content';
import { InputGroup } from '@/components/auth/input-group';
import { SocialOptions } from '@/components/auth/social-options';
import { TextLinkPrompt } from '@/components/auth/text-link-prompt';

export default async function SignInPage() {
  const t = await getTranslations();
  const session = await readSession((await cookies()).toString());
  if (session.status === 'authenticated') redirect('/signed-in');
  return (
    <AuthForm mode="login">
      <HeaderContent
        description={t('Manage your contacts, all in one place.')}
        title={t('Welcome to Huzstudio')}
      />
      <FormFields>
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
            autoComplete: 'current-password',
            id: 'password',
            name: 'password',
            placeholder: t('Enter your password'),
            type: 'password',
            minLength: 1,
            maxLength: 128,
          }}
          label={t('Password')}
          inputLinkProps={{ children: t('Forgot password?'), href: '/forgot-password' }}
        />
      </FormFields>
      <SubmitButton>{t('Sign In')}</SubmitButton>
      <SocialOptions mode="signin" />
      <TextLinkPrompt
        href="/register"
        linkText={t('Create account')}
        text={t("Don't have an account?")}
      />
    </AuthForm>
  );
}
