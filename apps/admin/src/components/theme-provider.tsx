'use client';
import { createContext, useContext, useEffect, useState } from 'react';
import {
  resolvedTheme,
  THEME_COOKIE,
  THEME_MAX_AGE,
  themePreference,
  type ThemePreference,
} from '@/lib/theme/preference';
const ThemeContext = createContext<{
  preference: ThemePreference;
  selectTheme: (value: string) => void;
} | null>(null);
export function useTheme() {
  const theme = useContext(ThemeContext);
  if (!theme) throw new Error('ThemeProvider required');
  return theme;
}
export function ThemeProvider({
  initialPreference,
  children,
}: {
  initialPreference: ThemePreference;
  children: React.ReactNode;
}) {
  const [preference, setPreference] = useState(initialPreference);
  useEffect(() => {
    const media = window.matchMedia('(prefers-color-scheme: dark)');
    const apply = () => {
      document.documentElement.dataset.mode = resolvedTheme(preference, media.matches);
      document.documentElement.dataset.themePreference = preference;
    };
    apply();
    media.addEventListener('change', apply);
    return () => media.removeEventListener('change', apply);
  }, [preference]);
  function selectTheme(value: string) {
    const selected = themePreference(value);
    document.documentElement.dataset.mode = resolvedTheme(
      selected,
      window.matchMedia('(prefers-color-scheme: dark)').matches,
    );
    document.documentElement.dataset.themePreference = selected;
    document.cookie = `${THEME_COOKIE}=${selected}; Path=/; Max-Age=${THEME_MAX_AGE}; SameSite=Strict${location.protocol === 'https:' ? '; Secure' : ''}`;
    setPreference(selected);
  }
  return (
    <ThemeContext.Provider value={{ preference, selectTheme }}>{children}</ThemeContext.Provider>
  );
}
