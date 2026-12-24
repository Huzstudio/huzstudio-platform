import assert from 'node:assert/strict';
import { test } from 'node:test';
import { resolveLocale, translator } from '../src/index.js';
test('explicit account choice overrides country and browser, auto re-evaluates each request', () => {
  assert.equal(resolveLocale('en', 'TR', 'tr'), 'en');
  assert.equal(resolveLocale('tr', 'US', 'en'), 'tr');
  assert.equal(resolveLocale('auto', 'TR', 'en'), 'tr');
  assert.equal(resolveLocale('auto', 'DE', 'tr'), 'en');
  assert.equal(resolveLocale(undefined, 'tr', 'en'), 'tr');
});
test('missing, unknown and malformed country uses weighted browser languages', () => {
  for (const country of [null, undefined, '', 'XX', 'T1', 'ZZ', 'TR,US', '<TR>']) {
    assert.equal(resolveLocale('auto', country, 'en;q=0.4,tr-TR;q=0.9'), 'tr');
    assert.equal(resolveLocale(null, country, 'de,fr;q=0.9'), 'en');
  }
  assert.equal(resolveLocale('de', null, 'tr;q=0,en;q=1'), 'en');
  assert.equal(resolveLocale(null, null, 'tr;q=NaN,en;q=0.3'), 'en');
});
test('translation interpolates values without translating user content', () => {
  const t = translator('tr', { 'Hello {name}': { tr: 'Merhaba {name}', en: 'Hello {name}', ru: 'Привет {name}' } });
  assert.equal(t('Hello {name}', { name: 'Jane' }), 'Merhaba Jane');
  assert.equal(t('User supplied content'), 'User supplied content');
});

test('Russian supports explicit choice, Russian IP country and weighted browser fallback', () => {
  assert.equal(resolveLocale('ru', 'TR', 'en'), 'ru');
  assert.equal(resolveLocale('tr', 'RU', 'ru'), 'tr');
  assert.equal(resolveLocale('auto', 'RU', 'en'), 'ru');
  assert.equal(resolveLocale('auto', null, 'en;q=0.5,ru-RU;q=0.9'), 'ru');
  assert.equal(resolveLocale('auto', 'XX', 'ru;q=0,en;q=1'), 'en');
  assert.equal(translator('ru', { Hello: { tr: 'Merhaba', en: 'Hello', ru: 'Привет' } })('Hello'), 'Привет');
});
