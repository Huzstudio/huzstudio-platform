'use client';
import { useState } from 'react';
import Link from 'next/link';
import { usePathname, useRouter, useSearchParams } from 'next/navigation';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { CursorPager } from '@/components/cursor-pager';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema, auditSchema } from '@/lib/contracts/admin';
import { AuditFilters } from './audit-filters';
import { AuditFilterButton } from './audit-filter-button';
import {
  auditApiQuery,
  auditPageQuery,
  hasAuditFilter,
  readAuditFilter,
  type AuditFilter,
} from './audit-filter';
import { auditActorHref, auditOutcome, auditTargetHref, auditTargetLabel } from './audit-labels';
const schema = pageSchema(auditSchema);
export function Audit() {
  const session = useSession();
  const router = useRouter();
  const pathname = usePathname();
  const filter = readAuditFilter(useSearchParams());
  const filterKey = auditPageQuery(filter).toString();
  // Cursors belong to one filter; a changed filter starts again from the newest page.
  const [paging, setPaging] = useState({ key: filterKey, history: [] as string[] });
  const history = paging.key === filterKey ? paging.history : [];
  const state = useResource(
    'admin/v1/audit-events?' + auditApiQuery(filter, history.at(-1)),
    schema,
  );
  const apply = (next: AuditFilter) => {
    const query = auditPageQuery(next).toString();
    router.push(query ? pathname + '?' + query : pathname, { scroll: false });
  };
  const narrow = (values: Partial<AuditFilter>) => apply({ ...filter, ...values });
  return (
    <>
      <PageHeading
        title="Denetim kayıtları"
        description="Yönetim işlemlerinin aktörünü, hedefini ve sonucunu inceleyin. En yeni kayıtlar önce gelir; kayıtlar 90 gün saklanır."
      />
      <AuditFilters key={filterKey} filter={filter} onApply={apply} />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            empty={
              hasAuditFilter(filter)
                ? 'Filtrelerle eşleşen denetim kaydı bulunamadı.'
                : 'Henüz denetim kaydı bulunmuyor.'
            }
            columns={[
              {
                label: 'Zaman',
                render: (row) => (
                  <span className="whitespace-nowrap">
                    {new Date(row.occurredAt).toLocaleString('tr-TR')}
                  </span>
                ),
              },
              {
                label: 'İşlem',
                render: (row) => (
                  <div className="flex items-center gap-1">
                    <span className="font-mono text-xs">{row.event}</span>
                    {filter.event !== row.event && (
                      <AuditFilterButton
                        label={'Yalnız ' + row.event + ' işlemlerini göster'}
                        onClick={() => narrow({ event: row.event })}
                      />
                    )}
                  </div>
                ),
              },
              {
                label: 'Aktör',
                render: (row) => {
                  const href = auditActorHref(row.actorId, session.permissions);
                  const label = row.actorId ?? 'Operatör';
                  return (
                    <div className="flex items-center gap-1">
                      {href ? (
                        <Link
                          href={href}
                          className="block max-w-40 truncate font-mono text-xs text-kumo-link"
                          title={label}
                        >
                          {label}
                        </Link>
                      ) : (
                        <span className="block max-w-40 truncate font-mono text-xs" title={label}>
                          {label}
                        </span>
                      )}
                      {row.actorId && filter.actorId !== row.actorId && (
                        <AuditFilterButton
                          label="Bu aktörün kayıtlarını göster"
                          onClick={() => narrow({ actorId: row.actorId! })}
                        />
                      )}
                    </div>
                  );
                },
              },
              {
                label: 'Hedef',
                render: (row) => {
                  const href = auditTargetHref(row.targetType, row.targetId, session.permissions);
                  const sameTarget =
                    filter.targetType === row.targetType &&
                    filter.targetId === (row.targetId ?? '');
                  return (
                    <div className="flex items-start gap-1">
                      <div>
                        <p>{auditTargetLabel(row.targetType)}</p>
                        {href ? (
                          <Link
                            href={href}
                            className="mt-1 block max-w-40 truncate font-mono text-xs text-kumo-link"
                            title={row.targetId ?? ''}
                          >
                            {row.targetId}
                          </Link>
                        ) : (
                          <p
                            className="mt-1 max-w-40 truncate font-mono text-xs text-kumo-subtle"
                            title={row.targetId ?? ''}
                          >
                            {row.targetId ?? '—'}
                          </p>
                        )}
                      </div>
                      {!sameTarget && (
                        <AuditFilterButton
                          label="Bu hedefin kayıtlarını göster"
                          onClick={() =>
                            narrow({ targetType: row.targetType, targetId: row.targetId ?? '' })
                          }
                        />
                      )}
                    </div>
                  );
                },
              },
              {
                label: 'Sonuç',
                render: (row) => {
                  const outcome = auditOutcome(row.outcome);
                  return <Badge variant={outcome.tone}>{outcome.label}</Badge>;
                },
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setPaging({ key: filterKey, history: history.slice(0, -1) })}
            next={
              state.data.nextCursor
                ? () =>
                    setPaging({ key: filterKey, history: [...history, state.data!.nextCursor!] })
                : undefined
            }
          />
        </>
      )}
    </>
  );
}
