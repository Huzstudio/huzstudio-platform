import { z } from 'zod';
export type SupportData = Record<string, unknown>;
function normalize(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(normalize);
  if (value && typeof value === 'object')
    return Object.fromEntries(
      Object.entries(value).map(([key, v]) => [
        key.replace(/[A-Z]/g, (c) => '_' + c.toLowerCase()),
        normalize(v),
      ]),
    );
  return value;
}
export const objectSchema = z
  .record(z.string(), z.unknown())
  .transform((value) => normalize(value) as SupportData);
export const objectsSchema = z.array(objectSchema);
export const supportPageSchema = z.object({
  items: objectsSchema,
  count: z.number().optional(),
  page: z.number().optional(),
  page_size: z.number().optional(),
});
export const obj = (value: unknown): SupportData =>
  value && typeof value === 'object' && !Array.isArray(value) ? (value as SupportData) : {};
export const rows = (value: unknown): SupportData[] => (Array.isArray(value) ? value.map(obj) : []);
export const text = (value: unknown): string => (typeof value === 'string' ? value : '');
export const when = (value: unknown) =>
  value ? new Date(String(value)).toLocaleString('tr-TR', { timeZone: 'Europe/Istanbul' }) : '—';
export type SupportField = {
  key: string;
  label: string;
  type?:
    'text' | 'textarea' | 'number' | 'boolean' | 'select' | 'array' | 'object' | 'list' | 'asset';
  required?: boolean;
  choices?: string[];
  fields?: SupportField[];
  default?: unknown;
  max?: number;
  kind?: string;
};
export function initialValues(fields: SupportField[], input: SupportData): SupportData {
  return Object.fromEntries(
    fields.map((f) => [
      f.key,
      f.type === 'object'
        ? initialValues(f.fields ?? [], obj(input[f.key]))
        : f.type === 'array'
          ? rows(input[f.key]).map((x) => initialValues(f.fields ?? [], x))
          : (input[f.key] ??
            f.default ??
            (f.type === 'boolean' ? false : f.type === 'number' ? 0 : f.type === 'list' ? [] : '')),
    ]),
  );
}

export const supportWorkspaceSchema = objectSchema.refine(
  (data) =>
    typeof data.business_revision === 'string' && typeof obj(data.restaurant).id === 'string',
  'Invalid workspace response',
);
export const supportEditorSchema = objectSchema.refine(
  (data) => typeof data.source_token === 'string' && Array.isArray(obj(data.tree).categories),
  'Invalid editor response',
);
export const supportMenuSchema = objectSchema.refine(
  (data) =>
    typeof data.id === 'string' &&
    typeof data.updated_at === 'string' &&
    typeof data.name === 'string',
  'Invalid menu response',
);
