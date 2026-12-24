import type { SupportField as F } from './support-contracts';
const field = (
  key: string,
  label: string,
  type: F['type'] = 'text',
  extra: Partial<F> = {},
): F => ({ key, label, type, ...extra });
export const businessFields: F[] = [
  field('company_name', 'İşletme adı', 'text', { required: true }),
  field('company_title', 'Kısa başlık'),
  field('company_description', 'Açıklama', 'textarea'),
  field('company_address', 'Adres', 'textarea'),
  field('contact_phone', 'Telefon'),
  field('contact_email', 'E-posta'),
  field('map_url', 'Google Maps bağlantısı'),
  field('working_hours', 'Çalışma saatleri açıklaması'),
  field('logo_key', 'Logo görseli', 'asset', { kind: 'logo' }),
  field('cover_key', 'Kapak görseli', 'asset', { kind: 'cover' }),
  field('social_links', 'Sosyal bağlantı', 'array', {
    max: 20,
    fields: [
      field('platform', 'Platform', 'select', {
        choices: [
          'Instagram',
          'Facebook',
          'LinkedIn',
          'X',
          'Threads',
          'WhatsApp',
          'İnternet adresi',
          'YouTube',
          'TikTok',
          'Telegram',
          'Pinterest',
          'Google Maps',
          'Snapchat',
          'Discord',
          'Diğer',
        ],
        default: 'Instagram',
      }),
      field('url', 'Bağlantı'),
    ],
  }),
  field('opening_hours', 'Günlük çalışma saati', 'array', {
    max: 7,
    fields: [
      field('day', 'Gün (0=Pazar, 6=Cumartesi)', 'number'),
      field('closed', 'Kapalı', 'boolean'),
      field('all_day', '24 saat açık', 'boolean'),
      field('opens', 'Açılış (09:00)'),
      field('closes', 'Kapanış (22:00)'),
    ],
  }),
  field('special_closures', 'Özel kapalı gün', 'array', {
    max: 50,
    fields: [field('date', 'Tarih (YYYY-AA-GG)'), field('reason', 'Açıklama')],
  }),
];
export const menuFields: F[] = [
  field('name', 'Menü adı', 'text', { required: true }),
  field('description', 'Menü açıklaması', 'textarea'),
  field('currency', 'Para birimi', 'text', { default: 'TRY' }),
  field('is_active', 'Etkin', 'boolean', { default: true }),
  field('sort_order', 'Sıra', 'number'),
];
export const categoryFields: F[] = [
  field('name', 'Kategori adı', 'text', { required: true }),
  field('description', 'Kategori açıklaması', 'textarea'),
  field('is_visible', 'Görünür', 'boolean', { default: true }),
];
export const productFields: F[] = [
  field('name', 'Ürün adı', 'text', { required: true }),
  field('description', 'Ürün açıklaması', 'textarea'),
  field('price_minor', 'Fiyat (kuruş; 12500 = 125 TL)', 'number'),
  field('image_key', 'Ürün görseli', 'asset', { kind: 'product' }),
  field('ingredients', 'İçindekiler', 'textarea'),
  field('allergens', 'Alerjenler (virgülle ayırın)', 'list'),
  field('tags', 'Etiketler (vegan, vegetarian, spicy, gluten_free)', 'list'),
  field('is_visible', 'Görünür', 'boolean', { default: true }),
  field('is_available', 'Mevcut', 'boolean', { default: true }),
  field('is_featured', 'Öne çıkan', 'boolean'),
  field('option_groups', 'Seçenek grubu', 'array', {
    max: 20,
    fields: [
      field('name', 'Grup adı', 'text', { required: true }),
      field('kind', 'Tür', 'select', { choices: ['portion', 'addon'], default: 'addon' }),
      field('min_selections', 'En az seçim', 'number'),
      field('max_selections', 'En fazla seçim', 'number', { default: 1 }),
      field('sort_order', 'Sıra', 'number'),
      field('options', 'Seçenek', 'array', {
        max: 30,
        fields: [
          field('name', 'Seçenek adı', 'text', { required: true }),
          field('price_minor', 'Fiyat (kuruş)', 'number'),
          field('is_available', 'Mevcut', 'boolean', { default: true }),
        ],
      }),
    ],
  }),
];
export const experienceFields: F[] = [
  field('template', 'Menü şablonu', 'select', {
    choices: [
      'classic',
      'market',
      'brunch',
      'pastel',
      'columns',
      'ledger',
      'editorial',
      'bistro',
      'garden',
      'bahce',
    ],
    default: 'classic',
  }),
  field('brand_color', 'Marka rengi (#17653e)', 'text', { default: '#17653e' }),
  field('theme', 'Tema', 'select', { choices: ['light', 'dark'], default: 'light' }),
  field('layout', 'Yerleşim', 'select', { choices: ['cards', 'list'], default: 'cards' }),
  field('template_images', 'Şablon görsellerini göster', 'boolean', { default: true }),
  field('default_language', 'Varsayılan dil', 'select', {
    choices: ['tr', 'en', 'de', 'ar'],
    default: 'tr',
  }),
  field('languages', 'Diller (tr, en, de, ar)', 'list', { default: ['tr'] }),
  field('timezone', 'Saat dilimi', 'text', { default: 'Europe/Istanbul' }),
  field('bahce', 'Bahçe şablonu', 'object', {
    fields: [
      field('accent_primary', 'Birinci renk', 'text', { default: '#fefe02' }),
      field('accent_secondary', 'İkinci renk', 'text', { default: '#ff00a8' }),
      ...['cover', 'logo', 'name', 'title', 'description', 'product_details'].map((x) =>
        field(
          'show_' + x,
          (
            {
              cover: 'Kapak',
              logo: 'Logo',
              name: 'Ad',
              title: 'Başlık',
              description: 'Açıklama',
              product_details: 'Ürün ayrıntıları',
            } as Record<string, string>
          )[x] + ' göster',
          'boolean',
          { default: x !== 'description' },
        ),
      ),
    ],
  }),
  field('windows', 'Yayın zaman aralığı', 'array', {
    max: 28,
    fields: [
      field('day', 'Gün (0=Pazar)', 'number'),
      field('start', 'Başlangıç (09:00)'),
      field('end', 'Bitiş (22:00)'),
    ],
  }),
  field('campaigns', 'Kampanya', 'array', {
    max: 100,
    fields: [
      field('product_id', 'Ürün kimliği'),
      field('label', 'Kampanya adı'),
      field('price_minor', 'Kampanya fiyatı (kuruş)', 'number'),
      field('starts_at', 'Başlangıç (2026-10-26T09:00:00+03:00)'),
      field('ends_at', 'Bitiş (2026-10-27T09:00:00+03:00)'),
    ],
  }),
];
