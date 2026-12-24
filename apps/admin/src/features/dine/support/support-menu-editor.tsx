'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { DataState } from '@/components/data-state';
import { DataTable } from '@/components/data-table';
import { Choice } from '@/components/choice';
import { ConfirmAction } from '@/components/confirm-action';
import { useResource } from '@/lib/api/use-resource';
import { SupportForm } from './support-form';
import { SupportPublication } from './support-publication';
import { SupportTranslations } from './support-translations';
import { categoryFields, productFields, menuFields, experienceFields } from './support-definitions';
import {
  supportEditorSchema,
  supportMenuSchema,
  obj,
  rows,
  text,
  type SupportData,
} from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportMenuEditor({
  support,
  menuId,
  back,
}: {
  support: SupportActions;
  menuId: string;
  back: () => void;
}) {
  const state = useResource(support.path + '/menus/' + menuId + '/editor', supportEditorSchema);
  const menu = useResource(support.path + '/menus/' + menuId, supportMenuSchema);
  const [tab, setTab] = useState('İçerik'),
    [categoryId, setCategoryId] = useState(''),
    [editing, setEditing] = useState<SupportData | null>(null),
    [kind, setKind] = useState<'category' | 'product'>('category');
  if (!state.data || !menu.data || state.error || menu.error)
    return (
      <DataState
        loading={state.loading || menu.loading}
        error={state.error || menu.error}
        retry={() => {
          state.reload();
          menu.reload();
        }}
      />
    );
  const snapshot = obj(state.data.tree),
    categories = rows(snapshot.categories).sort(
      (a, b) => Number(a.sort_order) - Number(b.sort_order),
    ),
    category = categories.find((x) => x.id === categoryId),
    products = rows(category?.products).sort((a, b) => Number(a.sort_order) - Number(b.sort_order));
  const base = '/menus/' + menuId;
  const reload = () => {
    state.reload();
    menu.reload();
    setEditing(null);
  };
  const save = async (suffix: string, method: string, data: SupportData) => {
    const ok = await support.save(base + suffix, method, data);
    if (ok) reload();
    return ok;
  };
  const editFields = kind === 'category' ? categoryFields : productFields;
  return (
    <div className="space-y-5">
      <Button variant="secondary" onClick={back}>
        Menü listesine dön
      </Button>
      <h2 className="text-lg font-semibold">{text(menu.data.name)}</h2>
      <div className="flex flex-wrap gap-2">
        {['İçerik', 'Menü ayarları', 'Görünüm', 'Çeviriler', 'Yayın'].map((t) => (
          <Button key={t} variant={t === tab ? 'primary' : 'secondary'} onClick={() => setTab(t)}>
            {t}
          </Button>
        ))}
      </div>
      {tab === 'Menü ayarları' && (
        <SupportForm
          key={text(menu.data.updated_at)}
          fields={menuFields}
          initial={menu.data}
          disabled={support.busy || !support.can('content.manage')}
          onSave={(data) => save('', 'PUT', { data, expected_updated_at: menu.data!.updated_at })}
        />
      )}
      {tab === 'Görünüm' && (
        <SupportForm
          key={text(menu.data.updated_at)}
          fields={experienceFields}
          initial={obj(snapshot.experience)}
          disabled={support.busy || !support.can('content.manage')}
          onSave={(data) =>
            save('/experience', 'PUT', {
              experience: { ...data, translations: obj(obj(snapshot.experience).translations) },
              expected_updated_at: menu.data!.updated_at,
            })
          }
        />
      )}
      {tab === 'Çeviriler' && (
        <SupportTranslations
          support={support}
          menuId={menuId}
          menu={menu.data}
          snapshot={snapshot}
          reload={reload}
        />
      )}
      {tab === 'Yayın' && (
        <SupportPublication support={support} menuId={menuId} draft={state.data} reload={reload} />
      )}
      {tab === 'İçerik' && (
        <>
          <p className="text-sm text-kumo-subtle">
            Değişiklikler taslakta saklanır. Müşterilere göstermek için Yayın sekmesinden menüyü
            yayınlayın.
          </p>
          <div className="flex flex-wrap gap-3">
            <Choice
              label="Kategori seçin"
              value={categoryId}
              options={[
                { value: '', label: 'Kategori seçin' },
                ...categories.map((c) => ({ value: text(c.id), label: text(c.name) })),
              ]}
              onChange={setCategoryId}
            />
            {support.can('content.manage') && (
              <>
                <Button
                  onClick={() => {
                    setKind('category');
                    setEditing({});
                  }}
                >
                  Kategori ekle
                </Button>
                <Button
                  disabled={!category}
                  onClick={() => {
                    setKind('product');
                    setEditing({ category_id: categoryId });
                  }}
                >
                  Ürün ekle
                </Button>
              </>
            )}
          </div>
          {editing && (
            <div className="space-y-4 border-y border-kumo-line py-5">
              <h3 className="text-base font-semibold">
                {kind === 'category' ? 'Kategori' : 'Ürün'} düzenleme
              </h3>
              {kind === 'product' && (
                <Choice
                  label="Ürünün kategorisi"
                  value={text(editing.category_id) || categoryId}
                  options={categories.map((c) => ({ value: text(c.id), label: text(c.name) }))}
                  onChange={(v) => setEditing({ ...editing, category_id: v })}
                />
              )}
              <SupportForm
                key={kind + text(editing.id) + text(editing.category_id)}
                fields={editFields}
                initial={editing}
                disabled={support.busy || !support.can('content.manage')}
                onSave={(data) =>
                  save(
                    '/' +
                      (kind === 'category' ? 'categories' : 'products') +
                      (editing.id ? '/' + editing.id : ''),
                    editing.id ? 'PUT' : 'POST',
                    {
                      data:
                        kind === 'product'
                          ? { ...data, category_id: editing.category_id || categoryId }
                          : data,
                      expected_updated_at: editing.updated_at,
                    },
                  )
                }
              />
              <Button variant="secondary" onClick={() => setEditing(null)}>
                Düzenlemeyi kapat
              </Button>
            </div>
          )}
          <h3 className="text-base font-semibold">Kategoriler</h3>
          <DataTable
            rows={categories}
            rowKey={(r) => text(r.id)}
            columns={[
              { label: 'Kategori', render: (r) => text(r.name) },
              { label: 'Görünürlük', render: (r) => (r.is_visible ? 'Görünür' : 'Gizli') },
              {
                label: 'İşlem',
                render: (r) => (
                  <div className="flex flex-wrap gap-2">
                    {support.can('content.manage') && (
                      <>
                        <Button
                          variant="secondary"
                          onClick={() => {
                            setKind('category');
                            setEditing(r);
                          }}
                        >
                          Düzenle
                        </Button>
                        <ConfirmAction
                          label="Sil"
                          title="Kategoriyi sil"
                          description="Kategorideki ürünler de kaldırılır."
                          destructive
                          disabled={support.busy}
                          onConfirm={() =>
                            save('/categories/' + r.id, 'DELETE', {
                              expected_updated_at: r.updated_at,
                            })
                          }
                        />
                        <ConfirmAction
                          label="Yukarı taşı"
                          title="Kategori sıralamasını değiştir"
                          description="Kategori bir sıra yukarı taşınır."
                          disabled={support.busy || categories.indexOf(r) === 0}
                          onConfirm={() => {
                            const ids = categories.map((c) => c.id);
                            const i = categories.indexOf(r);
                            [ids[i - 1], ids[i]] = [ids[i], ids[i - 1]];
                            return save('/reorder', 'POST', {
                              kind: 'category',
                              ids,
                              original_ids: categories.map((c) => c.id),
                            });
                          }}
                        />
                      </>
                    )}
                  </div>
                ),
              },
            ]}
          />
          <h3 className="text-base font-semibold">Ürünler</h3>
          <DataTable
            rows={products}
            rowKey={(r) => text(r.id)}
            empty="Ürünleri görmek için bir kategori seçin."
            columns={[
              { label: 'Ürün', render: (r) => text(r.name) },
              {
                label: 'Fiyat',
                render: (r) =>
                  (Number(r.price_minor) / 100).toLocaleString('tr-TR') +
                  ' ' +
                  text(menu.data!.currency),
              },
              { label: 'Durum', render: (r) => (r.is_available ? 'Mevcut' : 'Tükendi') },
              {
                label: 'İşlem',
                render: (r) => (
                  <div className="flex flex-wrap gap-2">
                    {support.can('content.manage') && (
                      <>
                        <Button
                          variant="secondary"
                          onClick={() => {
                            setKind('product');
                            setEditing(r);
                          }}
                        >
                          Düzenle
                        </Button>
                        <ConfirmAction
                          label="Yukarı taşı"
                          title="Ürün sıralamasını değiştir"
                          description="Ürün bir sıra yukarı taşınır."
                          disabled={support.busy || products.indexOf(r) === 0}
                          onConfirm={() => {
                            const ids = products.map((p) => p.id),
                              index = products.indexOf(r);
                            [ids[index - 1], ids[index]] = [ids[index], ids[index - 1]];
                            return save('/reorder', 'POST', {
                              kind: 'product',
                              category_id: categoryId,
                              ids,
                              original_ids: products.map((p) => p.id),
                            });
                          }}
                        />
                        <ConfirmAction
                          label="Kopyala"
                          title="Ürünü kopyala"
                          description="Aynı kategoride yeni bir ürün oluşturulur."
                          disabled={support.busy}
                          onConfirm={() => save('/products/' + r.id + '/duplicate', 'POST', {})}
                        />
                        <ConfirmAction
                          label="Sil"
                          title="Ürünü sil"
                          description="Ürün bu menüden kaldırılır."
                          destructive
                          disabled={support.busy}
                          onConfirm={() =>
                            save('/products/' + r.id, 'DELETE', {
                              expected_updated_at: r.updated_at,
                            })
                          }
                        />
                      </>
                    )}
                  </div>
                ),
              },
            ]}
          />
        </>
      )}
    </div>
  );
}
