'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Badge } from '@cloudflare/kumo/components/badge';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { Choice } from '@/components/choice';
import { readManaged } from '@/lib/api/operational-read';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import { billingSubscriptionSchema } from '@/lib/contracts/billing';
import { useSession } from '@/components/panel-shell';
import { date, period, status } from './format';
const schema = pageSchema(billingSubscriptionSchema);
export function BillingSubscriptions() {
  const session = useSession();
  const [input, setInput] = useState('');
  const [search, setSearch] = useState('');
  const [tier, setTier] = useState('');
  const [interval, setInterval] = useState('');
  const [stateFilter, setStateFilter] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const state = useResource(
    'admin/v1/dine/billing/subscriptions?' +
      new URLSearchParams({
        pageSize: '25',
        search,
        tier,
        period: interval,
        status: stateFilter,
        ...(history.at(-1) ? { cursor: history.at(-1)! } : {}),
      }),
    schema,
    readManaged,
  );
  return (
    <>
      <PageHeading
        title="Abonelikler"
        description="Kullanıcıların işletme bazında Free/Pro erişimi, satın alınan dönem, ödeme durumu ve yenileme tarihleri."
        action={<LinkButton href="/billing/orders">Ödemeler</LinkButton>}
      />
      <p className="mb-5 text-sm text-kumo-subtle">
        Bir kullanıcının işletmeleri farklı planlarda olabilir. Pro sütunu mevcut erişimi, dönem
        sütunu kayıtlı planı gösterir. Bu liste Dine kaydını okur; detaydan Polar durumu ayrıca
        doğrulanabilir.
      </p>
      <form
        className="mb-5 flex flex-wrap items-end gap-3"
        onSubmit={(e) => {
          e.preventDefault();
          setSearch(input.trim());
          setHistory([]);
        }}
      >
        <Input
          label="İşletme adı"
          value={input}
          maxLength={100}
          onChange={(e) => setInput(e.target.value)}
        />
        <Choice
          label="Erişim"
          value={tier}
          onChange={(v) => {
            setTier(v);
            setHistory([]);
          }}
          options={[
            { value: '', label: 'Tümü' },
            { value: 'free', label: 'Free' },
            { value: 'pro', label: 'Pro' },
          ]}
        />
        <Choice
          label="Dönem"
          value={interval}
          onChange={(v) => {
            setInterval(v);
            setHistory([]);
          }}
          options={[
            { value: '', label: 'Tümü' },
            { value: 'free', label: 'Ücretsiz' },
            { value: 'monthly', label: 'Aylık' },
            { value: 'annual', label: 'Yıllık' },
          ]}
        />
        <Choice
          label="Abonelik durumu"
          value={stateFilter}
          onChange={(v) => {
            setStateFilter(v);
            setHistory([]);
          }}
          options={[
            { value: '', label: 'Tümü' },
            { value: 'active', label: 'Etkin' },
            { value: 'inactive', label: 'Etkin değil' },
            { value: 'past_due', label: 'Ödeme gecikti' },
            { value: 'canceled', label: 'İptal edildi' },
          ]}
        />
        <Button type="submit">Ara</Button>
        <Button type="button" onClick={state.reload}>
          Yenile
        </Button>
      </form>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(x) => x.id}
            empty="Bu sayfada eşleşen abonelik yok. Varsa sonraki sayfaya devam edin."
            columns={[
              {
                label: 'İşletme',
                render: (x) => (
                  <LinkButton href={'/billing/subscriptions/' + x.id}>{x.name}</LinkButton>
                ),
              },
              {
                label: 'Sahip kullanıcılar',
                render: (x) =>
                  x.ownersState === 'unavailable' ? (
                    'Sahip bilgisi alınamadı'
                  ) : (
                    <div className="space-y-1">
                      {x.owners.map((owner) => (
                        <div key={owner.id}>
                          {session.permissions.includes('platform.users.profile.read') ? (
                            <LinkButton href={'/users/' + owner.id}>
                              {owner.email ?? owner.id}
                            </LinkButton>
                          ) : (
                            <span>{owner.email ?? owner.id}</span>
                          )}
                          <p className="text-kumo-subtle">
                            {owner.firstName} {owner.lastName}
                          </p>
                        </div>
                      ))}
                      {x.ownersTruncated && <p>İlk 5 sahip gösteriliyor.</p>}
                      {!x.owners.length && 'Sahip kaydı yok'}
                    </div>
                  ),
              },
              {
                label: 'Erişim',
                render: (x) => (
                  <Badge variant={x.tier === 'pro' ? 'primary' : 'secondary'}>
                    {x.tier === 'pro' ? 'Pro' : 'Free'}
                  </Badge>
                ),
              },
              { label: 'Dönem', render: (x) => period(x.period) },
              {
                label: 'Durum',
                render: (x) => status(x.providerStatus === 'none' ? x.status : x.providerStatus),
              },
              { label: 'Başlangıç', render: (x) => date(x.startedAt) },
              { label: 'Dönem sonu', render: (x) => date(x.periodEnd) },
              {
                label: 'Sonraki ödeme',
                render: (x) => (x.cancelAtPeriodEnd ? 'Yenileme kapalı' : date(x.nextBilledAt)),
              },
              {
                label: 'Bekleyen değişiklik',
                render: (x) =>
                  x.pendingCommand
                    ? 'İşlem sonucu kontrol edilmeli'
                    : x.pendingPlan
                      ? period(x.pendingPlan) + ' · ' + date(x.pendingPlanAt)
                      : x.checkoutPending
                        ? 'Ödeme adımı bekliyor'
                        : '—',
              },
            ]}
          />
          <CursorPager
            count={state.data.items.length}
            hasPrevious={history.length > 0}
            previous={() => setHistory((v) => v.slice(0, -1))}
            next={
              state.data.nextCursor
                ? () => setHistory((v) => [...v, state.data!.nextCursor!])
                : undefined
            }
          />
        </>
      )}
    </>
  );
}
