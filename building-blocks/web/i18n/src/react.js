'use client';
import { createContext, createElement, useContext, useMemo } from 'react';
import { translator } from './index.js';
const Context = createContext(null);
export function LocaleProvider({ locale, messages, children }) {
  const value = useMemo(() => ({ locale, t: translator(locale, messages) }), [locale, messages]);
  return createElement(Context.Provider, { value }, children);
}
export function useTranslations() {
  const value = useContext(Context);
  if (!value) throw new Error('LocaleProvider is required');
  return value.t;
}
export function useLocale() {
  const value = useContext(Context);
  if (!value) throw new Error('LocaleProvider is required');
  return value.locale;
}
