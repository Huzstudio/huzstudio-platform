'use client';
import { DataState } from '@/components/data-state';
import { useResource } from '@/lib/api/use-resource';
import { SupportForm } from './support-form';
import { businessFields } from './support-definitions';
import { obj, supportWorkspaceSchema } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportWorkspace({ support }: { support: SupportActions }) {
  const state = useResource(support.path + '/workspace', supportWorkspaceSchema);
  if (!state.data || state.error)
    return <DataState loading={state.loading} error={state.error} retry={state.reload} />;
  const data = state.data;
  return (
    <div className="space-y-6">
      <h2 className="text-lg font-semibold">İşletme bilgileri</h2>
      <p className="text-sm text-kumo-subtle">
        İşletme bilgileri kaydedildiğinde müşterinin görünen işletme bilgileri de güncellenir. Logo
        ve kapak için Medya sekmesinden görsel seçebilirsiniz.
      </p>
      <SupportForm
        key={String(data.business_revision)}
        fields={businessFields}
        initial={obj(data.business_information)}
        disabled={support.busy || !support.can('content.manage')}
        onSave={async (business) => {
          const ok = await support.save('/workspace', 'PUT', {
            business_information: business,
            expected_revision: data.business_revision,
          });
          if (ok) state.reload();
          return ok;
        }}
      />
      <h2 className="text-lg font-semibold">Kurulum ve panel dili</h2>
      <SupportForm
        fields={[
          {
            key: 'dine_locale',
            label: 'Panel dili',
            type: 'select',
            choices: ['tr', 'en'],
            default: 'tr',
          },
          {
            key: 'onboarding_completed_steps',
            label: 'Tamamlanan kurulum adımı (0–5)',
            type: 'number',
          },
          { key: 'onboarding_completed', label: 'Kurulum tamamlandı', type: 'boolean' },
        ]}
        initial={data}
        disabled={support.busy || !support.can('content.manage')}
        onSave={async (value) => {
          const ok = await support.save('/workspace', 'PUT', {
            ...value,
            expected_revision: data.business_revision,
          });
          if (ok) state.reload();
          return ok;
        }}
      />
    </div>
  );
}
