export const auditFilterKeys = [
  'actorId',
  'event',
  'targetType',
  'targetId',
  'outcome',
  'from',
  'to',
] as const;
export type AuditFilter = Record<(typeof auditFilterKeys)[number], string>;

const datePattern = /^\d{4}-\d{2}-\d{2}$/;

export function readAuditFilter(params: { get(name: string): string | null }): AuditFilter {
  const filter = Object.fromEntries(
    auditFilterKeys.map((key) => [key, (params.get(key) ?? '').trim()]),
  ) as AuditFilter;
  for (const key of ['from', 'to'] as const) {
    if (!datePattern.test(filter[key])) filter[key] = '';
  }
  return filter;
}

// Page URL keeps the operator's local calendar days; only non-empty values are kept.
export function auditPageQuery(filter: AuditFilter) {
  return new URLSearchParams(
    auditFilterKeys.flatMap((key) => (filter[key] ? [[key, filter[key]]] : [])),
  );
}

// The API takes an inclusive start instant and an exclusive end instant; the end day is included.
export function auditApiQuery(filter: AuditFilter, cursor?: string) {
  const query = auditPageQuery(filter);
  query.delete('from');
  query.delete('to');
  if (filter.from) query.set('from', localDayStart(filter.from, 0));
  if (filter.to) query.set('to', localDayStart(filter.to, 1));
  query.set('pageSize', '25');
  if (cursor) query.set('cursor', cursor);
  return query;
}

export function hasAuditFilter(filter: AuditFilter) {
  return auditFilterKeys.some((key) => filter[key] !== '');
}

function localDayStart(day: string, offset: number) {
  const [year, month, date] = day.split('-').map(Number);
  return new Date(year, month - 1, date + offset).toISOString();
}
