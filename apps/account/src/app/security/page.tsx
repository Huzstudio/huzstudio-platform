import { getTranslations } from '@/lib/i18n/server';
import { requireAccountSession } from '@/lib/auth/session';
import { configuration } from '@/lib/auth/configuration';
import { PageHeading } from '@/components/account/page-heading';
import { MfaEditor } from '@/components/account/mfa-editor';
import { EmailEditor } from '@/components/account/email-editor';
import { accountRequest, profileSnapshot } from '@/lib/account/backend';
import { PasswordEditor } from '@/components/account/password-editor';
export default async function SecurityPage() {
  const t = await getTranslations();
  const session = await requireAccountSession();
  const [response, snapshot] = await Promise.all([
    accountRequest(session.accessToken, 'mfa'),
    profileSnapshot(session.accessToken),
  ]);
  if (!response.ok) throw new Error(t('Güvenlik bilgileri alınamadı.'));
  const mfa = await response.json();
  return (
    <>
      <PageHeading
        title={t('Şifre ve güvenlik')}
        description={t(
          'Şifrenizi değiştirdikten sonra tüm oturumlarınız kapatılır. Yeni şifrenizle tekrar giriş yapın.',
        )}
      />
      <PasswordEditor signInUrl={configuration().auth + '/signin'} />
      <MfaEditor initial={mfa} signInUrl={configuration().auth + '/signin'} />
      <div className="max-w-[760px]">
        <EmailEditor email={snapshot.profile.email} />
      </div>
    </>
  );
}
