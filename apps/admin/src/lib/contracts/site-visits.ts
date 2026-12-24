import { z } from 'zod';
export const siteVisitSchema = z.object({
  id: z.string().uuid(),
  site: z.enum(['auth', 'account', 'dine']),
  ipAddress: z.string(),
  countryCode: z
    .string()
    .regex(/^[A-Z]{2}$/)
    .nullable()
    .optional()
    .default(null),
  route: z.string(),
  browser: z.string(),
  device: z.string(),
  createdAt: z.string(),
});
