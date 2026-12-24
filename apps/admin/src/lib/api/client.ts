import type { z } from 'zod';
export class ApiError extends Error {
  constructor(public status: number) {
    super(
      status === 401
        ? 'Oturumunuz sona erdi. Yeniden giriş yapın.'
        : status === 403
          ? 'Bu işlem için yetkiniz bulunmuyor.'
          : status === 412
            ? 'Kayıt değişti. Sayfayı yenileyip tekrar deneyin.'
            : status === 429
              ? 'Çok fazla istek gönderildi. Biraz bekleyin.'
              : status === 400
                ? 'Bilgileri kontrol edin. Bağlantı veya doğrulama kodu geçersiz olabilir.'
                : status === 409
                  ? 'Bu kayıt zaten var veya kullanımda olduğu için değiştirilemiyor.'
                  : 'İşlem tamamlanamadı. Lütfen tekrar deneyin.',
    );
  }
}
export async function read<T>(
  path: string,
  schema: z.ZodType<T>,
  signal?: AbortSignal,
): Promise<T> {
  const response = await fetch('/api/' + path, {
    cache: 'no-store',
    credentials: 'same-origin',
    signal,
  });
  if (!response.ok) throw new ApiError(response.status);
  return schema.parse(await response.json());
}
export async function write(
  path: string,
  method: string,
  data?: unknown,
  etag?: string,
  turnstileToken?: string,
) {
  const csrf = await fetch('/api/admin-auth/v1/csrf', {
    cache: 'no-store',
    credentials: 'same-origin',
  });
  if (!csrf.ok) throw new ApiError(csrf.status);
  const { token } = await csrf.json();
  if (typeof token !== 'string') throw new Error('Doğrulama başlatılamadı.');
  const response = await fetch('/api/' + path, {
    method,
    credentials: 'same-origin',
    headers: {
      'Content-Type': 'application/json',
      'X-CSRF-Token': token,
      ...(turnstileToken ? { 'X-Turnstile-Token': turnstileToken } : {}),
      ...(etag ? { 'If-Match': etag.startsWith('"') ? etag : '"' + etag + '"' } : {}),
    },
    body: data === undefined ? undefined : JSON.stringify(data),
  });
  if (!response.ok) throw new ApiError(response.status);
  return response;
}
export function message(error: unknown): string {
  return error instanceof ApiError
    ? error.message
    : 'Servis yanıtı alınamadı. Lütfen tekrar deneyin.';
}

export async function readVersioned<T>(path: string, schema: z.ZodType<T>, signal?: AbortSignal) {
  const response = await fetch('/api/' + path, {
    cache: 'no-store',
    credentials: 'same-origin',
    signal,
  });
  if (!response.ok) throw new ApiError(response.status);
  const etag = response.headers.get('etag');
  if (!etag || !/^"[a-fA-F0-9]+"$/.test(etag)) throw new Error('Sürüm alınamadı.');
  return { data: schema.parse(await response.json()), etag };
}
