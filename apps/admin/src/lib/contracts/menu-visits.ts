import { z } from 'zod';
export const menuVisitSchema = z.object({
  id: z.string().uuid(),
  businessName: z.string(),
  restaurantId: z.string().uuid(),
  menuId: z.string().uuid(),
  visitor: z.string(),
  hostname: z.string(),
  device: z.string(),
  browser: z.string(),
  os: z.string(),
  createdAt: z.string(),
  menu: z.string().nullable(),
  visitorCount: z.number().int(),
});
export const menuVisitTotalSchema = z.object({
  businessName: z.string(),
  restaurantId: z.string().uuid(),
  menuId: z.string().uuid(),
  count: z.number().int(),
  lastVisitedAt: z.string().nullable(),
  visitorCount: z.number().int().nonnegative(),
  menu: z.string().nullable(),
});
