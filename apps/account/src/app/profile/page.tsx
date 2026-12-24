import { getTranslations } from '@/lib/i18n/server';
import { requireAccountSession } from '@/lib/auth/session';
import { accountRequest, profileSnapshot } from '@/lib/account/backend';
import { MarketingConsentEditor } from '@/components/account/marketing-consent-editor';
import { PageHeading } from '@/components/account/page-heading';
import { ProfileEditor } from '@/components/account/profile-editor';
export default async function ProfilePage() {
  const t = await getTranslations();
  const session = await requireAccountSession();
  const [snapshot, preferences] = await Promise.all([
    profileSnapshot(session.accessToken),
    accountRequest(session.accessToken, 'mail/preferences').catch(() => null),
  ]);
  const consent = preferences?.ok
    ? ((await preferences.json()) as { marketingOptIn?: boolean })
    : null;
  return (
    <>
      <PageHeading title={t('Hesap ve profil ayarları')} />
      <ProfileEditor initial={snapshot} />
      {consent && <MarketingConsentEditor initial={consent.marketingOptIn === true} />}
    </>
  );
}
