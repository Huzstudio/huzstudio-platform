export class AccountError extends Error {
  constructor(public status: number) {
    super(message(status));
  }
}
function message(status: number) {
  if (status === 401) return 'Oturumunuz sona erdi. Yeniden giriş yapın.';
  if (status === 412 || status === 428)
    return 'Bilgiler başka bir yerde değişti. Sayfayı yenileyip tekrar deneyin.';
  if (status === 429) return 'Çok fazla işlem yaptınız. Biraz bekleyip tekrar deneyin.';
  if (status === 503) return 'Hizmete şu anda ulaşılamıyor. Lütfen daha sonra tekrar deneyin.';
  if (status === 413) return 'Dosya boyutu en fazla 8 MB olabilir.';
  return 'Bilgileri kontrol edip tekrar deneyin.';
}
export async function accountFetch(path: string, method = 'GET', data?: unknown, etag?: string) {
  const response = await fetch('/api/account/' + path, {
    method,
    cache: 'no-store',
    credentials: 'same-origin',
    headers: {
      ...(method !== 'GET' ? { 'Content-Type': 'application/json', 'X-Account-Request': '1' } : {}),
      ...(etag ? { 'If-Match': etag } : {}),
    },
    body: method === 'GET' ? undefined : JSON.stringify(data ?? {}),
  });
  if (!response.ok) throw new AccountError(response.status);
  return response;
}
