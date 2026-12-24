'use client';
import { useState } from 'react';
import Image from 'next/image';
import { z } from 'zod';
import { Button } from '@cloudflare/kumo/components/button';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { PageHeading } from '@/components/page-heading';
import { DataState } from '@/components/data-state';
import { Feedback } from '@/components/feedback';
import { ConfirmAction } from '@/components/confirm-action';
import { useSession } from '@/components/panel-shell';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
const schema = z.object({ hasPhoto: z.boolean() });
export function UserMedia({ id }: { id: string }) {
  const state = useVersionedResource('admin/v1/users/' + id + '/media', schema);
  const mutation = useMutation();
  const canManage = useSession().permissions.includes('platform.users.media.manage');
  const [show, setShow] = useState(false);
  const [imageError, setImageError] = useState(false);
  return (
    <>
      <PageHeading
        title="Profil görseli"
        description="Özel profil görselini inceleyin veya moderasyon amacıyla kaldırın."
      />
      {!state.data || !state.etag || state.error ? (
        <DataState loading={state.loading} error={state.error} retry={state.reload} />
      ) : (
        <LayerCard className="space-y-4 p-6">
          {!state.data.hasPhoto ? (
            <p className="text-sm text-kumo-subtle">Profil görseli bulunmuyor.</p>
          ) : (
            <>
              {!show ? (
                <Button
                  onClick={() => {
                    setShow(true);
                    setImageError(false);
                  }}
                >
                  Görseli görüntüle
                </Button>
              ) : (
                <>
                  {!imageError && (
                    <Image
                      unoptimized
                      src={'/api/admin/v1/users/' + id + '/photo'}
                      width={256}
                      height={256}
                      alt="Kullanıcının profil görseli"
                      onError={() => setImageError(true)}
                    />
                  )}
                  {imageError && (
                    <>
                      <Feedback>
                        Görsel alınamadı. Depolama bağlantısını kontrol edip tekrar deneyin.
                      </Feedback>
                      <Button onClick={() => setShow(false)}>Tekrar dene</Button>
                    </>
                  )}
                </>
              )}
              {canManage && (
                <ConfirmAction
                  label="Görseli kaldır"
                  title="Profil görselini kaldır"
                  description="Görsel profilden kaldırılacak. Depolamadaki nesne arka planda silinecek."
                  destructive
                  disabled={mutation.busy}
                  onConfirm={() =>
                    mutation.run(async () => {
                      await write(
                        'admin/v1/users/' + id + '/photo',
                        'DELETE',
                        undefined,
                        state.etag,
                      );
                      setShow(false);
                      state.reload();
                    }, 'Profil görseli kaldırıldı.')
                  }
                />
              )}
            </>
          )}
          <Feedback>{mutation.error}</Feedback>
          <Feedback success>{mutation.success}</Feedback>
        </LayerCard>
      )}
    </>
  );
}
