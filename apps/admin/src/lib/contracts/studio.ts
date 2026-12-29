import { z } from 'zod';
export const studioSchema = z.object({
  updatedAt: z.string().nullable(),
  fields: z.array(z.object({ key: z.string(), original: z.string(), value: z.string() })),
});
export type StudioField = z.infer<typeof studioSchema>['fields'][number];
