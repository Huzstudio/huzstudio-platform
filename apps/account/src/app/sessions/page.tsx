import { getTranslations } from '@/lib/i18n/server';
import { requireAccountSession } from '@/lib/auth/session';
import { configuration } from '@/lib/auth/configuration';
import { accountRequest } from '@/lib/account/backend';
import { PageHeading } from '@/components/account/page-heading';
import { LifecycleEditor } from '@/components/account/lifecycle-editor';
import { SessionsEditor } from '@/components/account/sessions-editor';
export default async function SessionsPage() {
  const t = await getTranslations();
  const session = await requireAccountSession();
  const response = await accountRequest(session.accessToken, 'sessions');
  if (!response.ok)
    throw new Error(t('Oturum bilgileri alınamadı. Yeniden giriş yapıp tekrar deneyin.'));
  return (
    <>
      <PageHeading
        title={t('Oturumlar ve hesap işlemleri')}
        description={t('Hesabınıza ait etkin oturumları buradan yönetin.')}
      />
      <SessionsEditor
        initial={await response.json()}
        signInUrl={configuration().auth + '/signin'}
      />
      <LifecycleEditor signInUrl={configuration().auth + '/signin'} />
    </>
  );
}
