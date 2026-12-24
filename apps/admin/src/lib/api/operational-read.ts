import type { z } from 'zod';
import { read } from './client';
// The admin host admits two concurrent requests. Keep dashboard reads in one lane
// so a single dashboard never consumes all slots or rejects its third query.
let pending: Promise<void> = Promise.resolve();
export function readOperational<T>(
  path: string,
  schema: z.ZodType<T>,
  signal?: AbortSignal,
): Promise<T> {
  const result = pending.then(() => {
    if (signal?.aborted) throw new DOMException('Request cancelled', 'AbortError');
    return read(path, schema, signal);
  });
  pending = result.then(
    () => undefined,
    () => undefined,
  );
  return result;
}

// Billing details share the same admission budget as telemetry.
export { readOperational as readManaged };
