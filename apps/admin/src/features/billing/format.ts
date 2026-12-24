export function date(value: string | null) {
  return value ? new Date(value).toLocaleString('tr-TR') : '—';
}
export function period(value: string) {
  return { free: 'Ücretsiz', monthly: 'Aylık', annual: 'Yıllık' }[value] ?? value;
}
export function status(value: string) {
  return (
    {
      active: 'Etkin',
      inactive: 'Etkin değil',
      none: 'Sağlayıcı kaydı yok',
      canceled: 'İptal edildi',
      past_due: 'Ödeme gecikti',
      unpaid: 'Ödenmedi',
      trialing: 'Deneme',
      paid: 'Ödendi',
      pending: 'Bekliyor',
      checked: 'Kontrol edildi',
      refunded: 'İade edildi',
      partially_refunded: 'Kısmen iade edildi',
      void: 'Geçersiz',
      draft: 'Taslak',
      completed: 'Tamamlandı',
      provider_pending: 'Sağlayıcı sonucu bekleniyor',
      unknown: 'Sonuç belirsiz — tekrar göndermeyin',
      rejected: 'Gönderilmedi / reddedildi',
    }[value] ?? value
  );
}
export const actions: Record<string, string> = {
  'cancel-renewal': 'Dönem sonunda yenilemeyi iptal et',
  renew: 'Otomatik yenilemeyi aç',
  'change-plan': 'Sonraki dönemin planını değiştir',
  refund: 'Ödeme iadesi',
  sync: 'Sağlayıcıyla eşitle',
  reconcile: 'Komut mutabakatı',
};
export function money(amount: number, currency: string) {
  const formatter = new Intl.NumberFormat('tr-TR', { style: 'currency', currency });
  return formatter.format(amount / 10 ** (formatter.resolvedOptions().maximumFractionDigits ?? 2));
}
export function minor(input: string, currency: string): number | null {
  const digits =
    new Intl.NumberFormat('tr-TR', { style: 'currency', currency }).resolvedOptions()
      .maximumFractionDigits ?? 2;
  const value = input.trim().replace(',', '.');
  if (!/^\d+(\.\d+)?$/.test(value)) return null;
  const [integer, fraction = ''] = value.split('.');
  if (fraction.length > digits) return null;
  const result = Number(
    BigInt(integer) * 10n ** BigInt(digits) + BigInt(fraction.padEnd(digits, '0') || '0'),
  );
  return Number.isSafeInteger(result) && result > 0 && result <= 2147483647 ? result : null;
}
