'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { Badge } from '@cloudflare/kumo/components/badge';
import { Choice } from '@/components/choice';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { Feedback } from '@/components/feedback';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import {
  mailMessageSchema,
  mailPurposes,
  mailStatuses,
  type MailMessage,
} from '@/lib/contracts/mail';
import { MailMessageDetail } from './mail-message-detail';
const schema = pageSchema(mailMessageSchema);
export function MailMessages({ mode }: { mode: string }) {
  const initial = mode === 'queue' ? 'queued' : mode === 'failures' ? 'failed' : '';
  const [filters, setFilters] = useState({
    status: initial,
    purpose: mode === 'automatic' ? 'confirmation' : '',
    search: '',
  });
  const [status, setStatus] = useState(initial || 'all');
  const [purpose, setPurpose] = useState(filters.purpose || 'all');
  const [search, setSearch] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const [selected, setSelected] = useState<MailMessage | null>(null);
  const [notice, setNotice] = useState('');
  const query = new URLSearchParams({ pageSize: '25', ...filters });
  if (history.at(-1)) query.set('cursor', history.at(-1)!);
  const state = useResource('admin/v1/mail/messages?' + query, schema);
  const purposes = Object.entries(mailPurposes).filter(
    ([value]) => mode !== 'automatic' || value !== 'manual',
  );
  return (
    <>
      <form
        className="mb-4 flex flex-wrap items-end gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          setHistory([]);
          setFilters({
            status: status === 'all' ? '' : status,
            purpose: purpose === 'all' ? '' : purpose,
            search: search.trim(),
          });
        }}
      >
        <Input
          label="Alıcı e-postası"
          placeholder="E-posta başlangıcına göre ara"
          value={search}
          maxLength={100}
          onChange={(event) => setSearch(event.target.value)}
        />
        <Choice
          label="Durum"
          value={status}
          onChange={setStatus}
          options={[
            { value: 'all', label: 'Tüm durumlar' },
            ...Object.entries(mailStatuses).map(([value, label]) => ({ value, label })),
          ]}
        />
        <Choice
          label="Mail türü"
          value={purpose}
          onChange={setPurpose}
          options={[
            ...(mode === 'automatic' ? [] : [{ value: 'all', label: 'Tüm türler' }]),
            ...purposes.map(([value, label]) => ({ value, label })),
          ]}
        />
        <Button type="submit">Filtrele</Button>
        <Button
          onClick={() => {
            setHistory([]);
            state.reload();
          }}
        >
          Listeyi yenile
        </Button>
      </form>
      <Feedback success>{notice}</Feedback>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(row) => row.id}
            empty="Bu filtrelerle eşleşen mail bulunamadı."
            columns={[
              {
                label: 'Alıcı ve konu',
                render: (row) => (
                  <div className="min-w-56 max-w-72">
                    <p className="break-all font-medium">{row.recipient}</p>
                    <p className="mt-1 break-words text-kumo-subtle">{row.subject}</p>
                  </div>
                ),
              },
              { label: 'Tür', render: (row) => mailPurposes[row.purpose] ?? row.purpose },
              {
                label: 'Durum',
                render: (row) => (
                  <Badge
                    variant={
                      row.status === 'failed'
                        ? 'destructive'
                        : row.status === 'accepted'
                          ? 'success'
                          : 'secondary'
                    }
                  >
                    {mailStatuses[row.status] ?? row.status}
                  </Badge>
                ),
              },
              {
                label: 'Oluşturulma',
                render: (row) => (
                  <span className="whitespace-nowrap">
                    {new Date(row.createdAt).toLocaleString('tr-TR')}
                  </span>
                ),
              },
              { label: 'Deneme', render: (row) => row.attempts },
              {
                label: 'İşlem',
                render: (row) => <Button onClick={() => setSelected(row)}>Ayrıntılar</Button>,
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((values) => values.slice(0, -1))}
            next={
              state.data.nextCursor
                ? () => setHistory((values) => [...values, state.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
      <MailMessageDetail
        message={selected}
        onClose={() => setSelected(null)}
        onChanged={() => {
          setNotice('Mail kuyruğu güncellendi.');
          setSelected(null);
          state.reload();
        }}
      />
    </>
  );
}
