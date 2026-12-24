import { z } from 'zod';
export const catalogProductsSchema = z.object({
  items: z.array(
    z.object({
      id: z.string().uuid(),
      period: z.enum(['monthly', 'annual']),
      name: z.string(),
      description: z.string(),
      amount: z.number().int(),
      currency: z.string(),
    }),
  ),
  checkedAt: z.string(),
});
export type CatalogProduct = z.infer<typeof catalogProductsSchema>['items'][number];
export const catalogDiscountSchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
  code: z.string().nullable(),
  type: z.enum(['fixed', 'percentage']),
  basis_points: z.number().nullable(),
  amounts: z.record(z.string(), z.number()).nullable(),
  amount: z.number().nullable(),
  currency: z.string().nullable(),
  duration: z.enum(['once', 'forever', 'repeating']),
  duration_in_months: z.number().nullable(),
  starts_at: z.string().nullable(),
  ends_at: z.string().nullable(),
  max_redemptions: z.number().nullable(),
  max_redemptions_per_customer: z.number().nullable(),
  redemptions_count: z.number(),
  periods: z.array(z.enum(['monthly', 'annual'])),
});
export type CatalogDiscount = z.infer<typeof catalogDiscountSchema>;
export const catalogDiscountsSchema = z.object({
  items: z.array(catalogDiscountSchema),
  page: z.number(),
  pages: z.number(),
  checkedAt: z.string(),
});
export const catalogCommandSchema = z.object({
  id: z.string().uuid(),
  actor: z.string(),
  action: z.string(),
  targetId: z.string().nullable(),
  period: z.string().nullable(),
  reason: z.string(),
  status: z.string(),
  providerId: z.string().nullable(),
  createdAt: z.string(),
  completedAt: z.string().nullable(),
});
export const catalogHistorySchema = z.object({
  items: z.array(catalogCommandSchema),
  page: z.number(),
  pages: z.number(),
  pending: z.boolean(),
});
export const catalogQuoteSchema = z.object({
  token: z.string(),
  action: z.string(),
  before: z.record(z.string(), z.unknown()).nullable(),
  after: z.record(z.string(), z.unknown()),
  expiresAt: z.string(),
});
export type CatalogDraft = {
  action: string;
  targetId?: string;
  period?: string;
  name?: string;
  description?: string;
  amountMinor?: number;
  type?: string;
  basisPoints?: number;
  duration?: string;
  durationInMonths?: number;
  code?: string;
  periods?: string[];
  maxRedemptions?: number | null;
  maxRedemptionsPerCustomer?: number | null;
  startsAt?: string | null;
  endsAt?: string | null;
};
