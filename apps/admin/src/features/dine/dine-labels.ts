export const issueLabels: Record<string, string> = {
  onboarding_incomplete: 'İşletme kurulumu tamamlanmadı',
  no_published_menu: 'Yayınlanmış menü kaydı yok',
  no_active_domain: 'Etkin yayın adresi kaydı yok',
  custom_domain_pending: 'Özel domain doğrulaması bekliyor',
  payment_attention: 'Ödeme durumunu kontrol edin',
};
export function issueLabel(code: string) {
  return issueLabels[code] ?? code;
}
export function planLabel(plan: string) {
  return { free: 'Ücretsiz', monthly: 'Aylık', annual: 'Yıllık' }[plan] ?? plan;
}
export function subscriptionLabel(status: string) {
  return (
    {
      active: 'Etkin',
      canceled: 'İptal edildi',
      past_due: 'Ödeme gecikti',
      unpaid: 'Ödenmedi',
      trialing: 'Deneme',
      unknown: 'Bilinmiyor',
    }[status] ?? status
  );
}
