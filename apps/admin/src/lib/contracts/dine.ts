import { z } from 'zod';
export const dineBusinessSchema = z.object({
  id: z.string().uuid(),
  organizationId: z.string().uuid(),
  name: z.string(),
  onboardingCompleted: z.boolean(),
  plan: z.string(),
  subscriptionStatus: z.string(),
  menuCount: z.number().int(),
  publishedMenuCount: z.number().int(),
  subdomain: z.string().nullable(),
  subdomainActive: z.boolean(),
  customDomain: z.string().nullable(),
  domainStatus: z.string().nullable(),
  createdAt: z.string(),
  issues: z.array(z.string()),
});
export const dineDetailSchema = z.object({
  business: dineBusinessSchema,
  menus: z.array(
    z.object({
      id: z.string(),
      name: z.string(),
      isActive: z.boolean(),
      categoryCount: z.number(),
      productCount: z.number(),
      menuReady: z.boolean(),
      updatedAt: z.string(),
    }),
  ),
  publications: z.array(
    z.object({
      menuId: z.string(),
      isPublished: z.boolean(),
      revision: z.number(),
      publishedAt: z.string(),
    }),
  ),
  menusTruncated: z.boolean(),
  publicationsTruncated: z.boolean(),
  assetCount: z.number(),
  backupCount: z.number(),
});
