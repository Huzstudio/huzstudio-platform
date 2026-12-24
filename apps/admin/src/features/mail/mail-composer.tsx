'use client';
import { useRef, useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Input, InputArea } from '@cloudflare/kumo/components/input';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Dialog } from '@cloudflare/kumo/components/dialog';
import { Checkbox } from '@cloudflare/kumo/components/checkbox';
import { Choice } from '@/components/choice';
import { DataState } from '@/components/data-state';
import { CursorPager } from '@/components/cursor-pager';
import { Feedback } from '@/components/feedback';
import { useSession } from '@/components/panel-shell';
import { useMutation } from '@/lib/api/use-mutation';
import { useResource } from '@/lib/api/use-resource';
import { write } from '@/lib/api/client';
import { pageSchema, publicUserSchema } from '@/lib/contracts/admin';
import { mailQueuedSchema } from '@/lib/contracts/mail';
const usersSchema = pageSchema(publicUserSchema);
export function MailComposer({ onQueued }: { onQueued: (count: number) => void }) {
  const [audience, setAudience] = useState('selected');
  const [selected, setSelected] = useState<Record<string, string>>({});
  const [search, setSearch] = useState('');
  const [filter, setFilter] = useState('');
  const [history, setHistory] = useState<string[]>([]);
  const [subject, setSubject] = useState('');
  const [body, setBody] = useState('');
  const [scheduled, setScheduled] = useState('');
  const [preview, setPreview] = useState(false);
  const [error, setError] = useState('');
  const [result, setResult] = useState('');
  const lastRequest = useRef<{ signature: string; requestId: string } | null>(null);
  const mutation = useMutation();
  const canReadUsers = useSession().permissions.includes('platform.users.read');
  const users = useResource(
    'admin/v1/users?' +
      new URLSearchParams({
        pageSize: '25',
        search: filter,
        ...(history.at(-1) ? { cursor: history.at(-1)! } : {}),
      }),
    usersSchema,
    undefined,
    canReadUsers && audience === 'selected',
  );
  function payload() {
    const value = {
      subject: subject.trim(),
      body: body.trim(),
      audience,
      userIds: audience === 'selected' ? Object.keys(selected).sort() : [],
      scheduledAt: scheduled ? new Date(scheduled).toISOString() : null,
    };
    const signature = JSON.stringify(value);
    if (lastRequest.current?.signature !== signature)
      lastRequest.current = { signature, requestId: crypto.randomUUID() };
    return { requestId: lastRequest.current.requestId, ...value };
  }
  return (
    <>
      <h2 className="mb-2 text-base font-semibold">Yeni mail oluştur</h2>
      <p className="mb-5 text-sm text-kumo-subtle">
        Etkin ve e-postası doğrulanmış genel kullanıcılara operasyonel bilgilendirme gönderin. Her
        alıcıya ayrı mail gider. Reklam ve pazarlama kampanyaları için izin/abonelikten çıkış akışı
        henüz bulunmuyor.
      </p>
      <Feedback success>{result}</Feedback>
      <form
        className="space-y-5"
        onSubmit={(event) => {
          event.preventDefault();
          setError('');
          if (!subject.trim() || !body.trim()) {
            setError('Konu ve içerik boş olamaz.');
            return;
          }
          if (audience === 'selected' && Object.keys(selected).length === 0) {
            setError('En az bir alıcı seçin.');
            return;
          }
          if (
            scheduled &&
            (new Date(scheduled).getTime() < Date.now() ||
              new Date(scheduled).getTime() > Date.now() + 30 * 86400000)
          ) {
            setError('Planlanan zaman şimdi ile 30 gün arasında olmalı.');
            return;
          }
          if (new TextEncoder().encode(JSON.stringify(payload())).length > 16000) {
            setError('Mail isteği çok büyük. İçeriği veya alıcı sayısını azaltın.');
            return;
          }
          setPreview(true);
        }}
      >
        <LayerCard className="space-y-4 p-5">
          <h3 className="text-base font-semibold">Alıcılar</h3>
          <Choice
            label="Gönderim kapsamı"
            value={audience}
            onChange={setAudience}
            disabled={mutation.busy}
            options={[
              { value: 'selected', label: 'Seçili kullanıcılar · En fazla 100' },
              {
                value: 'verified',
                label: 'Tüm etkin ve doğrulanmış kullanıcılar · En fazla 1.000',
              },
            ]}
          />
          {audience === 'verified' ? (
            <p className="text-sm text-kumo-subtle">
              Alıcı listesi kuyruğa alma anında belirlenir. 1.000 kişiyi aşan gönderim kabul
              edilmez; kısmi gönderim yapılmaz. Yönetici başına saatte en fazla 2.000 alıcı.
            </p>
          ) : (
            <>
              {!canReadUsers ? (
                <p role="alert">Alıcı seçmek için genel kullanıcı listesini okuma izni gerekir.</p>
              ) : (
                <>
                  <div className="flex flex-wrap items-end gap-3">
                    <Input
                      label="Kullanıcı e-postası"
                      value={search}
                      maxLength={100}
                      onChange={(event) => setSearch(event.target.value)}
                    />
                    <Button
                      disabled={mutation.busy}
                      onClick={() => {
                        setFilter(search.trim());
                        setHistory([]);
                      }}
                    >
                      Kullanıcı ara
                    </Button>
                  </div>
                  {!users.data || users.error ? (
                    <DataState loading={users.loading} error={users.error} retry={users.reload} />
                  ) : (
                    <>
                      <div className="max-h-72 space-y-3 overflow-y-auto py-2">
                        {users.data.items.length === 0 && (
                          <p>Bu aramayla eşleşen kullanıcı bulunamadı.</p>
                        )}
                        {users.data.items.map((user) => (
                          <Checkbox
                            key={user.id}
                            label={
                              (user.firstName + ' ' + user.lastName).trim() +
                              ' · ' +
                              user.email +
                              (user.disabled
                                ? ' · Erişimi kapalı'
                                : !user.emailConfirmed
                                  ? ' · E-posta onaysız'
                                  : '')
                            }
                            checked={!!selected[user.id]}
                            disabled={
                              mutation.busy ||
                              user.disabled ||
                              !user.emailConfirmed ||
                              (!selected[user.id] && Object.keys(selected).length >= 100)
                            }
                            onCheckedChange={(checked) =>
                              setSelected((values) => {
                                const next = { ...values };
                                if (checked) next[user.id] = user.email ?? user.id;
                                else delete next[user.id];
                                return next;
                              })
                            }
                          />
                        ))}
                      </div>
                      <CursorPager
                        count={users.data.items.length}
                        hasPrevious={history.length > 0}
                        previous={() => setHistory((values) => values.slice(0, -1))}
                        next={
                          users.data.nextCursor
                            ? () => setHistory((values) => [...values, users.data!.nextCursor!])
                            : undefined
                        }
                      />
                    </>
                  )}
                </>
              )}
              <div className="flex flex-wrap items-center gap-3">
                <p className="font-medium">{Object.keys(selected).length} alıcı seçildi</p>
                <Button
                  onClick={() => setSelected({})}
                  disabled={mutation.busy || !Object.keys(selected).length}
                >
                  Seçimi temizle
                </Button>
              </div>
              {Object.keys(selected).length > 0 && (
                <p className="break-words text-sm text-kumo-subtle">
                  {Object.values(selected).join(', ')}
                </p>
              )}
            </>
          )}
        </LayerCard>
        <LayerCard className="space-y-4 p-5">
          <h3 className="text-base font-semibold">İçerik ve zamanlama</h3>
          <Input
            label="Mail konusu"
            value={subject}
            onChange={(event) => setSubject(event.target.value)}
            maxLength={200}
            required
            disabled={mutation.busy}
          />
          <InputArea
            label="Mail içeriği"
            description="Düz metin olarak gönderilir. Bağlantıları tam adresiyle yazın."
            value={body}
            onChange={(event) => setBody(event.target.value)}
            rows={10}
            maxLength={8000}
            required
            disabled={mutation.busy}
          />
          <Input
            label="Planlanan gönderim zamanı (isteğe bağlı)"
            type="datetime-local"
            value={scheduled}
            onChange={(event) => setScheduled(event.target.value)}
            description="Tarayıcınızın yerel saat dilimi kullanılır. Boş bırakırsanız hemen kuyruğa alınır."
            disabled={mutation.busy}
          />
          <Feedback>{error}</Feedback>
          <Button type="submit" variant="primary" disabled={mutation.busy}>
            Önizle ve devam et
          </Button>
        </LayerCard>
      </form>
      <Dialog.Root
        open={preview}
        onOpenChange={(open) => {
          if (!mutation.busy) setPreview(open);
        }}
      >
        <Dialog size="lg" className="p-6">
          <Dialog.Title>Gönderimi gözden geçirin</Dialog.Title>
          <Dialog.Description className="mt-2 text-sm">
            {audience === 'selected'
              ? Object.keys(selected).length + ' seçili kullanıcıya'
              : 'Tüm etkin ve doğrulanmış kullanıcılara'}{' '}
            {scheduled ? new Date(scheduled).toLocaleString('tr-TR') + ' tarihinde' : 'hemen'}{' '}
            gönderilmek üzere kuyruğa alınacak.
          </Dialog.Description>
          <div className="my-5 max-h-72 overflow-y-auto rounded-lg bg-kumo-base p-4 ring ring-kumo-line">
            <h3 className="break-words font-medium">{subject}</h3>
            <p className="mt-4 whitespace-pre-wrap break-words text-sm">{body}</p>
          </div>
          <p className="text-sm text-kumo-subtle">
            Gönderim başladıktan sonra taşıyıcının kabul ettiği mailler geri alınamaz.
          </p>
          <Feedback>{mutation.error}</Feedback>
          <div className="mt-6 flex justify-end gap-3">
            <Button onClick={() => setPreview(false)} disabled={mutation.busy}>
              Düzenlemeye dön
            </Button>
            <Button
              variant="primary"
              disabled={mutation.busy}
              onClick={() =>
                void mutation.run(async () => {
                  const response = await write('admin/v1/mail/messages', 'POST', payload());
                  const queued = mailQueuedSchema.parse(await response.json());
                  setResult(queued.queued + ' mail kuyruğa alındı.');
                  setPreview(false);
                  setSubject('');
                  setBody('');
                  setSelected({});
                  lastRequest.current = null;
                  onQueued(queued.queued);
                }, 'Mail kuyruğa alındı.')
              }
            >
              {mutation.busy ? 'Kuyruğa alınıyor…' : 'Gönderimi onayla'}
            </Button>
          </div>
        </Dialog>
      </Dialog.Root>
    </>
  );
}
