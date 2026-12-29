import {
  BuildingsIcon,
  ChartLineIcon,
  CreditCardIcon,
  DevicesIcon,
  EnvelopeIcon,
  FingerprintIcon,
  GlobeIcon,
  HouseIcon,
  ListChecksIcon,
  ReceiptIcon,
  ShieldCheckIcon,
  StackIcon,
  StorefrontIcon,
  UserCircleGearIcon,
  UsersIcon,
} from '@phosphor-icons/react';

export const navigationGroups = [
  {
    title: 'Genel',
    items: [
      {
        href: '/studio',
        title: 'Web sitesi',
        icon: GlobeIcon,
        permission: 'platform.studio.manage',
      },
      {
        href: '/',
        title: 'Genel bakış',
        icon: HouseIcon,
        permission: 'administration.overview.read',
      },
    ],
  },
  {
    title: 'Kimlik ve erişim',
    items: [
      {
        href: '/users',
        title: 'Genel kullanıcılar',
        icon: UsersIcon,
        permission: 'platform.users.read',
      },
      {
        href: '/administrators',
        title: 'Yöneticiler',
        icon: UserCircleGearIcon,
        permission: 'administration.administrators.read',
      },
      {
        href: '/roles',
        title: 'Roller ve izinler',
        icon: ShieldCheckIcon,
        permission: 'administration.roles.read',
      },
      { href: '/sessions', title: 'Oturumlarım', icon: DevicesIcon, permission: null },
      { href: '/security', title: 'İki adımlı doğrulama', icon: FingerprintIcon, permission: null },
    ],
  },
  {
    title: 'Platform',
    items: [
      {
        href: '/organizations',
        title: 'Organizasyonlar',
        icon: BuildingsIcon,
        permission: 'platform.organizations.read',
      },
      {
        href: '/products',
        title: 'Ürün kataloğu',
        icon: StackIcon,
        permission: 'platform.products.read',
      },
      {
        href: '/locations',
        title: 'Lokasyon kataloğu',
        icon: GlobeIcon,
        permission: 'platform.locations.read',
      },
      {
        href: '/capabilities',
        title: 'Platform yetenekleri',
        icon: ListChecksIcon,
        permission: 'administration.overview.read',
      },
      {
        href: '/mail',
        title: 'Mail merkezi',
        icon: EnvelopeIcon,
        permission: 'platform.mail.read',
      },
    ],
  },
  {
    title: 'Dine',
    items: [
      {
        href: '/dine/businesses',
        title: 'Dine işletmeleri',
        icon: StorefrontIcon,
        permission: 'products.dine.read',
      },
      {
        href: '/dine/issues',
        title: 'Dine sorunları',
        icon: ListChecksIcon,
        permission: 'products.dine.read',
      },
      {
        href: '/dine/visits',
        title: 'Menü ziyaretleri',
        icon: ChartLineIcon,
        permission: 'products.dine.visits.read',
      },
      {
        href: '/billing/subscriptions',
        title: 'Abonelikler',
        icon: CreditCardIcon,
        permission: 'products.dine.billing.read',
      },
      {
        href: '/billing/orders',
        title: 'Ödemeler ve iadeler',
        icon: ReceiptIcon,
        permission: 'products.dine.billing.read',
      },
      {
        href: '/billing/products',
        title: 'Ürünler ve fiyatlar',
        icon: CreditCardIcon,
        permission: 'products.dine.billing.read',
      },
      {
        href: '/billing/discounts',
        title: 'İndirim kuponları',
        icon: ReceiptIcon,
        permission: 'products.dine.billing.read',
      },
      {
        href: '/billing/catalog-history',
        title: 'Katalog işlem geçmişi',
        icon: ListChecksIcon,
        permission: 'products.dine.billing.read',
      },
      {
        href: '/billing/settings',
        title: 'Ödeme altyapısı',
        icon: GlobeIcon,
        permission: 'products.dine.billing.read',
      },
    ],
  },
  {
    title: 'İşletim ve denetim',
    items: [
      {
        href: '/site-visits',
        title: 'Site ziyaretleri',
        icon: GlobeIcon,
        permission: 'platform.site-visits.read',
      },
      {
        href: '/operations',
        title: 'Operasyon',
        icon: ChartLineIcon,
        permission: 'platform.operations.read',
      },
      {
        href: '/audit',
        title: 'Denetim kayıtları',
        icon: ListChecksIcon,
        permission: 'administration.audit.read',
      },
    ],
  },
] as const;
