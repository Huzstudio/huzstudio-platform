# Huzstudio mimari sözleşmesi

> Historical workspace reference. See the [migration notes](../archive/README.md) for current ownership and rollout guidance.

Durum: Başlangıç sözleşmesi, sürüm 1. Tarih: 23 Ekim 2026.

Bu belge hedef mimariyi tanımlar; çalışan bir sistemin veya tamamlanmış bir geçişin beyanı değildir.
Sözleşme değişiklikleri ilgili karar kaydıyla birlikte aynı incelemede güncellenir.

## Amaç ve kapsam

Huzstudio, birden fazla ürünün ortak kullanıcı kimliği ve organizasyon altyapısını kullandığı
bir ürün ailesidir. Dine ilk üründür; Stay gelecekte eklenebilecek ürün örneğidir.
Yeni backend geliştirmelerinde .NET kullanılır. Servis sınırları iş sorumluluklarıyla belirlenir;
başlangıçta kaç ayrı uygulama veya süreç çalışacağı henüz kararlaştırılmamıştır.

Bu aşamada yalnızca mimari, sahiplik, repo düzeni ve karar süreci tanımlanır.
Kimlik sağlayıcısı, veri altyapısı, bulut, gateway ürünü ve mesajlaşma teknolojisi seçilmez.
Legacy Dine'ın mevcut Supabase kullanımı yeni platform için teknoloji kararı oluşturmaz.
Legacy projenin talimatları kendi deposunda geçerliliğini korur.

## Temel kurallar

- Huzstudio hesabı ürünlerden bağımsızdır; ürün başına ayrı parola sistemi kurulmaz.
- Kimlik doğrulama merkezidir; kaynak üzerindeki iş yetkisini kaynağın sahibi uygular.
- Bir ürüne giriş yapabilmek diğer ürüne erişim hakkı vermez.
- Ortak platform ürünlerin iş kurallarını ve verilerini sahiplenmez.
- Her veri kümesinin tek yazma sahibi vardır; başka servislerin tablolarına doğrudan erişilmez.
- Gateway iş kurallarının veya kullanıcı verilerinin sahibi değildir.
- Paylaşılan kod, servislerin domain modellerini birbirine bağlamaz.
- Yeni ürün eklemek mevcut ürünün kaynak koduna bağımlılık gerektirmemelidir.

## Sorumluluk sınırları

Buradaki sınırlar mantıksaldır; her satır ayrı mikroservis veya ayrı veritabanı gerektirmez.
Fiziksel ayrıştırma, dağıtım ve işletim ihtiyacıyla ayrı karar kaydında belirlenir.

| Alan                   | Sahip olduğu sorumluluk                                                               | Sınırı                                                   |
| ---------------------- | ------------------------------------------------------------------------------------- | -------------------------------------------------------- |
| Ana site               | Tanıtım, ürün keşfi ve yönlendirme                                                    | Kimlik sağlayıcısı veya ürün backend'i değildir          |
| Merkezi yönetim        | Platform ve bütün ürünler için operatör görünürlüğü ve yönetim                        | Ürün verisinin veya iş kurallarının sahibi değildir      |
| Ortak kimlik           | Kullanıcı kimliği, giriş, kimlik doğrulama yöntemleri ve merkezi oturum yaşam döngüsü | Restoran, otel ve ürün içi iş rolleri içermez            |
| Organizasyon ve erişim | Organizasyonlar, üyelikler, ürün erişim hakları ve organizasyon düzeyi roller         | Ürün içi kaynak izinlerini tek başına belirlemez         |
| API Gateway            | Dış API giriş noktası, yönlendirme ve ortak trafik politikaları                       | İş verisi tutmaz; servis yetki kontrolünün yerine geçmez |
| Dine                   | Restoran ve menü gibi Dine iş alanları, ürün verileri ve kaynak izinleri              | Parola veya ortak hesap yönetmez                         |
| Stay                   | İleride tanımlanacak konaklama iş alanları ve kaynak izinleri                         | Dine veri modelini devralmaz                             |
| Design System          | Ortak tasarım tokenları ve bileşen sözleşmeleri                                       | İş kuralları veya backend domain modelleri içermez       |

