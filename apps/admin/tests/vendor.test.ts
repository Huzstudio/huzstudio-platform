import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { createHash } from 'node:crypto';

test('Shared frontend package matches reviewed source manifest and npm lock integrity', () => {
  const manifest = JSON.parse(readFileSync('vendor/manifest.json', 'utf8'));
  assert.equal(manifest.sourceRepository, 'https://github.com/berkayhuz/huzstudio-building-blocks');
  assert.match(manifest.sourceCommit, /^[a-f0-9]{40}$/);
  assert.deepEqual(readdirSync('vendor/npm').sort(), Object.keys(manifest.packages).sort());
  const lock = JSON.parse(readFileSync('package-lock.json', 'utf8'));
  for (const [file, expected] of Object.entries(manifest.packages)) {
    const hash = createHash('sha512')
      .update(readFileSync('vendor/npm/' + file))
      .digest();
    assert.equal(hash.toString('hex'), expected);
    assert.equal(
      lock.packages['node_modules/@huzstudio/turnstile-react'].integrity,
      'sha512-' + hash.toString('base64'),
    );
  }
});
