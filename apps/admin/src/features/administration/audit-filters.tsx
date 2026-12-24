'use client';
import { useState } from 'react';
import { Button } from '@cloudflare/kumo/components/button';
import { Input } from '@cloudflare/kumo/components/input';
import { Choice } from '@/components/choice';
import { auditOutcomes, auditTargetTypes } from './audit-labels';
import { hasAuditFilter, type AuditFilter } from './audit-filter';
export function AuditFilters({
  filter,
  onApply,
}: {
  filter: AuditFilter;
  onApply: (filter: AuditFilter) => void;
}) {
  const [targetType, setTargetType] = useState(filter.targetType);
  const [outcome, setOutcome] = useState(filter.outcome);
  const [rangeError, setRangeError] = useState('');
  const empty = {
    actorId: '',
    event: '',
    targetType: '',
    targetId: '',
    outcome: '',
    from: '',
    to: '',
  };
  return (
    <form
      className="mb-5 grid gap-3 sm:grid-cols-2 lg:grid-cols-4"
      aria-label="Denetim kayıtlarını filtrele"
      onSubmit={(event) => {
        event.preventDefault();
        const data = new FormData(event.currentTarget);
        const value = (name: string) => String(data.get(name) ?? '').trim();
        const next = {
          actorId: value('actorId'),
          event: value('event'),
          targetType,
          targetId: value('targetId'),
          outcome,
          from: value('from'),
          to: value('to'),
        };
        if (next.from && next.to && next.to < next.from) {
          setRangeError('Bitiş tarihi başlangıçtan önce olamaz.');
          return;
        }
        setRangeError('');
        onApply(next);
      }}
    >
      <Input
        label="Aktör kimliği"
        name="actorId"
        defaultValue={filter.actorId}
        maxLength={128}
        pattern="[A-Za-z0-9_.:\-]+"
        className="font-mono"
      />
      <Input
        label="İşlem kodu"
        name="event"
        defaultValue={filter.event}
        maxLength={64}
        pattern="[a-z0-9_]+"
        placeholder="administrator_invited"
        description="Tam eşleşme; küçük harf, rakam ve alt çizgi."
      />
      <Choice
        label="Hedef türü"
        value={targetType}
        onChange={setTargetType}
        options={[{ value: '', label: 'Tüm hedefler' }, ...auditTargetTypes]}
      />
      <Input
        label="Hedef kimliği"
        name="targetId"
        defaultValue={filter.targetId}
        maxLength={128}
        pattern="[A-Za-z0-9_.:\-]+"
        className="font-mono"
      />
      <Choice
        label="Sonuç"
        value={outcome}
        onChange={setOutcome}
        options={[
          { value: '', label: 'Tüm sonuçlar' },
          ...auditOutcomes.map(({ value, label }) => ({ value, label })),
        ]}
      />
      <Input label="Başlangıç tarihi" name="from" type="date" defaultValue={filter.from} />
      <Input
        label="Bitiş tarihi"
        name="to"
        type="date"
        defaultValue={filter.to}
        description="Seçilen gün dahildir."
        error={rangeError || undefined}
      />
      <div className="flex items-start gap-3 sm:mt-8">
        <Button type="submit" variant="primary">
          Filtrele
        </Button>
        {hasAuditFilter(filter) && (
          <Button type="button" variant="secondary" onClick={() => onApply(empty)}>
            Temizle
          </Button>
        )}
      </div>
    </form>
  );
}
