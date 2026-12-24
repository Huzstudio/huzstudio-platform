'use client';
import { ProductGrants } from './product-grants';
import { DataTable } from '@/components/data-table';
import { useSession } from '@/components/panel-shell';
import { type OrganizationDetail } from '@/lib/contracts/platform';
export function OrganizationProducts({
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
  const session = useSession();
  return (
    <section className="space-y-4">
      <h2 className="text-lg font-semibold">Ürün erişimleri</h2>
      {session.permissions.includes('platform.products.read') ? (
        <ProductGrants detail={detail} etag={etag} reload={reload} editable={editable} />
      ) : (
        <DataTable
          rows={detail.products}
          rowKey={(id) => id}
          columns={[{ label: 'Ürün kimliği', render: (id) => id }]}
        />
      )}
    </section>
  );
}
