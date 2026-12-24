'use client';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { PageHeading } from '@/components/page-heading';
import { Feedback } from '@/components/feedback';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { UserPicker } from './user-picker';
export function OrganizationCreate() {
  const [owner, setOwner] = useState('');
  const router = useRouter();
  const mutation = useMutation();
  return (
    <>
      <PageHeading
        title="Organizasyon oluştur"
        description="İlk sahip doğrulanmış, etkin bir genel kullanıcı olmalıdır."
      />
      <Feedback>{mutation.error}</Feedback>
      <LayerCard className="max-w-xl p-6">
        <form
          className="space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            const data = new FormData(e.currentTarget);
            void mutation.run(async () => {
              await write('admin/v1/organizations', 'POST', {
                name: data.get('name'),
                ownerUserId: owner,
              });
              router.push('/organizations');
            });
          }}
        >
          <Input
            label="Organizasyon adı"
            name="name"
            required
            maxLength={200}
            disabled={mutation.busy}
          />
          <UserPicker value={owner} onChange={setOwner} disabled={mutation.busy} />
          <Button type="submit" variant="primary" disabled={mutation.busy || !owner}>
            Organizasyonu oluştur
          </Button>
        </form>
      </LayerCard>
    </>
  );
}
