export type Locale = 'tr' | 'en' | 'ru';
export type LanguagePreference = Locale | 'auto';
export type Messages = Record<string, Record<Locale, string>>;
export type Translator = (source: string, values?: Record<string, string | number>) => string;
export const locales: readonly Locale[];
export const defaultLocale: Locale;
export function isLocale(value: unknown): value is Locale;
export function preferredLocale<T extends string>(
  supported: readonly T[],
  fallback: T,
  acceptLanguage: string | null,
): T;
export function browserLocale(acceptLanguage: string | null): Locale;
export function resolveLocale(
  preference: unknown,
  country: unknown,
  acceptLanguage: string | null,
): Locale;
export function translator(locale: Locale, messages: Messages): Translator;