## Kullanıcı, organizasyon ve ürün ilişkisi

- **Kullanıcı:** Ürünler arasında değişmeyen platform kimliği. E-posta, kalıcı kimlik anahtarı değildir.
- **Organizasyon:** Müşteri/işletme sınırı; veri ve erişim izolasyonunun temel bağlamıdır.
- **Üyelik:** Kullanıcı ile organizasyon ilişkisi. Bir kullanıcı birden fazla organizasyona üye olabilir.
- **Ürün erişimi:** Organizasyonun belirli bir ürünü kullanma hakkı. Ticari abonelik modeli ayrıca kararlaştırılır.
- **Ürün yetkisi:** Kullanıcının ilgili ürün ve kaynak üzerinde yapabildiği işlemler.

Örnek: Aynı kullanıcı A organizasyonunda Dine yöneticisi, B organizasyonunda Stay çalışanı olabilir.
A organizasyonundaki rolü B organizasyonuna taşınmaz. Restoran, şube ve otel gibi alt birimlerin
organizasyona nasıl bağlanacağı ilgili ürün tasarımında belirlenir.
Kişisel hesap, davet kabulü, organizasyon kapatma ve sahiplik devri akışları henüz tasarlanmamıştır.

## Ortak giriş ve güven sınırları

Hedef, merkezi kimlik üzerinden uygulamalar arası tek oturum açma deneyimidir (SSO).
Dine'da oturum açan kullanıcının Stay'de aynı kimliği kullanması beklenir; Stay erişimi ayrıca kontrol edilir.
OIDC/OAuth tabanlı standart entegrasyon hedeflenir; sağlayıcı ve istemci oturum modeli açık karardır.

Tüm alt alan adları için ortak bir cookie veya tüm API'lerde geçerli tek token zorunluluğu yoktur.
Token kapsamı, hedef API, oturum süreleri ve çıkış davranışı kimlik tasarımında belirlenir.
Gateway arkasındaki servisler de erişim sınırlarını korur; dışarıdan gelen kullanıcı/organizasyon
başlıklarına doğrulama olmadan güvenilmez. Organizasyon kimliği tek başına erişim kanıtı değildir.

## Alan adları ve API sınırı

Aşağıdaki adresler hedef adlandırmadır; DNS, sertifika, servis veya endpoint oluşturmaz.

| Adres                        | Hedef sorumluluk                               |
| ---------------------------- | ---------------------------------------------- |
| `huzstudio.com`              | Ana site                                       |
| `admin.huzstudio.com`        | Merkezi Huzstudio yönetim paneli               |
| `auth.huzstudio.com`         | Kimlik doğrulama arayüzü için ayrılan adres    |
| `account.huzstudio.com`      | Hesap arayüzü için ayrılan bağımsız adres      |
| `api.huzstudio.com`          | Dış API Gateway                                |
| `api.huzstudio.com/auth`     | Kimlik alanına ayrılan API öneki               |
| `api.huzstudio.com/platform` | Organizasyon, üyelik ve ürün erişimi API öneki |
| `api.huzstudio.com/dine`     | Dine API öneki                                 |
| `api.huzstudio.com/stay`     | Gelecekteki Stay API öneki                     |
| `dine.huzstudio.com`         | Dine arayüzü                                   |
| `stay.huzstudio.com`         | Gelecekteki Stay arayüzü                       |

