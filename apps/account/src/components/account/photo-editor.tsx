'use client';
import { useTranslations } from '@huzstudio/i18n/react';

import Image from 'next/image';
import { useRef, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Notice } from '@/components/ui/notice';
import { accountFetch } from '@/lib/account/client';
export function PhotoEditor({
  hasPhoto,
  initials,
  etag,
  onSaved,
}: {
  hasPhoto: boolean;
  initials: string;
  etag: string;
  onSaved: () => Promise<void>;
}) {
  const t = useTranslations();
  const file = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [version, setVersion] = useState(0);
  const [unavailable, setUnavailable] = useState(false);
  async function change(selected?: File) {
    setError('');
    if (
      selected &&
      (selected.size > 8 * 1024 * 1024 ||
        !['image/jpeg', 'image/png', 'image/webp'].includes(selected.type))
    ) {
      setError(t('En fazla 8 MB boyutunda JPG, PNG veya WebP seçin.'));
      return;
    }
    setBusy(true);
    try {
      let base64: string | undefined;
      if (selected)
        base64 = await new Promise<string>((resolve, reject) => {
          const reader = new FileReader();
          reader.onload = () => resolve(String(reader.result).split(',')[1]);
          reader.onerror = () => reject(new Error(t('Dosya okunamadı.')));
          reader.readAsDataURL(selected);
        });
      await accountFetch(
        'profile/photo',
        selected ? 'PUT' : 'DELETE',
        selected ? { base64 } : {},
        etag,
      );
      await onSaved();
      setVersion((value) => value + 1);
      setUnavailable(false);
    } catch (error) {
      setError(error instanceof Error ? error.message : t('Fotoğraf güncellenemedi.'));
    } finally {
      setBusy(false);
      if (file.current) file.current.value = '';
    }
  }
  return (
    <section aria-labelledby="photo-title" className="mb-10 flex flex-col gap-5">
      <div className="flex flex-wrap items-center gap-5">
        <div className="flex size-20 shrink-0 items-center justify-center overflow-hidden rounded-full bg-[var(--surface)] text-xl font-medium text-[var(--muted)]">
          {hasPhoto && !unavailable ? (
            <Image
              key={version}
              src="/api/account/profile/photo"
              alt={t('Profil fotoğrafınız')}
              width={80}
              height={80}
              unoptimized
              onError={() => setUnavailable(true)}
              className="size-full object-cover"
            />
          ) : (
            initials
          )}
        </div>
        <div>
          <h2 id="photo-title" className="mb-3 text-base font-semibold">
            {t('Profil fotoğrafı')}
          </h2>
          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              tone="secondary"
              disabled={busy}
              onClick={() => file.current?.click()}
            >
              {busy ? t('İşleniyor…') : t('Fotoğraf değiştir')}
            </Button>
            {hasPhoto && (
              <Button type="button" tone="secondary" disabled={busy} onClick={() => void change()}>
                {t('Kaldır')}
              </Button>
            )}
          </div>
        </div>
      </div>
      <input
        ref={file}
        type="file"
        aria-label={t('Profil fotoğrafı seç')}
        accept="image/jpeg,image/png,image/webp"
        className="sr-only"
        onChange={(event) => {
          const selected = event.target.files?.[0];
          if (selected) void change(selected);
        }}
      />
      <p className="text-xs leading-5 text-[var(--muted)]">
        {t(
          'JPG, PNG veya WebP · En fazla 8 MB ve 4096 × 4096 piksel. Fotoğrafınız optimize edilerek WebP olarak saklanır.',
        )}
      </p>
      <Notice error={error} />
    </section>
  );
}
