import { z } from 'zod';
export const administratorSchema = z.object({
  id: z.string(),
  email: z.string().nullable(),
  firstName: z.string(),
  lastName: z.string(),
  isRoot: z.boolean(),
  disabled: z.boolean(),
  emailConfirmed: z.boolean(),
  roleIds: z.array(z.string()),
  createdAt: z.string(),
  version: z.string(),
});
export const roleSchema = z.object({
  id: z.string(),
  name: z.string(),
  description: z.string(),
  isBuiltIn: z.boolean(),
  permissions: z.array(z.string()),
  version: z.string(),
});
export const meSchema = z.object({
  administrator: administratorSchema,
  permissions: z.array(z.string()),
  sessionId: z.string(),
});
export const publicUserSchema = z.object({
  id: z.string(),
  email: z.string().nullable(),
  firstName: z.string(),
  lastName: z.string(),
  emailConfirmed: z.boolean(),
  disabled: z.boolean(),
});
export const auditSchema = z.object({
  id: z.string(),
  actorId: z.string().nullable(),
  targetType: z.string(),
  targetId: z.string().nullable(),
  event: z.string(),
  outcome: z.string(),
  occurredAt: z.string(),
});
export const capabilitySchema = z.object({
  id: z.string(),
  name: z.string(),
  backendState: z.string(),
  panelState: z.string(),
  managementState: z.string(),
  apiPaths: z.array(z.string()),
});
export const permissionSchema = z.object({ id: z.string(), description: z.string() });
export const sessionSchema = z.object({
  id: z.string(),
  createdAt: z.string(),
  lastSeenAt: z.string(),
  expiresAt: z.string(),
});
export const overviewSchema = z.object({
  administrators: z.number(),
  pendingInvitations: z.number(),
  disabledAdministrators: z.number(),
  roles: z.number(),
  activeSessions: z.number(),
});
export function pageSchema<T extends z.ZodType>(item: T) {
  return z.object({ items: z.array(item), nextCursor: z.string().nullable() });
}
export type Administrator = z.infer<typeof administratorSchema>;
export type Role = z.infer<typeof roleSchema>;
export type Me = z.infer<typeof meSchema>;