Kimlik sağlayıcısının issuer, discovery ve protokol endpoint adresleri sağlayıcı seçimiyle belirlenir;
`/auth` öneki protokol uçlarının kesin konumunu ifade etmez.
Yeni iş API'leri `/{alan}/v1/{kaynak}` düzenini ve [API sözleşmesini](api-contract.md) izler.
Tablodaki `/auth`, `/platform`, `/dine` ve `/stay` adresleri alan önekleridir; sürümsüz endpoint
vaadi değildir. Auth sağlayıcısının protokol uçları bu iş API sürümlemesinden ayrıdır.
Hata, doğrulama, sayfalama ve trace kuralları [ADR-0006](decisions/0006-http-api-contract.md)
ile kaydedilmiştir. Üretim major sürüm destek/sonlandırma süresi henüz açık karardır.
İlk Minimal API hata/trace uygulaması [ADR-0007](decisions/0007-aspnetcore-error-and-trace-package.md)
kapsamındadır; bütün API sözleşmesinin çalışır hale geldiği anlamına gelmez.

## Merkezi yönetim

`admin.huzstudio.com` üzerinden platform ve bütün alt ürünler tek noktadan izlenir ve yönetilir.
Panel kullanıcı/organizasyon/ürün erişimi, ürün yönetimi, servis sağlığı ve izinli operasyon
verilerini kapsayan hedef yönetim yüzeyidir. Her yetenek backend hazır olduğunda eklenir.
Platform yöneticisi ile müşteri organizasyonu yöneticisi farklı yetkilerdir.
Panel API Gateway üzerinden ilgili servislerin yetkilendirilmiş yönetim işlemlerini çağırır;
veritabanlarına doğrudan erişmez ve ürün iş kurallarını kendine taşımaz.
Detaylı sınırlar ve açık kararlar [ADR-0005](decisions/0005-central-administration.md) kaydındadır.
Bu hedef, frontend veya auth geliştirmesine başlandığı anlamına gelmez.

## Veri ve entegrasyon kuralları

Platform kullanıcı, organizasyon ve ürün erişiminin; ürünler kendi iş verilerinin sahibidir.
Ürünler platform kimliklerine referans verebilir; platform diğer ürünlerin tablolarını sorgulamaz.
Aynı fiziksel veritabanı sunucusunu kullanmak veri sahipliğini veya erişim yetkisini birleştirmez.
Şema/veritabanı ayrımı ve kimlik bilgileri veri altyapısı kararında belirlenir.

Depolar arası iletişim yayımlanan API veya olay sözleşmeleriyle yapılır; yerel dosya yollarına
ve diğer deponun proje dosyasına referans verilmez. Olay altyapısı henüz seçilmemiştir.
Senkron/asenkron iletişim seçimi, tutarlılık ve hata senaryoları somut kullanım akışında değerlendirilir.
Yetki/üyelik iptalinin önbellek ve oturumlara ne kadar sürede yansıyacağı koddan önce kararlaştırılır.

## Ortak altyapı ve işletim beklentileri

Üretime geçmeden önce şu konular tasarlanmış ve doğrulanmış olmalıdır:

- Ortam ayrımı, sır yönetimi ve ayrıcalığı sınırlı servis erişimleri.
- Yapılandırılmış loglar, istek izleme kimliği, metrikler ve sağlık kontrolleri.
- Hassas verileri loglamama, denetim kayıtları ve veri saklama/silme politikası.
- Tekrarlanabilir derleme, bağımlılık kontrolleri ve repo bazlı CI.
- Veritabanı migration, yedekleme, geri yükleme ve sürüm geri alma prosedürleri.
- Organizasyonlar arası izolasyon, yetki iptali ve servis hatası testleri.

Bunlar bu aşamada uygulanmış kontroller değildir. Araçlar, hedefler ve kabul kanıtları
ilgili uygulama aşamasında belgelenir. Sayısal erişilebilirlik ve performans hedefleri açıktır.

## Ortak mühendislik sözleşmesi

