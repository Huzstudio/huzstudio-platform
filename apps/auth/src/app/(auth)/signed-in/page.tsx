import { getTranslations } from '@/lib/i18n/server';
import { cookies } from 'next/headers';
import { redirect } from 'next/navigation';
import { readSession } from '@/lib/server/session';
import { MessageScreen } from '@/components/auth/message-screen';

export default async function SignedInPage() {
  const t = await getTranslations();
  const session = await readSession((await cookies()).toString());
  if (session.status === 'anonymous') redirect('/signin');
  if (session.status === 'unavailable')
    return (
      <MessageScreen
        icon="/brand/auth-expired.svg"
        title={t('Service unavailable')}
        description={t("We couldn't verify your session. Please try again.")}
        action={t('Try again')}
        href="/signed-in"
      />
    );
  redirect('/authorize');
}
