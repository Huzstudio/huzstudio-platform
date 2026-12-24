'use client';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { PageHeading } from '@/components/page-heading';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import type { OrganizationDetail } from '@/lib/contracts/platform';
import { OrganizationMembers } from './organization-members';
import { OrganizationProducts } from './organization-products';
export function OrganizationEditor({
  detail,
  etag,
  reload,
}: {
  detail: OrganizationDetail;
  etag: string;
  reload: () => void;
}) {
  const { organization: org } = detail;
  const session = useSession();
  const editable = session.permissions.includes('platform.organizations.manage');
  const mutation = useMutation();
  const path = 'admin/v1/organizations/' + org.id;
  return (
    <>
      <PageHeading
        title={org.name}
        description="Organizasyon rolleri yönetim paneli yetkisi vermez. Son sahip kaldırılamaz."
        action={<Button onClick={reload}>Yenile</Button>}
      />
      <Feedback>{mutation.error}</Feedback>
      <Feedback success>{mutation.success}</Feedback>
      <LayerCard className="mb-6 max-w-xl space-y-5 p-6">
        <p>{org.disabled ? 'Erişim kapalı' : 'Etkin'}</p>
        <form
          className="space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            const name = new FormData(e.currentTarget).get('name');
            void mutation.run(async () => {
              await write(path, 'PUT', { name, disabled: org.disabled }, etag);
              reload();
            });
          }}
        >
          <Input
            label="Organizasyon adı"
            name="name"
            required
            maxLength={200}
            defaultValue={org.name}
            disabled={!editable || mutation.busy}
          />
          {editable && (
            <Button variant="primary" type="submit" disabled={mutation.busy}>
              Adı kaydet
            </Button>
          )}
        </form>
        {editable && (
          <ConfirmAction
            label={org.disabled ? 'Erişimi aç' : 'Erişimi kapat'}
            title="Organizasyon erişimini değiştir"
            description="Organizasyon ve üyelikler korunur; organizasyonun erişim durumu değişir."
            disabled={mutation.busy}
            destructive={!org.disabled}
            onConfirm={() =>
              mutation.run(async () => {
                await write(path, 'PUT', { name: org.name, disabled: !org.disabled }, etag);
                reload();
              })
            }
          />
        )}
      </LayerCard>
      <OrganizationMembers detail={detail} etag={etag} reload={reload} editable={editable} />
      <OrganizationProducts detail={detail} etag={etag} reload={reload} editable={editable} />
    </>
  );
}
