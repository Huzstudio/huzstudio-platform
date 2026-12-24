import 'server-only';
import { cache } from 'react';
import { cookies, headers } from 'next/headers';
import { resolveLocale, translator } from '@huzstudio/i18n';
import { backendRequest, configuration } from '@/lib/server/backend';
import { cookieNames } from '@/lib/server/proxy-policy';
import messages from './messages.json';
export const getLocale = cache(async () => {
  const request = await headers();
  const store = await cookies();
  const cookie = store.toString();
  let preference: unknown;
  if (store.has(cookieNames(configuration().local)[0])) {
    const response = await backendRequest('preferences/language', cookie);
    if (response.ok) preference = (await response.json()).language;
    else if (response.status !== 401) throw new Error('Language preference unavailable');
  }
  return resolveLocale(preference, request.get('cf-ipcountry'), request.get('accept-language'));
});
export async function getTranslations() {
  return translator(await getLocale(), messages);
}
