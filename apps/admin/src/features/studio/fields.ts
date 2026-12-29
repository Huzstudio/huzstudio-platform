const products = ['Payhuz', 'NetMetric', 'Suna', 'Dine'];
const groups: [RegExp, string][] = [
  [
    /^copy\.(title|intro|talk|explore|news|more|headline|summary|latest|dineUpdate|preview|update|featured)/,
    'Ana sayfa',
  ],
  [/^site\.gallery|^discovery\.(title|controls|icons|type)/, 'Kart galerisi'],
  [/^images\./, 'Görseller ve logolar'],
  [/^links\./, 'Dış bağlantılar'],
  [
    /^site\.email|^discovery\.(contact|message)|^pages\.(to|topic|body|placeholder|send)/,
    'İletişim',
  ],
  [/^pages\.(company|work|steps)/, 'Şirket'],
  [/^discovery\.(faq|questions)|^pages\.faq/, 'Sık sorulan sorular'],
  [/^discovery\.|^pages\.|^site\.commands/, 'Geliştiriciler ve kaynaklar'],
  [/^copy\.(labels|collection|visit|learn|example|heading)|^site\.names/, 'Ürün kataloğu'],
  [/^copy\.(sample|template|theme|color)|^menu\.|^site\.restaurant/, 'Ürün demoları'],
  [/^site\./, 'Marka ve sayfa başlığı'],
];
const labels: Record<string, string> = {
  nav: 'Menü',
  title: 'Başlık',
  talk: 'İletişim düğmesi',
  intro: 'Tanıtım',
  news: 'Duyuru',
  more: 'İncele bağlantısı',
  labels: 'Ürün özeti',
  heading: 'Ürünler başlığı',
  explore: 'Ürünler düğmesi',
  latest: 'Gelişmeler başlığı',
  dineUpdate: 'Dine güncellemesi',
  headline: 'Öne çıkan yazı',
  summary: 'Özet',
  gallery: 'Kart etiketi',
  controls: 'Galeri oku',
  type: 'Tipografi etiketi',
  typeTitle: 'Tipografi başlığı',
  icons: 'Simge etiketi',
  iconsTitle: 'Simge başlığı',
  resources: 'Kaynaklar',
  guides: 'Rehber',
  descriptions: 'Rehber açıklaması',
  faq: 'SSS başlığı',
  contact: 'İletişim başlığı',
  message: 'İletişim metni',
  email: 'E-posta adresi',
  brand: 'Marka adı',
  names: 'Ürün adı',
  commands: 'Kurulum komutu',
  sample: 'Demo etiketi',
  restaurant: 'Restoran adı',
  dev: 'Geliştiriciler başlığı',
  company: 'Şirket başlığı',
  work: 'Çalışma süreci',
  to: 'Alıcı',
  topic: 'Konu',
  topics: 'Konu seçeneği',
  body: 'Mesaj',
  placeholder: 'Mesaj ipucu',
  send: 'Gönderme düğmesi',
  faqGroups: 'SSS grubu',
  library: 'Kaynaklar açıklaması',
  copy: 'Kopyala düğmesi',
  copied: 'Kopyalama bildirimi',
  failed: 'Hata bildirimi',
  try: 'Örnekler',
  all: 'Tümü',
  find: 'Arama',
  empty: 'Boş arama',
  top: 'Başa dön',
  menu: 'Menü',
  close: 'Kapat',
  pause: 'Duraklat',
  resume: 'Devam et',
  blog: 'Blog',
  read: 'Okuma bağlantısı',
  visit: 'Ürün bağlantısı',
  learn: 'Detay bağlantısı',
  example: 'Örnek',
  source: 'Kod bağlantısı',
  theme: 'Tema',
  color: 'Renk',
  template: 'Şablon',
  featured: 'Öne çıkan',
  design: 'Tasarım etiketi',
  engineering: 'Mühendislik etiketi',
  update: 'Güncelleme etiketi',
  preview: 'Önizleme',
  collection: 'Katalog başlığı',
  opensource: 'Açık kaynak',
  quick: 'Hızlı başlangıç',
  install: 'Kurulum',
};
export function describe(key: string) {
  const [root, name, index, part] = key.split('.');
  if (root === 'tech')
    return {
      group: 'Teknoloji kartları',
      label:
        name +
        ' · ' +
        ({ href: 'Bağlantı', label: 'Ad', title: 'Açıklama', image: 'Görsel (HTTPS)' }[index] ??
          index),
    };
  if (root === 'site' && name === 'labels')
    return { group: 'Menü ve arayüz', label: 'Marka etiketi · ' + (+index + 1) };
  if (root === 'extra')
    return name === 'faq'
      ? { group: 'Ek sorular', label: 'Soru' }
      : { group: 'Ek yazılar', label: 'Yazı' };
  if (root === 'notes')
    return {
      group: 'Blog · ' + products[+name],
      label: [
        'Başlık',
        'Giriş',
        'İlk ara başlık',
        'İlk paragraf',
        'İkinci ara başlık',
        'İkinci paragraf',
      ][+index],
    };
  if (name === 'stories')
    return {
      group: 'Ürün · ' + products[+index],
      label: [
        'Başlık',
        'Tanıtım',
        '1. özellik',
        '1. açıklama',
        '2. özellik',
        '2. açıklama',
        '3. özellik',
        '3. açıklama',
      ][+part],
    };
  const group = groups.find(([pattern]) => pattern.test(key))?.[1] ?? 'Menü ve arayüz';
  let label = labels[name] ?? name;
  if (root === 'images') label = key.slice(8);
  else if (root === 'menu') label = 'Menü metni ' + (+name + 1);
  else if (name === 'questions') label = +index + 1 + '. ' + (part === '0' ? 'soru' : 'yanıt');
  else if (name === 'steps')
    label = +index + 1 + '. adım · ' + (part === '0' ? 'başlık' : 'açıklama');
  else if (index)
    label +=
      ' · ' + (Number.isNaN(+index) ? index : name === 'labels' ? products[+index] : +index + 1);
  return { group, label };
}
export function valid(key: string, value: string, original: string): boolean {
  if (value === original) return true;
  if (!value.trim() || value.length > 2000) return false;
  if (key.startsWith('extra.')) {
    try {
      const parts = JSON.parse(value);
      return (
        Array.isArray(parts) &&
        parts.length === 3 &&
        parts.every((v) => typeof v === 'string') &&
        !!parts[0].trim() &&
        parts[0].length <= 160 &&
        !!parts[1].trim() &&
        (!parts[2] || (key.startsWith('extra.blog.') && valid('images.cover', parts[2], '')))
      );
    } catch {
      return false;
    }
  }
  if (key === 'site.email') return /^[^@\s?#%&]+@[^@\s?#%&]+$/.test(value);
  if (/^(images|links)\./.test(key) || /^tech\.\w+\.(image|href)$/.test(key)) {
    try {
      const url = new URL(value);
      return /^https:\/\//i.test(value) && !url.username && !url.password && !/[\s\\]/.test(value);
    } catch {
      return false;
    }
  }
  return true;
}
