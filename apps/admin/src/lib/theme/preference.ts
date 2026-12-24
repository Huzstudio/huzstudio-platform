export const THEME_COOKIE = 'huzstudio-admin-theme';
export const THEME_MAX_AGE = 60 * 60 * 24 * 365;
export type ThemePreference = 'light' | 'dark' | 'system';
export function themePreference(value: unknown): ThemePreference {
  return value === 'light' || value === 'dark' ? value : 'system';
}
export function resolvedTheme(preference: ThemePreference, systemDark: boolean): 'light' | 'dark' {
  return preference === 'system' ? (systemDark ? 'dark' : 'light') : preference;
}
// Fixed code; user input is never interpolated into executable JavaScript.
export const THEME_BOOTSTRAP = `(()=>{const root=document.documentElement;const preference=root.dataset.themePreference;root.dataset.mode=preference==='light'||preference==='dark'?preference:matchMedia('(prefers-color-scheme: dark)').matches?'dark':'light';})();`;
