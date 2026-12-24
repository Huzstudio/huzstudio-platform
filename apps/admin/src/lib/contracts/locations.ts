import { z } from 'zod';
export const locationSchema = z.object({
  id: z.number().int().positive(),
  name: z.string(),
  asciiName: z.string(),
  countryCode: z.string(),
  continentCode: z.string(),
  kind: z.enum(['country', 'administrative', 'locality']),
  level: z.number().int(),
  parentId: z.number().nullable(),
  ancestors: z.array(z.number()),
  latitude: z.number().nullable(),
  longitude: z.number().nullable(),
  sourceModified: z.string().nullable(),
  parentIncomplete: z.boolean(),
  disabled: z.boolean(),
  sourcePresent: z.boolean(),
  version: z.string(),
});
export const locationPageSchema = z.object({
  items: z.array(locationSchema),
  nextCursor: z.string().nullable(),
  snapshotId: z.string(),
  attribution: z.string(),
  sourceUrl: z.string(),
});
export const locationSourceSchema = z.object({
  source: z.string(),
  license: z.string(),
  sourceUrl: z.string(),
  importedAt: z.string(),
  count: z.number(),
  snapshotId: z.string(),
  manifest: z.object({
    counts: z.object({
      country: z.number(),
      administrative: z.number(),
      locality: z.number(),
      incompleteParents: z.number(),
    }),
    scope: z.string(),
    downloadedAt: z.string(),
  }),
});
export type Location = z.infer<typeof locationSchema>;
