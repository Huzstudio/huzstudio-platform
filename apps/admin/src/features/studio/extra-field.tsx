import { Input, Textarea } from '@cloudflare/kumo/components/input';
import { Button } from '@cloudflare/kumo/components/button';
import type { StudioField } from '@/lib/contracts/studio';

export function ExtraField({
  field,
  value,
  disabled,
  edit,
}: {
  field: StudioField;
  value: string;
  disabled: boolean;
  edit: (text: string) => void;
}) {
  const blog = field.key.startsWith('extra.blog.');
  const parts: string[] = JSON.parse(value || field.value);
  function update(i: number, text: string) {
    edit(JSON.stringify(parts.map((part, index) => (index === i ? text : part))));
  }
  return (
    <fieldset disabled={disabled} className="grid gap-3 border-b border-kumo-line pb-5">
      <legend className="mb-3 font-semibold">
        {field.value ? JSON.parse(field.value)[0] : blog ? 'Yeni yazı' : 'Yeni soru'}
      </legend>
      {value ? (
        <>
          <Input
            label={blog ? 'Yazı başlığı' : 'Soru'}
            maxLength={160}
            value={parts[0]}
            onChange={(e) => update(0, e.target.value)}
          />
          <Textarea
            label={blog ? 'Yazı metni' : 'Yanıt'}
            rows={blog ? 8 : 3}
            maxLength={2000}
            value={parts[1]}
            onChange={(e) => update(1, e.target.value)}
          />
          {blog && (
            <Input
              label="Kapak görseli (HTTPS, isteğe bağlı)"
              value={parts[2]}
              onChange={(e) => update(2, e.target.value)}
            />
          )}
          <p className="text-sm text-kumo-subtle">Kayıt boyutu · {value.length} / 2000</p>
        </>
      ) : (
        <p>Yayımladığınızda bu kayıt kaldırılacak.</p>
      )}
      <div className="flex gap-2">
        {value && (
          <Button variant="secondary" onClick={() => edit('')}>
            Kaldır
          </Button>
        )}
        {field.value && field.value !== value && (
          <Button variant="secondary" onClick={() => edit(field.value)}>
            Geri al
          </Button>
        )}
      </div>
    </fieldset>
  );
}
