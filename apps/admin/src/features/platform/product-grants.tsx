'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';

import { useMutation } from '@/lib/api/use-mutation';
import { useResource } from '@/lib/api/use-resource';
import { write } from '@/lib/api/client';
import { productsSchema, type OrganizationDetail } from '@/lib/contracts/platform';
export function ProductGrants({
  detail,
  etag,
  reload,
  editable,
}: {
  detail: OrganizationDetail;
  etag: string;
  reload: () => void;
  editable: boolean;
}) {
  const state = useResource('admin/v1/products', productsSchema);
  const [product, setProduct] = useState('');
  const mutation = useMutation();
  const path = 'admin/v1/organizations/' + detail.organization.id + '/products/';
  return (
    <>
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <>
          <DataTable
            rows={detail.products}
            rowKey={(id) => id}
            columns={[
              { label: 'Ürün', render: (id) => state.data!.find((p) => p.id === id)?.name ?? id },
              {
                label: 'Durum',
                render: (id) =>
                  state.data!.find((p) => p.id === id)?.disabled ? 'Katalogda kapalı' : 'Atandı',
              },
              {
                label: 'İşlem',
                render: (id) =>
                  editable ? (
                    <ConfirmAction
                      label="Erişimi kaldır"
                      title="Ürün erişimini kaldır"
                      description="Bu organizasyonun ürüne erişim ataması kaldırılacak."
                      disabled={mutation.busy}
                      destructive
                      onConfirm={() =>
                        mutation.run(async () => {
                          await write(path + id, 'DELETE', undefined, etag);
                          reload();
                        })
                      }
                    />
                  ) : (
                    'Salt okunur'
                  ),
              },
            ]}
          />
          {editable && (
            <div className="flex flex-wrap items-end gap-3">
              <Choice
                label="Etkin ürün"
                value={product}
                onChange={setProduct}
                options={state.data
                  .filter((p) => !p.disabled && !detail.products.includes(p.id))
                  .map((p) => ({ value: p.id, label: p.name }))}
                disabled={mutation.busy}
              />
              <Button
                disabled={mutation.busy || !product}
                onClick={() =>
                  mutation.run(async () => {
                    await write(path + product, 'PUT', undefined, etag);
                    reload();
                  })
                }
              >
                Ürün erişimi ver
              </Button>
            </div>
          )}
        </>
      )}
    </>
  );
}
