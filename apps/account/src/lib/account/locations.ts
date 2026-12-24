export type LocationEntry = { id: number; name: string; countryCode: string; level: number };

export async function lookupLocation(path: string, signal?: AbortSignal) {
  const response = await fetch('/api/locations' + path, { cache: 'no-store', signal });
  if (!response.ok) throw new Error('Konum listesi yüklenemedi. Lütfen tekrar deneyin.');
  return response.json();
}

export async function listLocations(
  level: number,
  parentId?: number | null,
  countryCode?: string,
  signal?: AbortSignal,
): Promise<LocationEntry[]> {
  const params = new URLSearchParams({ kind: level === 0 ? 'country' : 'administrative' });
  if (parentId) params.set('parentId', String(parentId));
  if (countryCode) params.set('country', countryCode);
  const items = new Map<number, LocationEntry>();
  const cursors = new Set<string>();
  let after: string | null = null;
  do {
    if (after) params.set('after', after);
    const result = await lookupLocation('?' + params, signal);
    for (const entry of result.items as LocationEntry[]) {
      if (entry.level === level) items.set(entry.id, entry);
    }
    after = result.nextCursor ?? null;
    if (after && cursors.has(after)) throw new Error('Konum listesi tamamlanamadı.');
    if (after) cursors.add(after);
  } while (after);
  const collator = new Intl.Collator('tr', { sensitivity: 'base' });
  return [...items.values()].sort((a, b) => collator.compare(a.name, b.name) || a.id - b.id);
}
