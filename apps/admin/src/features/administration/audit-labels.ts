export const auditTargetTypes = [
  { value: 'administrator', label: 'Yönetici' },
  { value: 'role', label: 'Rol' },
  { value: 'session', label: 'Yönetici oturumu' },
  { value: 'public_user', label: 'Genel kullanıcı' },
  { value: 'public_users', label: 'Genel kullanıcı dizini' },
  { value: 'organization', label: 'Organizasyon' },
  { value: 'product', label: 'Ürün' },
  { value: 'location', label: 'Lokasyon' },
  { value: 'mail', label: 'Mail' },
  { value: 'operations', label: 'Operasyon' },
  { value: 'dine_business', label: 'Dine işletmesi' },
  { value: 'dine_billing', label: 'Dine faturalandırma' },
  { value: 'dine_support', label: 'Dine destek' },
];

export const auditOutcomes = [
  { value: 'success', label: 'Başarılı', tone: 'success' },
  { value: 'recorded', label: 'Kaydedildi', tone: 'success' },
  { value: 'healthy', label: 'Sağlıklı', tone: 'success' },
  { value: 'pending', label: 'Beklemede', tone: 'info' },
  { value: 'denied', label: 'Reddedildi', tone: 'warning' },
  { value: 'rejected', label: 'İstek reddedildi', tone: 'warning' },
  { value: 'unknown_or_rejected', label: 'Belirsiz veya reddedildi', tone: 'warning' },
  { value: 'unavailable', label: 'Ulaşılamadı', tone: 'warning' },
  { value: 'unhealthy', label: 'Sağlıksız', tone: 'warning' },
] as const;

// Each link requires the same permission as the page it opens; ids the panel has no page for stay plain text.
const targetPages: Record<string, { path: string; permission: string }> = {
  administrator: { path: '/administrators/', permission: 'administration.administrators.read' },
  role: { path: '/roles/', permission: 'administration.roles.read' },
  public_user: { path: '/users/', permission: 'platform.users.read' },
  organization: { path: '/organizations/', permission: 'platform.organizations.read' },
  dine_support: { path: '/organizations/', permission: 'platform.organizations.read' },
  product: { path: '/products/', permission: 'platform.products.read' },
  location: { path: '/locations/', permission: 'platform.locations.read' },
  dine_business: { path: '/dine/businesses/', permission: 'products.dine.read' },
  dine_billing: { path: '/billing/subscriptions/', permission: 'products.dine.billing.read' },
};

export function auditTargetLabel(type: string) {
  return auditTargetTypes.find((option) => option.value === type)?.label ?? type;
}

export function auditOutcome(value: string) {
  return (
    auditOutcomes.find((option) => option.value === value) ?? {
      value,
      label: value,
      tone: 'warning' as const,
    }
  );
}

export function auditTargetHref(type: string, id: string | null, permissions: string[]) {
  const page = targetPages[type];
  return id && page && permissions.includes(page.permission)
    ? page.path + encodeURIComponent(id)
    : null;
}

export function auditActorHref(id: string | null, permissions: string[]) {
  return id && permissions.includes('administration.administrators.read')
    ? '/administrators/' + encodeURIComponent(id)
    : null;
}
