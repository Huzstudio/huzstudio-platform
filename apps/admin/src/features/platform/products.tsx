'use client';
import { LinkButton } from '@cloudflare/kumo/components/button';
import { PageHeading } from '@/components/page-heading';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { useSession } from '@/components/panel-shell';
import { useResource } from '@/lib/api/use-resource';
import { productsSchema } from '@/lib/contracts/platform';
export function Products() {
  const session = useSession();
  const state = useResource('admin/v1/products', productsSchema);
  return (
    <>
      <PageHeading
        title="Ürün kataloğu"
        description="Ürün tanımları ve organizasyonlara verilebilecek erişimler. Katalog kaydı çalışan uygulama oluşturmaz."
        action={
          session.permissions.includes('platform.products.manage') ? (
            <LinkButton href="/products/new" variant="primary">
              Ürün oluştur
            </LinkButton>
          ) : undefined
        }
      />
      {!state.data || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <DataTable
          rows={state.data}
          rowKey={(row) => row.id}
          columns={[
            {
              label: 'Ürün',
              render: (row) => <LinkButton href={'/products/' + row.id}>{row.name}</LinkButton>,
            },
            { label: 'Kimlik', render: (row) => row.id },
            { label: 'Durum', render: (row) => (row.disabled ? 'Kapalı' : 'Etkin') },
          ]}
        />
      )}
    </>
  );
}
