# ADR-0047: Auth, Account ve Dine ortak uygulama dili

Durum: Kabul edildi. Tarih: 28 Ekim 2026.

Kullanıcı dil yönetiminin Dine'dan Account'a taşınmasını ve IP ülkesine göre otomatik seçimi istedi.

- Public Identity API kullanıcının `auto | tr | en | ru` tercihini mevcut Identity user-claims tablosunda
  `huzstudio:application-language` anahtarıyla sahiplenir. Bu yalnızca görüntüleme tercihidir;
  protokol tokenlarına veya yetkilendirme rollerine eklenmez. Yeni schema/migration gerekmez.
- GET `/auth/v1/preferences/language` public cookie, profile/account bearer veya dar Dine scope/audience
  ile yalnız kendi tercihini okur. PUT yalnız account bearer veya cookie+CSRF kabul eder. Kullanıcı kimliği
  gövdeden alınmaz; yazmalar kullanıcı satır kilidiyle serileştirilir. Başarılı yazma oturumları iptal etmez.
- Auth, Account ve Dine her sunucu render'ında merkezi tercihi okur. Account seçimi cihazlar ve ürünler
  arasında geçerlidir. Dine işletmesindeki eski `dine_locale` kişisel tercih sayılmaz.
- Ortak `@huzstudio/i18n` 0.2.0 Building Blocks paketinde saf seçim ve React context sağlar.
  Tüketiciler sürümlü tarball ve npm lock kullanır; uygulama sözlükleri uygulamalara aittir.
- Öncelik explicit hesap dili → IP ülkesi → tarayıcı `Accept-Language` → İngilizce.
  Mevcut uygulama dilleri tr/en/ru'dur. TR Türkçe, RU Rusça; diğer geçerli ISO ülkeleri desteklenen genel dil İngilizce.
  Ülke yoksa/XX/T1/geçersizse ağırlıklı tarayıcı tercihi kullanılır. `auto` her istekte yeniden çözülür.
- IP ülke bilgisi Cloudflare `CF-IPCountry` ingress bilgisinden gelir; IP saklanmaz ve üçüncü taraf
  geolocation isteği yapılmaz. Origin Cloudflare tunnel/erişim sınırında tutulur; header güvenlik girdisi değildir.
  Ülke header'ı yoksa tarayıcı fallback'i otomatik işler.
- Dine ayarları dil bağlantısını kaldırır; eski adres Account `/language` sayfasına yönlenir.
  Anonim Dine tanıtım dili seçimi ayrı yerel ziyaretçi tercihi olarak kalır; girişli hesap tercihini ezmez.
  Restoran müşteri menüsü ve menü içerik çevirileri bu karardan bağımsızdır.

Dağıtım sırası: önce backend endpoint'i, ardından üç frontend. Ortak cookie/credential paylaşımı yoktur.

28 Ekim canlı dağıtım doğrulaması: DNS-only origin'lerde Cloudflare başlığı
bulunmadığından ADR-0048 yerel Nginx ülke eşlemesini ekler. Uygulama adaptörünün
mevcut başlık adı korunur; üretimde değer origin tarafından hesaplanır. Yukarıdaki
Cloudflare ingress şartı bu topoloji için ADR-0048 ile tamamlanmıştır.

28 Ekim Rusça desteği: `auto | tr | en | ru` kabul edilir. Ortak paket 0.2.0'dır;
RU ülkesi Rusçaya eşlenir, ülke bulunamazsa ağırlıklı tarayıcı dili Rusçayı da seçebilir.
Diğer ülke eşlemeleri ve hesap tercihinin önceliği korunur. Kullanıcının sağladığı üç
sözlük Auth, Account ve Dine uygulamalarında tr/en/ru olarak kullanılır.
