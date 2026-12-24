import { getTranslations } from '@/lib/i18n/server';
import { requireAccountSession } from '@/lib/auth/session';
import { configuration } from '@/lib/auth/configuration';
import { SignOutButton } from '@/components/account/sign-out-button';
import { PageHeading } from '@/components/account/page-heading';
import { SettingsRow } from '@/components/account/settings-row';
export default async function Home() {
  const t = await getTranslations();
  await requireAccountSession();
  return (
    <>
      <PageHeading title={t('Hesap ayarları')} back={false} />
      <div className="-mx-5 flex flex-col gap-3 sm:mx-0">
        <SettingsRow
          href="/profile"
          icon="profile"
          title={t('Hesap ve profil')}
          description={t('Profil fotoğrafınızı ve kişisel bilgilerinizi yönetin.')}
        />
        <SettingsRow
          href="/security"
          icon="lock"
          color="text-fuchsia-600"
          title={t('Şifre ve güvenlik')}
          description={t(
            'E-posta adresinizi ve şifrenizi güncelleyin, hesabınıza erişimi koruyun.',
          )}
        />
        <SettingsRow
          href="/sessions"
          icon="sessions"
          title={t('Oturumlar ve hesap işlemleri')}
          description={t(
            'Etkin oturumlarınızı görüntüleyin, erişimleri sonlandırın ve çıkış yapın.',
          )}
        />
        <SettingsRow
          href="/language"
          icon="language"
          title={t('Uygulama dili')}
          description={t('Auth, Account ve Dine uygulamalarında kullanılacak dili seçin.')}
        />
        <SignOutButton signInUrl={configuration().auth + '/signin'} />
      </div>
    </>
  );
}
