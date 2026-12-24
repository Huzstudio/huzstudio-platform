'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { ConfirmAction } from '@/components/confirm-action';
import { useResource } from '@/lib/api/use-resource';
import { SupportForm } from './support-form';
import { SupportMenuEditor } from './support-menu-editor';
import { menuFields } from './support-definitions';
import { supportPageSchema, text } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportMenus({ support }: { support: SupportActions }) {
  const [page, setPage] = useState(1),
    [selected, setSelected] = useState(''),
    [creating, setCreating] = useState(false);
  const state = useResource(
    support.path + '/menus?page=' + page + '&pageSize=25',
    supportPageSchema,
  );
  if (selected)
    return (
      <SupportMenuEditor
        key={selected}
        menuId={selected}
        support={support}
        back={() => {
          setSelected('');
          state.reload();
        }}
      />
    );
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap gap-3">
        <h2 className="text-lg font-semibold">Menüler</h2>
        {support.can('content.manage') && (
          <Button onClick={() => setCreating(!creating)}>Yeni menü</Button>
        )}
        <Button variant="secondary" onClick={state.reload}>
          Yenile
        </Button>
      </div>
      {creating && (
        <SupportForm
          fields={menuFields}
          disabled={support.busy}
          label="Menüyü oluştur"
          onSave={async (data) => {
            const ok = await support.save('/menus', 'POST', data);
            if (ok) {
              setCreating(false);
              state.reload();
            }
            return ok;
          }}
        />
      )}
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={state.data.items}
            rowKey={(r) => text(r.id)}
            columns={[
              {
                label: 'Menü',
                render: (r) => (
                  <Button variant="secondary" onClick={() => setSelected(text(r.id))}>
                    {text(r.name)}
                  </Button>
                ),
              },
              { label: 'Para birimi', render: (r) => text(r.currency) },
              {
                label: 'İşlem',
                render: (r) => (
                  <div className="flex gap-2">
                    {support.can('content.manage') && (
                      <>
                        <ConfirmAction
                          label="Kopyala"
                          title="Menüyü kopyala"
                          description="Bu işletmede yeni bir menü oluşturulur. Plan limitleri uygulanır."
                          disabled={support.busy}
                          onConfirm={async () => {
                            const ok = await support.save(
                              '/menus/' + r.id + '/duplicate',
                              'POST',
                              {},
                            );
                            if (ok) state.reload();
                            return ok;
                          }}
                        />
                        {support.can('publication.manage') && (
                          <ConfirmAction
                            label="Sil"
                            title="Menüyü sil"
                            description="Menü ve bağlı kategoriler/ürünler kaldırılır. Önce yedek almanız önerilir."
                            destructive
                            disabled={support.busy}
                            onConfirm={async () => {
                              const ok = await support.save('/menus/' + r.id, 'DELETE', {
                                expected_updated_at: r.updated_at,
                              });
                              if (ok) state.reload();
                              return ok;
                            }}
                          />
                        )}
                      </>
                    )}
                  </div>
                ),
              },
            ]}
          />
          <div className="flex gap-3">
            <Button variant="secondary" disabled={page === 1} onClick={() => setPage((p) => p - 1)}>
              Önceki
            </Button>
            <span>Sayfa {page}</span>
            <Button
              variant="secondary"
              disabled={page * 25 >= (state.data.count ?? 0)}
              onClick={() => setPage((p) => p + 1)}
            >
              Sonraki
            </Button>
          </div>
        </>
      )}
    </div>
  );
}
