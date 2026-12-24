'use client';
import { useTranslations } from '@huzstudio/i18n/react';
import { Divider } from '@/components/auth/divider';
import { SocialButton } from '@/components/auth/social-button';

export function SocialOptions({ mode }: { mode: 'signin' | 'signup' }) {
  const t = useTranslations();
  const isSignIn = mode === 'signin';

  return (
    <div className="flex w-full flex-col items-center gap-3">
      <Divider>{isSignIn ? t('or continue with') : t('or sign up with')}</Divider>
      <div className="flex w-full flex-col gap-3">
        <SocialButton
          variant="google"
          disabled
          title={t('Google sign-in is not available yet')}
          aria-label={t('Google sign-in is not available yet')}
        >
          {isSignIn ? t('Continue with Google') : t('Sign up with Google')}
        </SocialButton>
        <SocialButton
          variant="apple"
          disabled
          title={t('Apple sign-in is not available yet')}
          aria-label={t('Apple sign-in is not available yet')}
        >
          {isSignIn ? t('Continue with Apple') : t('Sign up with Apple')}
        </SocialButton>
      </div>
    </div>
  );
}
