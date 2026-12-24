# Geliştirme sözleşmesi

Önce README.md ve docs/architecture.md oku. UI değişikliğinde docs/ui-standard.md belgesinin
tamamını oku ve zorunlu tasarım standardı olarak uygula. Next.js App Router/TypeScript ve Kumo kullan.
Tasarım tokenları ve Kumo bileşenleri görünümün sahibidir; iş akışları features/ altında tutulur.
Her bileşeni ayrı dosyada, bütün uygulama kaynaklarını src/ altında sorumluluk klasörlerinde tut.
Backend adresleri/sırlar server-only olur. Genel kullanıcı/admin oturumlarını birleştirme.
BFF sadece açık izinli endpoint'leri çağırır; keyfi proxy, DB erişimi ve sahte veri ekleme.
Yeni backend özelliğinde yönetim görünümü/izin/audit/gizlilik sözleşmesini birlikte değerlendir.
Henüz olmayan API'yi çalışan işlem gibi sunma. Hassas veri/token/cookie loglama.
Kontroller: npm ci, npm audit, npm run lint, npm run typecheck, npm test, npm run build,
npm run format:check ve gerçek backend/browser doğrulaması. Docker doğrulanmadıysa belirt.

## Görsel yön

Kullanıcı Cloudflare dashboard görünümünü istedi: Kumo kullanımı özel bir dashboard tasarlamak
anlamına gelmez. Resmi Sidebar, PageHeader/ResourceListPage blokları, LayerCard/Table ve semantik
tokenları temel al. Özel renk paleti, promosyon kartları, büyük ikon kutuları ve bölünmüş hero
login tasarlama. Marka Huzstudio olarak kalır; Cloudflare logosu veya çalışmayan ürün kontrolleri ekleme.
