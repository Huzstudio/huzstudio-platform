'use client';
import { useState } from 'react';
import { Choice } from '@/components/choice';
import { SupportForm } from './support-form';
import { obj, rows, text, type SupportData } from './support-contracts';
import type { SupportActions } from './use-support';
export function SupportTranslations({
  support,
  menuId,
  menu,
  snapshot,
  reload,
}: {
  support: SupportActions;
  menuId: string;
  menu: SupportData;
  snapshot: SupportData;
  reload: () => void;
}) {
  const [language, setLanguage] = useState('en'),
    [target, setTarget] = useState(menuId);
  const categories = rows(snapshot.categories),
    targets = [
      { id: menuId, name: menu.name },
      ...categories,
      ...categories.flatMap((c) => rows(c.products)),
    ];
  const experience = obj(snapshot.experience),
    translations = obj(experience.translations);
  return (
    <div className="space-y-4">
      <Choice
        label="Çeviri dili"
        value={language}
        onChange={setLanguage}
        options={['tr', 'en', 'de', 'ar'].map((value) => ({ value, label: value }))}
      />
      <Choice
        label="Çevrilecek içerik"
        value={target}
        onChange={setTarget}
        options={targets.map((x) => ({ value: text(x.id), label: text(x.name) }))}
      />
      <SupportForm
        key={language + target + text(menu.updated_at)}
        initial={obj(obj(translations[language])[target])}
        fields={[
          { key: 'name', label: 'Çevrilmiş ad' },
          { key: 'description', label: 'Çevrilmiş açıklama', type: 'textarea' },
          { key: 'ingredients', label: 'Çevrilmiş içindekiler', type: 'textarea' },
          { key: 'allergens', label: 'Çevrilmiş alerjenler (virgülle ayırın)', type: 'list' },
        ]}
        disabled={support.busy || !support.can('content.manage')}
        onSave={async (value) => {
          const ok = await support.save('/menus/' + menuId + '/experience', 'PUT', {
            experience: {
              ...experience,
              translations: {
                ...translations,
                [language]: { ...obj(translations[language]), [target]: value },
              },
            },
            expected_updated_at: menu.updated_at,
          });
          if (ok) reload();
          return ok;
        }}
      />
    </div>
  );
}
