'use client';
import { useState } from 'react';
import { Input } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataTable } from '@/components/data-table';
import { DataState } from '@/components/data-state';
import { ConfirmAction } from '@/components/confirm-action';
import { Feedback } from '@/components/feedback';
import { useResource } from '@/lib/api/use-resource';
import { supportPageSchema, objectsSchema, text, when } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportMedia({ support }: { support: SupportActions }) {
  const [page, setPage] = useState(1),
    [kind, setKind] = useState('product'),
    [file, setFile] = useState<File | null>(null),
    [preview, setPreview] = useState(''),
    [localError, setLocalError] = useState('');
  const state = useResource(support.path + '/assets?page=' + page, supportPageSchema);
  const unused = useResource(support.path + '/assets/unused', objectsSchema);
  return (
    <div className="space-y-5">
      <h2 className="text-lg font-semibold">Medya</h2>
      <Feedback>{localError}</Feedback>
      <Choice
        label="Görsel türü"
        value={kind}
        onChange={setKind}
        options={[
          { value: 'product', label: 'Ürün' },
          { value: 'logo', label: 'Logo' },
          { value: 'cover', label: 'Kapak' },
        ]}
      />
      <Input
        label="Görsel dosyası (PNG, JPEG, WebP; en fazla 5 MB)"
        type="file"
        accept="image/png,image/jpeg,image/webp"
        disabled={!support.can('media.manage') || support.busy}
        onChange={(e) => setFile(e.target.files?.[0] ?? null)}
      />
      {support.can('media.manage') && (
        <ConfirmAction
          label="Görseli yükle"
          title="Müşteri işletmesine görsel yükle"
          description="Görsel WebP biçiminde işlenip bu işletmenin medya alanına eklenir. Sonrasında ilgili ürüne veya işletme bilgilerine bağlayabilirsiniz."
          disabled={support.busy || !file}
          onConfirm={async () => {
            if (!file || file.size > 5 * 1024 * 1024) {
              setLocalError('Dosya 5 MB sınırını aşıyor.');
              return false;
            }
            const base64 = await new Promise<string>((resolve, reject) => {
              const r = new FileReader();
              r.onload = () => resolve(String(r.result).split(',')[1]);
              r.onerror = reject;
              r.readAsDataURL(file);
            });
            const ok = await support.save('/assets', 'POST', {
              kind,
              base64,
              content_type: file.type,
            });
            if (ok) {
              state.reload();
              unused.reload();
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
              { label: 'Görsel', render: (r) => <span className="break-all">{text(r.key)}</span> },
              {
                label: 'Tür',
                render: (r) =>
                  ({ product: 'Ürün', logo: 'Logo', cover: 'Kapak' })[text(r.kind)] ?? text(r.kind),
              },
              { label: 'Boyut', render: (r) => (Number(r.size) / 1024).toFixed(0) + ' KB' },
              { label: 'Tarih', render: (r) => when(r.created_at) },
              {
                label: 'İşlem',
                render: (r) => (
                  <div className="flex gap-2">
                    <Button variant="secondary" onClick={() => setPreview(text(r.key))}>
                      Önizle
                    </Button>
                    <Button
                      variant="secondary"
                      onClick={() => navigator.clipboard.writeText(text(r.key))}
                    >
                      Görsel kodunu kopyala
                    </Button>
                  </div>
                ),
              },
            ]}
          />
          <div className="flex gap-2">
            <Button disabled={page === 1} onClick={() => setPage((p) => p - 1)}>
              Önceki
            </Button>
            <Button disabled={state.data.items.length < 25} onClick={() => setPage((p) => p + 1)}>
              Sonraki
            </Button>
          </div>
        </>
      )}
      {preview && (
        <div className="space-y-3">
          <Button variant="secondary" onClick={() => setPreview('')}>
            Önizlemeyi kapat
          </Button>
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img
            src={'/api/' + support.path + '/assets/preview?key=' + encodeURIComponent(preview)}
            alt="Seçili işletme görseli"
            className="max-h-80 max-w-full object-contain"
          />
        </div>
      )}
      <h3 className="text-base font-semibold">Kullanılmayan görseller</h3>
      <p className="text-sm text-kumo-subtle">
        En az 7 gündür kullanılmayan ilk 50 görsel değerlendirilir. Taslak, yayın geçmişi veya
        yedeklerde kullanılanlar korunur.
      </p>
      {unused.data && <p className="text-sm">{unused.data.length} görsel temizlenebilir.</p>}
      {unused.error && <DataState error={unused.error} retry={unused.reload} />}
      {support.can('media.manage') && (
        <ConfirmAction
          label="Kullanılmayanları temizle"
          title="Kullanılmayan görselleri sil"
          description="Listelenen görseller depolamadan kalıcı olarak silinir. Kullanım durumu işlem anında tekrar denetlenir."
          destructive
          disabled={support.busy || !unused.data?.length}
          onConfirm={async () => {
            const ok = await support.save('/assets/unused/cleanup', 'POST', { files: unused.data });
            if (ok) {
              state.reload();
              unused.reload();
            }
            return ok;
          }}
        />
      )}
    </div>
  );
}
