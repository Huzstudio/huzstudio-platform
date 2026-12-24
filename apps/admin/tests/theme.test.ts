import { test } from 'node:test';
import assert from 'node:assert/strict';
import { resolvedTheme, themePreference } from '../src/lib/theme/preference';
import { filteredCookies } from '../src/lib/server/proxy-policy';
test('Untrusted theme cookie values fall back to system', () => {
  for (const value of [undefined, null, '', 'LIGHT', 'invalid', '<script>', 'system'])
    assert.equal(themePreference(value), 'system');
  assert.equal(themePreference('light'), 'light');
  assert.equal(themePreference('dark'), 'dark');
});
test('Explicit selection wins over operating system appearance', () => {
  assert.equal(resolvedTheme('light', true), 'light');
  assert.equal(resolvedTheme('dark', false), 'dark');
  assert.equal(resolvedTheme('system', true), 'dark');
  assert.equal(resolvedTheme('system', false), 'light');
});
test('Theme preference cookie never reaches the backend BFF', () => {
  assert.equal(
    filteredCookies('huzstudio-admin-theme=dark; Huzstudio.Admin.LocalSession=admin', true),
    'Huzstudio.Admin.LocalSession=admin',
  );
});
