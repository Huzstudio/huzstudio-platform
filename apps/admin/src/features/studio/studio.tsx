'use client';
import { useState, useEffect } from 'react';
import { LayerCard } from '@cloudflare/kumo/components/layer-card';
import { Input, Textarea } from '@cloudflare/kumo/components/input';
import { Button, LinkButton } from '@cloudflare/kumo/components/button';
import { Choice } from '@/components/choice';
import { DataState } from '@/components/data-state';
import { Feedback } from '@/components/feedback';
import { ConfirmAction } from '@/components/confirm-action';
import { PageHeading } from '@/components/page-heading';
import { useVersionedResource } from '@/lib/api/use-versioned-resource';
import { useMutation } from '@/lib/api/use-mutation';
import { write } from '@/lib/api/client';
import { studioSchema } from '@/lib/contracts/studio';
import { describe, valid } from './fields';
import { ExtraField } from './extra-field';
const languages = [
  { value: 'tr', label: 'Türkçe' },
  { value: 'en', label: 'İngilizce' },
  { value: 'ru', label: 'Rusça' },
];
export function Studio() {
  const [lang, setLang] = useState('tr'),
    [group, setGroup] = useState('Ana sayfa'),
    [search, filter] = useState(''),
    [changes, set] = useState<Record<string, string>>({});
  const path = 'admin/v1/studio/' + lang;
  const state = useVersionedResource(path, studioSchema),
    mutation = useMutation();
  const saved = state.data?.fields ?? [];
  const additions = Object.keys(changes)
    .filter((key) => key.startsWith('extra.') && !saved.some((f) => f.key === key))
    .map((key) => ({ key, value: '', original: '' }));
  const fields = [...additions.reverse(), ...saved].map((f) => ({ ...f, ...describe(f.key) }));
  const groups = [...new Set([...fields.map((f) => f.group), 'Ek yazılar', 'Ek sorular'])];
  function add(kind: 'faq' | 'blog') {
    const key = 'extra.' + kind + '.' + Date.now();
    set({ ...changes, [key]: '["","",""]' });
    setGroup(describe(key).group);
    filter('');
  }
  const query = search.trim().toLocaleLowerCase('tr');
  const shown = fields.filter((f) =>
    query
      ? [f.label, f.group, f.value, f.key, changes[f.key]]
          .join(' ')
          .toLocaleLowerCase('tr')
          .includes(query)
      : group === 'Değişiklikler'
        ? f.key in changes
        : f.group === group,
  );
  const count = Object.keys(changes).length;
  const invalid = fields.filter(
    (f) => f.key in changes && !valid(f.key, changes[f.key], f.original),
  );
  const over = count > 100 || new TextEncoder().encode(JSON.stringify(changes)).length > 16384;
  useEffect(() => {
    if (!count) return;
    const warn = (e: BeforeUnloadEvent) => {
      e.preventDefault();
      e.returnValue = true;
    };
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [count]);
  async function publish() {
    if (!state.etag) return false;
    return mutation.run(async () => {
      await write(path, 'PUT', changes, state.etag);
      set({});
      state.reload();
    }, 'Değişiklikler yayımlandı.');
  }
  return (
    <>
      <PageHeading
        title="Web sitesi"
        action={<LinkButton href="/studio/messages">İletişim mesajları</LinkButton>}
        description="huzstudio.com içeriklerini dile göre düzenleyin. Aynı alanı kullanan tüm sayfalar birlikte güncellenir."
      />
      <div className="mb-5 grid gap-4 md:grid-cols-3">
        <Choice
          label="İçerik dili"
          value={lang}
          options={languages}
          onChange={(value) => {
            setLang(value);
            filter('');
            setGroup('Ana sayfa');
          }}
          disabled={!!count || mutation.busy}
        />
        <Choice
          label="Bölüm"
          value={group}
          options={['Değişiklikler', ...groups].map((value) => ({ value, label: value }))}
          onChange={(value) => {
            setGroup(value);
            filter('');
          }}
        />
        <Input label="Tüm bölümlerde ara" value={search} onChange={(e) => filter(e.target.value)} />
      </div>
      {!state.data ? (
        <DataState error={state.error} loading={state.loading} retry={state.reload} />
      ) : (
        <>
          <LayerCard className="mb-4 space-y-3 p-4">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 className="text-base font-semibold">{query ? 'Arama sonuçları' : group}</h2>
                <p className="text-sm text-kumo-subtle">
                  {shown.length} alan · {count} değişiklik ·{' '}
                  {state.data.updatedAt
                    ? 'Son yayın ' + new Date(state.data.updatedAt).toLocaleString('tr-TR')
                    : 'Varsayılan içerik'}
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button variant="secondary" disabled={mutation.busy} onClick={() => add('blog')}>
                  Yazı ekle
                </Button>
                <Button variant="secondary" disabled={mutation.busy} onClick={() => add('faq')}>
                  Soru ekle
                </Button>
                {count ? (
                  <ConfirmAction
                    label="Vazgeç"
                    title="Değişiklikler silinsin mi?"
                    description="Kaydedilmemiş tüm düzenlemeleriniz kaybolacak."
                    disabled={mutation.busy}
                    onConfirm={async () => {
                      set({});
                      state.reload();
                    }}
                  />
                ) : (
                  <Button variant="secondary" onClick={state.reload}>
                    Yenile
                  </Button>
                )}
                <ConfirmAction
                  label="Yayımla"
                  title="Web sitesinde yayımlansın mı?"
                  description={
                    languages.find((l) => l.value === lang)?.label +
                    ' içerikte ' +
                    count +
                    ' değişiklik herkese açık olacak. Diğer diller etkilenmeyecek.'
                  }
                  disabled={!count || !!invalid.length || over || mutation.busy}
                  onConfirm={publish}
                />
              </div>
            </div>
            <Feedback>{mutation.error}</Feedback>
            <Feedback success>{!count && mutation.success}</Feedback>
            <Feedback>
              {over
                ? 'Yayın boyutu aşıldı. Değişiklikleri daha küçük gruplarda yayımlayın.'
                : invalid.length
                  ? 'Geçersiz alanlar: ' + invalid.map((f) => f.label).join(', ')
                  : ''}
            </Feedback>
            {count > 0 && (
              <p className="text-sm text-kumo-subtle">
                Dil değiştirmeden önce yayımlayın veya vazgeçin. Tüm düzenlemelerinizi Değişiklikler
                bölümünde görebilirsiniz.
              </p>
            )}
          </LayerCard>
          <LayerCard className="space-y-5 p-5">
            {!shown.length && <p role="status">Gösterilecek alan yok.</p>}
            {shown.map((f) => {
              const value = changes[f.key] ?? f.value;
              function edit(text: string) {
                set((old) => {
                  const next = { ...old, [f.key]: text };
                  if (text === f.value) delete next[f.key];
                  return next;
                });
              }
              if (f.key.startsWith('extra.'))
                return (
                  <ExtraField
                    key={f.key}
                    field={f}
                    value={value}
                    disabled={mutation.busy}
                    edit={edit}
                  />
                );
              const label = (query || group === 'Değişiklikler' ? f.group + ' · ' : '') + f.label;
              const props = { label, value, maxLength: 2000, disabled: mutation.busy };
              return (
                <div key={f.key} className="space-y-2">
                  {f.original.length > 70 ||
                  f.key.startsWith('notes.') ||
                  f.key.startsWith('copy.stories') ||
                  f.key.startsWith('discovery.questions') ? (
                    <Textarea {...props} onChange={(e) => edit(e.target.value)} />
                  ) : (
                    <Input {...props} onChange={(e) => edit(e.target.value)} />
                  )}
                  {f.key.startsWith('images.') && (
                    <p className="text-sm text-kumo-subtle">
                      Görsel için herkese açık HTTPS bağlantısı girin.
                    </p>
                  )}
                  {f.key in changes && (
                    <p className="break-words text-sm text-kumo-subtle">Yayında · {f.value}</p>
                  )}
                  {value !== f.original && (
                    <Button
                      variant="secondary"
                      disabled={mutation.busy}
                      onClick={() => edit(f.original)}
                    >
                      Varsayılana dön
                    </Button>
                  )}
                  {f.key in changes && (
                    <Button
                      variant="secondary"
                      disabled={mutation.busy}
                      onClick={() => edit(f.value)}
                    >
                      Geri al
                    </Button>
                  )}
                </div>
              );
            })}
          </LayerCard>
        </>
      )}
    </>
  );
}
