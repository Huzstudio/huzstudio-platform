'use client';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { Feedback } from '@/components/feedback';
import { Choice } from '@/components/choice';
import { ConfirmAction } from '@/components/confirm-action';
import { useResource } from '@/lib/api/use-resource';
import { pageSchema } from '@/lib/contracts/admin';
import { organizationSchema } from '@/lib/contracts/platform';
import { objectSchema, obj, text } from './support-contracts';
import { useSupport } from './use-support';
import { read } from '@/lib/api/client';
const schema = pageSchema(organizationSchema);
export function SupportCreate() {
  const router = useRouter(),
    [org, setOrg] = useState(''),
    [history, setHistory] = useState<string[]>([]);
  const cursor = history.at(-1);
  const state = useResource(
    'admin/v1/organizations?' +
      new URLSearchParams({ pageSize: '25', ...(cursor ? { cursor } : {}) }),
    schema,
  );
  const support = useSupport(org, () => {});
  return (
    <div className="space-y-5">
      <PageHeading
        title="Dine işletmesi oluştur"
        description="İşletme bir müşteri organizasyonuna bağlı oluşturulur. Sahipleri ve Dine erişimi organizasyon ekranından yönetilir."
      />
      <LinkButton href="/organizations/new">Önce yeni müşteri organizasyonu oluştur</LinkButton>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <Choice
            label="Müşteri organizasyonu"
            value={org}
            onChange={setOrg}
            options={[
              { value: '', label: 'Organizasyon seçin' },
              ...state.data.items
                .filter((x) => !x.disabled)
                .map((x) => ({ value: x.id, label: x.name })),
            ]}
          />
          <div className="flex gap-3">
            <Button
              disabled={!history.length}
              onClick={() => {
                setHistory((h) => h.slice(0, -1));
                setOrg('');
              }}
            >
              Önceki
            </Button>
            <Button
              disabled={!state.data.nextCursor}
              onClick={() => {
                setHistory((h) => [...h, state.data!.nextCursor!]);
                setOrg('');
              }}
            >
              Sonraki
            </Button>
          </div>
        </>
      )}
      <Input
        label="İşlem gerekçesi"
        value={support.reason}
        onChange={(e) => support.setReason(e.target.value)}
        maxLength={500}
      />
      <Feedback>{support.error}</Feedback>
      <ConfirmAction
        label="İşletmeyi oluştur"
        title="Müşteri organizasyonunda Dine işletmesi oluştur"
        description="İşletme taslağı oluşturulur. Mevcut işletme varsa korunur. Dine ürün erişimini Ekip ve erişim sekmesinden kontrol edin."
        disabled={!org || support.busy}
        onConfirm={async () => {
          const ok = await support.save('/workspace', 'POST', {});
          if (ok) {
            const workspace = await read(support.path + '/workspace', objectSchema);
            router.push('/dine/businesses/' + text(obj(workspace.restaurant).id));
          }
          return ok;
        }}
      />
    </div>
  );
}
