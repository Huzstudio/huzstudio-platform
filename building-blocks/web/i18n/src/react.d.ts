import type { ReactNode } from 'react';
import type { Locale, Messages, Translator } from './index.js';
export function LocaleProvider(props: {
  locale: Locale;
  messages: Messages;
  children: ReactNode;
}): ReactNode;
export function useTranslations(): Translator;
export function useLocale(): Locale;
