import test from 'node:test';
import assert from 'node:assert/strict';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { describe, valid } from '../src/features/studio/fields';

test('Studio proxy permits only supported languages and verbs', () => {
  for (const language of ['tr', 'en', 'ru']) {
    const path = 'admin/v1/studio/' + language;
    assert.ok(allowedEndpoint('GET', path));
    assert.ok(allowedEndpoint('PUT', path));
    assert.ok(!allowedEndpoint('POST', path));
  }
  assert.ok(!allowedEndpoint('GET', 'admin/v1/studio/de'));
  assert.ok(!allowedEndpoint('PUT', 'admin/v1/studio/published/tr'));
});
test('Studio validates edits, removal and original local assets', () => {
  assert.ok(valid('images./a.png', '/a.png', '/a.png'));
  assert.ok(!valid('images./a.png', 'http://example.com', '/a.png'));
  assert.ok(!valid('site.email', 'test@example.org?cc=other', ''));
  const post = 'extra.blog.1234567890123';
  assert.ok(valid(post, '["Başlık","Metin","https://example.org/cover"]', ''));
  assert.ok(!valid(post, '["Başlık","",""]', ''));
  assert.ok(!valid(post, '["Başlık","Metin","file:///example"]', ''));
  assert.ok(valid(post, '', ''));
  assert.equal(describe(post).group, 'Ek yazılar');
  assert.equal(describe('notes.1.1').group, 'Blog · NetMetric');
});
test('Studio inbox is read-only through the admin proxy', () => {
  assert.ok(allowedEndpoint('GET', 'admin/v1/studio/messages'));
  for (const verb of ['POST', 'PUT', 'DELETE', 'PATCH']) {
    assert.ok(!allowedEndpoint(verb, 'admin/v1/studio/messages'));
  }
  assert.ok(!allowedEndpoint('POST', 'admin/v1/studio/contact'));
});
