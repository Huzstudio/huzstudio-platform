'use client';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { ConfirmAction } from '@/components/confirm-action';
import { useResource } from '@/lib/api/use-resource';
import { SupportForm } from './support-form';
import { objectsSchema, text, when } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportNotes({ support }: { support: SupportActions }) {
  const state = useResource(support.path + '/support-notes', objectsSchema);
  return (
    <div className="space-y-5">
      <h2 className="text-lg font-semibold">İç destek notları</h2>
      <p className="text-sm text-kumo-subtle">
        Bu notları yalnız yetkili yöneticiler görür. Parola, kart bilgisi veya doğrulama kodu
        yazmayın.
      </p>
      {support.can('content.manage') && (
        <SupportForm
          fields={[{ key: 'text', label: 'Destek notu', type: 'textarea', required: true }]}
          label="Notu ekle"
          disabled={support.busy}
          onSave={async (value) => {
            const ok = await support.save('/support-notes', 'POST', value);
            if (ok) state.reload();
            return ok;
          }}
        />
      )}
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data}
          rowKey={(r) => text(r.id)}
          columns={[
            { label: 'Tarih', render: (r) => when(r.created_at) },
            { label: 'Not', render: (r) => text(r.text) },
            { label: 'Durum', render: (r) => (r.resolved ? 'Çözüldü' : 'Açık') },
            {
              label: 'İşlem',
              render: (r) =>
                support.can('content.manage') && (
                  <ConfirmAction
                    label={r.resolved ? 'Yeniden aç' : 'Çözüldü işaretle'}
                    title="Destek durumunu değiştir"
                    description="İç destek notunun çözüm durumu değiştirilecek."
                    disabled={support.busy}
                    onConfirm={async () => {
                      const ok = await support.save('/support-notes/' + r.id, 'PUT', {
                        version: r.version,
                        resolved: !r.resolved,
                      });
                      if (ok) state.reload();
                      return ok;
                    }}
                  />
                ),
            },
          ]}
        />
      )}
    </div>
  );
}