Yeni backend çalışmaları [ortak mühendislik temelini](engineering-foundation.md) izler.
Paket sınırları, kalite kapıları, yapılandırma ve telemetri gizliliği burada tanımlanır.
Ortak depo/CI temeli ve ilk işlem telemetrisi paketi uygulanmıştır;
[ADR-0004](decisions/0004-observability-first-package.md) güncel kapsamı ve Free plan sınırını kaydeder.
Ortak HTTP hata/trace paketi de [ADR-0007](decisions/0007-aspnetcore-error-and-trace-package.md)
ile eklendi. Ürün veya auth geliştirmesine henüz geçilmemiştir.

## Sonraki aşamaya geçiş

Önce açık kararlar sırayla sonuçlandırılır. İlk uygulama aşamasının kapsamı ayrıca belirlenir;
mimari belgenin bulunması auth veya servis geliştirmesine otomatik başlangıç izni oluşturmaz.
Dine legacy geçişi ayrı bir çalışma ve geçiş planı gerektirir; mevcut kullanıcılar veya veriler
bu sözleşmeyle otomatik taşınmaz.

Host güvenliği ve kaynak sınırlarının güncel kapsamı [host sözleşmesinde](host-security-performance.md)
ve [ADR-0009](decisions/0009-api-host-protection.md) kaydındadır.

İlk yerel platform API kapsamı ve uygulanan proje düzeni [başlangıç tasarımında](platform-api-foundation.md)
bulunur. Dine kapsam dışıdır; Hetzner gelecekteki hedeftir, bugün yalnızca yerel çalışma planlanır.

Genel kullanıcı kaydı/SSO, çoklu organizasyon üyeliği ve ayrı yönetici kimliği/veritabanı
[kimlik ve erişim sözleşmesinde](identity-access-contract.md) tanımlıdır.
MFA bu aşamada zorunlu değildir. ASP.NET Core Identity + OpenIddict seçildi;
[kimlik akışları](identity-flows.md) tasarlandı, çalışan auth uygulaması henüz oluşturulmadı.

Kimlik veri temeli [ADR-0015](decisions/0015-identity-api-storage-foundation.md) ile eklendi:
PostgreSQL/EF üzerinde ayrı kullanıcı ve yönetici API host'ları. Henüz login/token/SSO yoktur.
Frontend çok sonraki ayrı bir çalışmadır; mevcut kapsam yalnızca backend API'dir.

Genel kullanıcı kayıt ve doğrulama API'si [ADR-0016](decisions/0016-public-registration-confirmation-api.md)
ile eklendi. Gerçek e-posta gönderimi, login, access/refresh token ve SSO henüz yoktur.

Genel kullanıcı oturum/SSO, kurtarma ve merkezi profil [ADR-0017](decisions/0017-public-auth-sessions-and-profile.md),
R2/WebP görsel hattı [ADR-0018](decisions/0018-r2-webp-media.md) ile eklenmiştir. Yerel API/test
kanıtıdır; admin girişi, frontend, gerçek ürün entegrasyonu ve canlı işletim tamamlanmış değildir.

Genel profil lokasyonları GeoNames katalog kimliklerine bağlanır; kayıt ve profil yazmaları
PlatformApi'nin hiyerarşi doğrulamasından geçer ([ADR-0027](decisions/0027-profile-location-references.md)).

Yönetici girişi/izinler ADR-0019 ile; bağımsız Next.js/Kumo admin paneli ve ayrı sunuculu
BFF düzeni [ADR-0020](decisions/0020-nextjs-admin-and-bff.md) ile uygulanmıştır.
Önceki API-only notları önceki aşamaları anlatır; canlı dağıtım yapılmamıştır.

Dine legacy yeniden kurulumu [ADR-0031](decisions/0031-dine-legacy-replacement.md) ile yetkilendirildi: mevcut görünüm ve ürün davranışları korunacak, boş veriyle ayrı .NET/PostgreSQL/EF Core backend kurulacak, auth/account ve platform erişim sınırları kullanılacaktır. [Geçiş envanteri](dine/migration.md) kaynak incelemesini ve henüz uygulanmamış işleri açıkça ayırır. Bu karar çalışan ürün veya tamamlanmış geçiş kanıtı değildir.
