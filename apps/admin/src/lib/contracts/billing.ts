import { z } from 'zod';
export const billingSubscriptionSchema = z.object({
  id: z.string().uuid(),
  organizationId: z.string().uuid(),
  name: z.string(),
  tier: z.enum(['free', 'pro']),
  period: z.string(),
  status: z.string(),
  providerStatus: z.string(),
  startedAt: z.string().nullable(),
  periodEnd: z.string().nullable(),
  nextBilledAt: z.string().nullable(),
  cancelAtPeriodEnd: z.boolean(),
  pendingPlan: z.string().nullable(),
  pendingPlanAt: z.string().nullable(),
  syncedAt: z.string().nullable(),
  hasProviderCustomer: z.boolean(),
  subscriptionId: z.string().nullable(),
  customerId: z.string().nullable(),
  pendingCommand: z.string().nullable(),
  checkoutPending: z.boolean(),
  version: z.string(),
  createdAt: z.string(),
  owners: z.array(
    z.object({
      id: z.string(),
      email: z.string().nullable(),
      firstName: z.string(),
      lastName: z.string(),
    }),
  ),
  ownersState: z.enum(['available', 'unavailable']),
  ownersTruncated: z.boolean(),
});
export const billingCommandSchema = z.object({
  id: z.string(),
  organizationId: z.string(),
  actorId: z.string(),
  action: z.string(),
  reason: z.string(),
  status: z.string(),
  providerId: z.string().nullable(),
  targetId: z.string().nullable(),
  period: z.string().nullable(),
  amountMinor: z.number().nullable(),
  currency: z.string().nullable(),
  createdAt: z.string(),
  completedAt: z.string().nullable(),
});
export const billingDetailSchema = z.object({
  subscription: billingSubscriptionSchema,
  commands: z.array(billingCommandSchema),
  events: z.array(z.object({ operation: z.string(), code: z.string(), createdAt: z.string() })),
});
export const orderSchema = z.object({
  id: z.string(),
  organizationId: z.string().nullable(),
  customerName: z.string(),
  customerEmail: z.string(),
  date: z.string(),
  number: z.string().nullable(),
  status: z.string(),
  paid: z.boolean(),
  currency: z.string(),
  subtotal: z.number(),
  discount: z.number(),
  tax: z.number(),
  total: z.number(),
  refunded: z.number(),
  refundableBase: z.number(),
  subscriptionId: z.string().nullable(),
  invoiceAvailable: z.boolean(),
});
export const ordersSchema = z.object({
  items: z.array(orderSchema),
  page: z.number(),
  pages: z.number(),
  total: z.number(),
  checkedAt: z.string(),
});
export const billingSettingsSchema = z.object({
  provider: z.string(),
  environment: z.string(),
  configured: z.boolean(),
  ordersReadAccess: z.enum(['available', 'missing_permission', 'unavailable', 'unconfigured']),
  subscriptionsReadAccess: z.enum([
    'available',
    'missing_permission',
    'unavailable',
    'unconfigured',
  ]),
  refundsReadAccess: z.enum(['available', 'missing_permission', 'unavailable', 'unconfigured']),
  webhookConfigured: z.boolean(),
  liveSalesEnabled: z.boolean(),
  webhookPath: z.string(),
  monthlyProductId: z.string(),
  annualProductId: z.string(),
  pendingCommands: z.number(),
  failedWebhooksLast24Hours: z.number(),
  lastWebhook: z.object({ code: z.string(), createdAt: z.string() }).nullable(),
  lastBillingEvent: z.object({ code: z.string(), createdAt: z.string() }).nullable(),
  checkedAt: z.string(),
});
const price = z.object({ amount: z.number(), currency: z.string() });
export const billingCatalogSchema = z.object({
  monthly: price,
  annual: price,
  checkedAt: z.string(),
});
export const billingProviderSchema = z.object({
  subscription: z
    .object({
      id: z.string(),
      status: z.string(),
      amount: z.number(),
      currency: z.string(),
      periodEnd: z.string().nullable(),
      cancelAtPeriodEnd: z.boolean(),
      period: z.string(),
      customerName: z.string(),
      customerEmail: z.string(),
    })
    .nullable(),
  checkedAt: z.string(),
});
export const billingQuoteSchema = z.object({
  token: z.string(),
  action: z.string(),
  period: z.string().nullable(),
  orderId: z.string().nullable(),
  amountMinor: z.number().nullable(),
  currency: z.string().nullable(),
  effectiveAt: z.string().nullable(),
  refundTaxCalculatedByProvider: z.boolean(),
  expiresAt: z.string(),
});
export type BillingSubscription = z.infer<typeof billingSubscriptionSchema>;
export type BillingOrder = z.infer<typeof orderSchema>;
export const billingCustomerSchema = z.object({
  customer: z
    .object({
      name: z.string(),
      email: z.string(),
      address: z.array(z.string()),
      tax_id: z.string().nullable(),
    })
    .nullable(),
  card: z
    .object({ brand: z.string(), last4: z.string(), month: z.number(), year: z.number() })
    .nullable(),
  methodsCount: z.number(),
});

export const billingWebhooksSchema = z.object({
  items: z.array(z.object({ id: z.string(), code: z.string(), createdAt: z.string() })),
  page: z.number(),
  pages: z.number(),
  total: z.number(),
});
