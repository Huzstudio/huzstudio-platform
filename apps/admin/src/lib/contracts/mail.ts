import { z } from 'zod';
export const mailMessageSchema = z.object({
  id: z.string(),
  batchId: z.string().nullable(),
  userId: z.string(),
  recipient: z.string(),
  subject: z.string(),
  purpose: z.string(),
  status: z.string(),
  attempts: z.number(),
  createdAt: z.string(),
  nextAttemptAt: z.string(),
  expiresAt: z.string(),
  acceptedAt: z.string().nullable(),
  lastError: z.string().nullable(),
  version: z.string(),
  canManage: z.boolean(),
});
export const mailOverviewSchema = z.object({
  counts: z.array(z.object({ status: z.string(), count: z.number() })),
  transport: z.string(),
  retentionDays: z.number(),
  automaticPurposes: z.array(z.string()),
});
export const mailQueuedSchema = z.object({ batchId: z.string(), queued: z.number() });
export type MailMessage = z.infer<typeof mailMessageSchema>;
export const mailStatuses: Record<string, string> = {
  queued: 'Kuyrukta',
  retrying: 'Yeniden deneniyor',
  accepted: 'Taşıyıcı kabul etti',
  failed: 'Gönderilemedi',
  expired: 'Süresi doldu',
  cancelled: 'İptal edildi',
};
export const mailPurposes: Record<string, string> = {
  manual: 'Yönetici gönderimi',
  confirmation: 'E-posta onayı',
  'password-reset': 'Parola sıfırlama',
  'email-change': 'E-posta değişikliği',
};
export const mailErrors: Record<string, string> = {
  transport_unavailable: 'Gönderim taşıyıcısına ulaşılamadı veya istek kabul edilmedi.',
  recipient_ineligible:
    'Alıcı artık etkin, doğrulanmış bir hesap değil veya e-posta adresi değişti.',
  challenge_invalidated:
    'Doğrulama isteği artık geçerli değil. Kullanıcı yeni bir istek başlatmalı.',
};
