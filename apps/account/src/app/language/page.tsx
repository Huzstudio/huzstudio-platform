import { getTranslations } from '@/lib/i18n/server';
import { requireAccountSession } from '@/lib/auth/session';
import { getLanguagePreference } from '@/lib/i18n/server';
import { PageHeading } from '@/components/account/page-heading';
import { LanguageEditor } from '@/components/account/language-editor';
export default async function LanguagePage() {
  const t = await getTranslations();
  await requireAccountSession();
  const initial = await getLanguagePreference();
  return (
    <>
      <PageHeading
        title={t('Uygulama dili')}
        description={t('Auth, Account ve Dine uygulamalarında kullanılacak dili seçin.')}
      />
      <LanguageEditor initial={initial} />
    </>
  );
}
