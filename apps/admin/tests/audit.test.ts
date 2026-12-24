import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  auditApiQuery,
  auditPageQuery,
  hasAuditFilter,
  readAuditFilter,
} from '../src/features/administration/audit-filter';
import {
  auditActorHref,
  auditOutcome,
  auditTargetHref,
} from '../src/features/administration/audit-labels';
test('audit page query keeps only valid, non-empty filters', () => {
  const filter = readAuditFilter(
    new URLSearchParams('event=role_created&actorId=+&from=2026-10-01&to=not-a-date&extra=1'),
  );
  assert.equal(auditPageQuery(filter).toString(), 'event=role_created&from=2026-10-01');
  assert.equal(hasAuditFilter(filter), true);
  assert.equal(hasAuditFilter(readAuditFilter(new URLSearchParams())), false);
});
test('audit API query turns local days into an inclusive start and exclusive end', () => {
  const filter = readAuditFilter(new URLSearchParams('from=2026-10-01&to=2026-10-03'));
  const query = auditApiQuery(filter, 'next-page');
  assert.equal(query.get('from'), new Date(2026, 9, 1).toISOString());
  assert.equal(query.get('to'), new Date(2026, 9, 4).toISOString());
  assert.equal(query.get('pageSize'), '25');
  assert.equal(query.get('cursor'), 'next-page');
});
test('audit links require the permission of the page they open', () => {
  assert.equal(auditTargetHref('role', 'abc', ['administration.roles.read']), '/roles/abc');
  assert.equal(auditTargetHref('role', 'abc', []), null);
  assert.equal(auditTargetHref('session', 'abc', ['administration.roles.read']), null);
  assert.equal(auditTargetHref('public_user', null, ['platform.users.read']), null);
  assert.equal(auditTargetHref('location', 'a/b', ['platform.locations.read']), '/locations/a%2Fb');
  assert.equal(auditActorHref('x', ['administration.administrators.read']), '/administrators/x');
  assert.equal(auditActorHref(null, ['administration.administrators.read']), null);
});
test('unknown audit outcomes are not shown as success', () => {
  assert.equal(auditOutcome('success').tone, 'success');
  assert.deepEqual(auditOutcome('something_new'), {
    value: 'something_new',
    label: 'something_new',
    tone: 'warning',
  });
});
