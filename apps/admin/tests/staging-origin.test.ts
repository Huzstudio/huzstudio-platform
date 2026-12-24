import { strict as assert } from 'node:assert';
import { test } from 'node:test';
import { stagingOrigin } from './support/staging-origin';

test('external staging is opt-in and accepts only explicit loopback origins', () => {
  assert.equal(stagingOrigin(undefined), undefined);
  assert.equal(stagingOrigin('http://127.0.0.1:43101/'), 'http://127.0.0.1:43101');
  assert.equal(stagingOrigin('http://localhost:43101'), 'http://localhost:43101');
  assert.equal(stagingOrigin('http://[::1]:43101'), 'http://[::1]:43101');
  for (const value of [
    '',
    'https://admin.huzstudio.com',
    'http://remote.example:43101',
    'http://127.0.0.1',
    'http://user:password@127.0.0.1:43101',
    'http://127.0.0.1:43101/login',
    'http://127.0.0.1:43101?token=test',
    'http://127.0.0.1:43101#test',
    'file:///tmp/staging',
  ])
    assert.throws(() => stagingOrigin(value));
});
