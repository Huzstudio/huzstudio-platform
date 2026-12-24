import 'server-only';
import { cache } from 'react';
import { headers } from 'next/headers';
import { resolveLocale, translator, type LanguagePreference } from '@huzstudio/i18n';
import { requireAccountSession } from '@/lib/auth/session';
import { accountRequest } from '@/lib/account/backend';
import messages from './messages.json';
export const getLanguagePreference = cache(async (): Promise<LanguagePreference> => {
  const session = await requireAccountSession();
  const response = await accountRequest(session.accessToken, 'preferences/language');
  if (!response.ok) throw new Error('Language preference unavailable');
  const value = await response.json();
  if (!['auto', 'tr', 'en', 'ru'].includes(value.language))
    throw new Error('Invalid language preference');
  return value.language;
});
export const getLocale = cache(async () => {
  const preference = await getLanguagePreference();
  const request = await headers();
  return resolveLocale(preference, request.get('cf-ipcountry'), request.get('accept-language'));
});
export async function getTranslations() {
  return translator(await getLocale(), messages);
}
