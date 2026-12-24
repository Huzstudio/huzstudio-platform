import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { translator, resolveLocale } from '@huzstudio/i18n';
const messages = JSON.parse(
  await readFile(new URL('../src/lib/i18n/messages.json', import.meta.url), 'utf8'),
);
test('application dictionaries have all three languages and preserve interpolation parameters', () => {
  for (const [source, values] of Object.entries(messages)) {
    assert.ok(values.tr?.trim(), source);
    assert.ok(values.en?.trim(), source);
    assert.ok(values.ru?.trim(), source);
    const parameters = (value) => [...value.matchAll(/\{(\w+)\}/g)].map((match) => match[1]).sort();
    assert.deepEqual(parameters(values.tr), parameters(values.en), source);
    assert.deepEqual(parameters(values.ru), parameters(values.en), source);
  }
});
test('account language choice is translated and preserves named values', () => {
  const t = translator(resolveLocale('en', 'TR', 'tr'), messages);
  assert.equal(t('Uygulama dili'), 'Application language');
  assert.equal(
    t('Etkin. Kalan kurtarma kodu: {count}.', { count: 7 }),
    'Enabled. Remaining recovery codes: 7.',
  );
});

test('Russian account preference overrides country and translates application copy', () => {
  const t = translator(resolveLocale('ru', 'TR', 'en'), messages);
  assert.match(t('Uygulama dili'), /[А-Яа-яЁё]/);
});
