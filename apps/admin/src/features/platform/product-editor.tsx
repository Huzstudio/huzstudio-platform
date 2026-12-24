'use client';
import { useRouter } from 'next/navigation';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { PageHeading } from '@/components/page-heading';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import type { Product } from '@/lib/contracts/platform';
export function ProductEditor({
  product,
  etag,
  reload,
}: {
  product?: Product;
  etag?: string;
  reload?: () => void;
}) {
  const session = useSession();
  const editable = session.permissions.includes('platform.products.manage');
  const router = useRouter();
  const mutation = useMutation();
  const path = 'admin/v1/products' + (product ? '/' + product.id : '');
  return (
    <>
      <PageHeading
        title={product ? product.name : 'Ürün oluştur'}
        description="Ürün kapatıldığında mevcut organizasyon atamaları korunur."
        action={reload ? <Button onClick={reload}>Yenile</Button> : undefined}
      />
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      <LayerCard className="max-w-xl space-y-5 p-6">
        <form
          className="space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            const data = new FormData(e.currentTarget);
            void mutation.run(async () => {
              await write(
                path,
                product ? 'PUT' : 'POST',
                {
                  ...(!product ? { id: data.get('id') } : {}),
                  name: data.get('name'),
                  disabled: product?.disabled ?? false,
                },
                etag,
              );
              if (product) reload?.();
              else router.push('/products');
            });
          }}
        >
          <Input
            label="Ürün kimliği"
            name="id"
            pattern="[a-z][a-z0-9-]{1,63}"
            minLength={2}
            maxLength={64}
            required
            defaultValue={product?.id}
            disabled={!!product || !editable || mutation.busy}
            description="Küçük harf, rakam ve tire; kalıcı kimlik."
          />
          <Input
            label="Ürün adı"
            name="name"
            required
            maxLength={100}
            defaultValue={product?.name}
            disabled={!editable || mutation.busy}
          />
          {editable && (
            <Button variant="primary" type="submit" disabled={mutation.busy}>
              Ürünü kaydet
            </Button>
          )}
        </form>
        {product && <p>{product.disabled ? 'Kapalı' : 'Etkin'}</p>}
        {product && editable && (
          <ConfirmAction
            label={product.disabled ? 'Ürünü aç' : 'Ürünü kapat'}
            title="Ürün durumunu değiştir"
            description="Ürün tanımı ve organizasyon atamaları korunur. Kapalı ürün yeni organizasyonlara atanamaz."
            disabled={mutation.busy}
            destructive={!product.disabled}
            onConfirm={() =>
              mutation.run(async () => {
                await write(path, 'PUT', { name: product.name, disabled: !product.disabled }, etag);
                reload?.();
              })
            }
          />
        )}
      </LayerCard>
    </>
  );
}
