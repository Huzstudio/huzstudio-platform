'use client';
import { Button } from '@cloudflare/kumo/components/button';
export function CursorPager({
  count,
  next,
  previous,
  hasPrevious,
}: {
  count: number;
  next?: () => void;
  previous: () => void;
  hasPrevious: boolean;
}) {
  return (
    <div className="mt-5 flex items-center justify-between gap-4 text-sm text-kumo-subtle">
      <span>Bu sayfada {count} kayıt</span>
      <div className="flex gap-2">
        <Button disabled={!hasPrevious} onClick={previous}>
          Önceki
        </Button>
        <Button disabled={!next} onClick={next}>
          Sonraki
        </Button>
      </div>
    </div>
  );
}
