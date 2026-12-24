import { z } from 'zod';
export const profileSchema = z.object({
  firstName: z.string(),
  lastName: z.string(),
  birthDate: z.string().nullable(),
  countryId: z.number().int().positive().nullable(),
  administrativeAreaId: z.number().int().positive().nullable(),
  administrativeDistrictId: z.number().int().positive().nullable(),
  phoneNumber: z.string().nullable(),
});
export const userDetailSchema = z.object({
  id: z.string(),
  email: z.string().nullable(),
  emailConfirmed: z.boolean(),
  disabled: z.boolean(),
  profile: profileSchema.nullable(),
  legacyLocationNeedsReview: z.boolean(),
  version: z.string(),
});
export const organizationSchema = z.object({
  id: z.string(),
  name: z.string(),
  disabled: z.boolean(),
  version: z.string(),
  createdAt: z.string(),
});
export const memberSchema = z.object({
  organizationId: z.string(),
  userId: z.string(),
  role: z.enum(['Owner', 'Administrator', 'Member']),
});
export const organizationDetailSchema = z.object({
  organization: organizationSchema,
  members: z.array(memberSchema),
  products: z.array(z.string()),
});
export const productSchema = z.object({
  id: z.string(),
  name: z.string(),
  disabled: z.boolean(),
  version: z.string(),
});
export const productsSchema = z.array(productSchema);
export const mfaSchema = z.object({ enabled: z.boolean(), recoveryCodesLeft: z.number() });
export const mfaSetupSchema = z.object({
  sharedKey: z.string(),
  authenticatorUri: z.string(),
  expiresAt: z.string(),
});
export const recoveryCodesSchema = z.object({ recoveryCodes: z.array(z.string()).length(10) });
export type PublicUserDetail = z.infer<typeof userDetailSchema>;
export type OrganizationDetail = z.infer<typeof organizationDetailSchema>;
export type Product = z.infer<typeof productSchema>;
