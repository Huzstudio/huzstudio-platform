# Dine birebir yeniden kurulum ve kabul kapsamı

Tarih: 24 Ekim 2026. Karar: [ADR-0031](../decisions/0031-dine-legacy-replacement.md).

25 Ekim güncellemesi: kullanıcının açık yetkili tek hesap veri aktarımı ve güncel canlı geçiş engelleri [ayrı kayıttadır](mmos-import-and-cutover.md). Aşağıdaki boş veri/aktarım yapılmaz notları önceki aşamanın kapsamıdır; ADR-0038 yalnız istenen hesap için bu sınırı değiştirir. Legacy üretimine yazma ve DNS/cutover yasağı sürer.

Bu belge kaynak incelemesini ve uygulamanın güncel durumunu ayırır.
Yeni frontend ve .NET backend bağımsız depolarda oluşturuldu; birebir ürün kabulü,
geniş uçtan uca/görsel testler ve canlı dağıtım tamamlanmış sayılmaz. Kullanıcı boş veriyle başlangıcı
ve ayrı PostgreSQL/EF Core ile merkezi platform erişim sınırını onayladı.

## İncelenen kaynak ve korunacak baseline

Kaynak: `src/project-dine/huzstudio-dine-legacy`, HEAD
`241618e1236d1de22c5eca69b770f1a962170222`. İnceleme çalışma ağacını da kapsar:
`components/public-menu/bahce-template.tsx` değişikliği ve henüz commit edilmemiş
`lib/menu/category-addons.ts` / `category-addons.test.ts` mevcuttur. Bunlar silinmez,
legacy deposunda bu görevin değişikliği gibi commit edilmez. Yeni arayüz kopyalanırken
çalışma ağacındaki bu sürümler ayrıca korunup kaynak kaydıyla ilişkilendirilmelidir.

[Makine envanteri](legacy-inventory.json), `app`, `components`, `lib`, `styles` ve `public`
altında 1.042 dosyanın SHA-256 değerini, 69 `page.tsx`/`route.ts` girişini ve 39
farklı sabit tablo/bucket/RPC erişim adının dosya referanslarını içerir. Dinamik erişimler,
Supabase SDK auth/storage metotları, proxy ve SQL trigger'ları bu 39 sayısının dışındadır;
sayı tüm iş operasyonlarının toplamı değildir. Route sayısı da unique URL sayısı değildir:
route group'lardaki root girişleri ve yeniden yazılan iç adresler ayrı kaynaklardır.

Envanter bilinçli olarak `.env`, yerel oturum, node_modules, Git nesneleri ve build çıktısı
okumaz. `capture-legacy.py` yalnız kaynak okur, kendiliğinden migration durumu güncellemez.
Yeni envanter eski baseline'ın üzerine yazılmaz; farklar kaynak incelemesinde değerlendirilir.

## Ekran ve akış matrisi

Aşağıdaki satırların tümü yeni sistemde henüz doğrulanmamıştır. `legacy-inventory.json`
içindeki `not-ported` durumu, kaynakta özelliğin olmadığı anlamına gelmez.

| Alan               | Kaynak girişleri                                                                             | Yeni sorumluluk ve kabul                                                                                                                                                                  |
| ------------------ | -------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tanıtım            | `/dine`, `(marketing)` ve `marketing-static`                                                 | Mevcut landing, features, pricing, templates, about, how-it-works, contact, help ve hukuk sayfaları; TR/EN ve anonim/girişli CTA davranışı korunur. İletişim formu .NET API'ye gider.     |
| Kimlik             | `/dine/auth/*`                                                                               | Eski login/signup/resend/confirm/forgot/reset bağlantıları merkezi auth akışlarına güvenli şekilde gider. Dine parola işlemez; callback kod/state/nonce/PKCE doğrular.                    |
| Kişisel hesap      | `dashboard/settings/account`, `settings/security`, `api/account/cleanup`                     | Profil, e-posta/parola, kişisel oturum ve dondurma/silme account/identity'de; cleanup frontend cron'una taşınmaz. Dine bağlantıları account'a gider.                                      |
| Başlangıç          | `/dine/onboarding`, `[step]`, asset/domain actions                                           | İşletme bilgisi, görseller, sosyal bağlantılar, saatler, domain, QR ve adım ilerlemesi Dine API'de kalıcıdır. Genel kayıt restoran veya ürün hakkı yaratmaz.                              |
| Dashboard          | `/dine/dashboard`, launch actions                                                            | Kaynak özetleri, kurulum/yayın checklist'i, trial/plan ve sidebar/footer durumları aynı gerçek verilerden türetilir.                                                                      |
| Restoran           | `dashboard/restaurant`                                                                       | İşletme bilgileri, adres, iletişim, sosyal bağlantılar, saat/özel kapanışlar, logo/kapak/favicon ve revision çatışması korunur. Merkezi profil ile karıştırılmaz.                         |
| Menü listesi       | `dashboard/menu`, `menu/new`, `[menuId]`                                                     | Arama, durum filtresi, sayfalama, boş/hata/loading halleri, oluşturma/güncelleme/çoğaltma/silme ve plan kotası korunur.                                                                   |
| Kategori/ürün      | `categories/[categoryId]`, `products/new`, `products/[productId]`                            | Sıra, bulk fiyat/görünürlük, kategori taşıma, porsiyon/addon, stok, etiket/alerjen, görsel ve optimistic concurrency korunur. Bahçe kategori addon yerel değişikliği baseline'a dahildir. |
| Deneyim            | `[menuId]/experience`, `/schedule`, `/translations`                                          | Tema, marka, light/dark, kategori/kart ayarları, dil/çeviri, kampanya ve zaman pencereleri; ücretli özellik ve downgrade kuralları korunur.                                               |
| Yayın              | publication actions, `preview/menu/[menuId]`                                                 | Özel önizleme, source token/revision, atomik snapshot, tek görünür menü, varsayılan/unpublish ve yayın geri alma davranışı korunur.                                                       |
| Müşteri            | `sites/[hostname]`, public media                                                             | Sadece açık güncel snapshot, hostname/plan/schedule kontrolü; taslak/sır/owner alanı sızmaz. Arama, ürün detayı, dil, stok, tema ve 5 saniyelik görünür-sekme yenilemesi korunur.         |
| QR                 | `apps/qr`, `edit/[design]`, export, `q/[restaurantId]`                                       | Sabit kısa QR kimliği, baskı tasarımları ve SVG/PNG/PDF çıktıları, fontlar, çözünürlük ve hedef doğrulaması korunur. QR'ı değiştirmeden domain değiştirilebilmelidir.                     |
| Domain             | `apps/domains`, domain actions ve `proxy.ts`                                                 | Subdomain ve özel hostname sahipliği, DNS kayıtları ve SSL/yayın hazırlığı korunur. Vercel çağrıları yeni ingress adaptörüyle değiştirilir; DNS kontrolü TLS kurulumunun kanıtı sayılmaz. |
| Uygulamalar/mağaza | `dashboard/apps`, `apps/settings`, `dashboard/store`                                         | Mevcut kartlar, yapılandırma ve menü bağlantıları aynı görünür; kaynakta olmayan çalışan entegrasyon varmış gibi sunulmaz.                                                                |
| Ürün üyeliği       | `dashboard/membership`, `settings/membership`, `settings/billing`, invoices ve Polar webhook | Dine planları, checkout, yenileme/iptal, fatura, fiyat dönemi ve webhook idempotency Dine backend'inde. Genel hesap yönetimi account'a gider; ürün ödemeleri Dine'da kalır.               |
| Operasyon          | `settings/operations/*`                                                                      | CSV/XLSX/JSON aktarımı, seçili/tam export, önizleme, doğrulama, yedek, silme öncesi arşiv, restore ve referans güvenli unused asset temizliği korunur.                                    |
| Dil                | `language-actions`, `settings/language` ve i18n                                              | Dine dil tercihi ve tanıtım/müşteri dilleri; trusted server header'ları ve doğru cache ayrımı korunur.                                                                                    |

## Kaynakta bulunan önemli iş kuralları

- `lib/billing/plans.ts`: Free 1 menü, menü başına 6 kategori, kategori başına 10 ürün,
  1 sosyal bağlantı. Aylık/yıllık 50 menü, 100 kategori, kategori başına 200 ürün,
  20 sosyal bağlantı. Süresi geçmiş/geçersiz üyelik Free olur. Limitler backend'de de uygulanır.
- `lib/menu/templates.ts`: classic, market, brunch, pastel, columns, ledger ücretsiz;
  editorial, bistro, garden ücretli; bahce legacy temadır. Classic/Bahçe'nin katalogdaki
  görünürlüğü ile mevcut menüyü render edebilme aynı şey değildir.
- Fiyatlar `0..999999999` tam sayı alt para birimidir. Porsiyon fiyatı mutlak,
  addon fiyatı ek ücrettir. Float ile para güncelleme yapılmaz.
- Kaynakta restoran başına aynı anda yalnızca bir müşteri menüsü görünür. Yayınlama
  taslak ağacı + revision kontrolü + immutable sürüm + pointer değişimini tek transaction'da yapar.
- `20261024162040_auto_publish_saved_products.sql`: yayındaki menüde ürün kaydetmek,
  bütün kaydedilmiş taslağı yeniden yayınlar. Yayın doğrulaması hatasında ürün kaydı da rollback olur.
  Yayınlanmamış menüde aynı işlem sadece taslağı değiştirir.
- Önizleme kaydedilmemiş formu göstermez. Pasif taslak önizlenebilir; yayınlanamaz.
  Taslağı pasifleştirmek mevcut yayını kapatmaz; unpublish ayrı işlemdir.
- Free'a düşüş mevcut veriyi silmez. Premium deneyim müşteriye Free fallback ile görünür;
  ücretli özellik ekleme/değiştirme backend tarafından reddedilir.
- Domain istisnası kullanıcı girdisinden veya wildcard'dan değil kesin sunucu kayıtlı hostname'den gelir.
  Yeni sistem boş başladığından mevcut bir müşterinin domain istisnası seed edilmez.
- Yayın ve tarihsel snapshot referanslı görseller unused sayılmaz. Claim/cleanup yarışları,
  import görsel sahipliği ve Unicode/UUID sınırları yeni backend'de de test edilmelidir.

## Supabase ve Vercel'den çıkarılacak bağımlılıklar

| Eski mekanizma                               | Yeni karşılık                                                                                                |
| -------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| Supabase Auth / auth.users metadata          | Merkezi Identity API; iş verisi Dine tablolarında, kullanıcı kimliği issuer+subject referansı                |
| SSR/browser/admin Supabase istemcileri       | Tarayıcıdan aynı-origin Next BFF; BFF'den sürümlü .NET ürün API'si                                           |
| PostgREST tablo sorguları                    | Kaynaklara özgü DTO, filtre allowlist, sınırlandırılmış sayfalama ve OpenAPI                                 |
| SQL RPC/trigger/RLS iş akışları              | .NET uygulama servisleri + EF transaction/concurrency ve DB constraint'leri; organizasyon izolasyon testleri |
| Private Supabase buckets ve `supabase/` key  | Dine'a ait R2/WebP varlık kaydı; auth/account profil fotoğrafı ayrı kalır                                    |
| Public snapshot RLS                          | Public Dine endpoint'inde hostname/yayın/schedule/medya referansı doğrulaması                                |
| `lib/domains/vercel.ts`                      | Sağlayıcıdan bağımsız domain işi ve açık ingress/TLS adaptörü                                                |
| `proxy.ts` Vercel hostname istisnaları       | Güvenilen uygulama host listesi; public hostname lookup; iç `/sites` rotaları dışarıdan erişilemez           |
| `vercel.json` account cleanup                | Merkezi identity lifecycle worker; Dine ürün veri yaşam döngüsü ayrı API/olay sözleşmesi                     |
| Next Server Action'da Polar/R2 secret işlemi | Ürün backend'i; frontend sır veya imzalama anahtarı taşımaz                                                  |
| Speed Insights                               | Yeni hosting kararında açık telemetri tercihi; Vercel runtime zorunluluğu olmaz                              |

Supabase migration'ları yalnız tablo şeması değildir: iş doğrulama, kilit sırası,
yayın atomikliği, plan kotası ve görsel referans güvenliği de içerir. Bunları kaldırıp
sadece CRUD endpoint'i yazmak davranış eşitliği sağlamaz.

## Mevcut platformdaki entegrasyon boşlukları

İnceleme sırasında PlatformApi'de organizasyon/üyelik/ürün modelleri ve yönetici
management endpoint'leri vardır. Ancak bunları Dine kullanıcısına açan bir ürün erişimi
API'si tespit edilmedi. Yönetici assertion'ı Dine kullanıcı yetkisi olarak kullanılamaz.

`huzstudio-auth/src/lib/server/authorization-policy.ts` ve `/authorize` yalnızca kesin
account client/callback/scope kümesine izin verir. Account'ın oturum kodunu kopyalamak
Dine SSO'sunu çalıştırmaz. PublicApi client provisioning ve protocol resource eşlemesi de
Dine client/audience/introspection ve güncel hesap iptal kontrolüyle birlikte genişletilmelidir.
Bu çalışma mevcut account allowlist'ini wildcard'a çevirmemelidir.

Platform deposunda hesap yaşam döngüsü üzerinde staged/unstaged kullanıcı çalışması,
auth deposunda iki link bileşeni değişikliği vardır. Bu dosyalar bu göreve katılmaz.
Entegrasyon gerektiğinde sadece görev hunks'ı ve ilgili yeni dosyalar commit edilir.

## Uygulama sırası ve her aşamanın çıkış kanıtı

1. Kaynak ve karar: bu envanter, kullanıcı yetkisi ve scope kaydı; legacy'ye yazma yok.
2. Merkezi ürün erişimi/SSO: ayrı Dine client, kesin callback/scope/audience, backend token
   doğrulaması, organizasyon/üyelik/ürün erişim endpoint'leri. Yanlış issuer/audience,
   account/admin token, iptal edilmiş oturum ve yabancı organizasyon negatif testleri geçer.
3. Dine veri temeli: ayrı DB/EF migration, restoran+onboarding ve menü ağacı servisleri,
   sınırlar, hata sözleşmesi, eşzamanlılık ve bağımsız CI. Temiz DB'den tekrar kurulabilir.
4. Yeni frontend: kaynak UI/font/artwork/stiller korunarak bağımsız Next deposuna alınır;
   auth/account kopyaları çıkarılır, ilgili linkler merkezi uygulamalara gider. Yeni Dine
   source'u Supabase SDK/anahtar veya Vercel zorunluluğu içermez.
5. Tam ürün davranışı: yayın/müşteri menüsü/medya, QR/domain, üyelik/fatura/webhook,
   aktarım/yedek/temizlik. Her satır gerçek .NET entegrasyon testi ve route kanıtıyla tamamlanır.
6. Görsel ve release kabulü: aynı viewport/veri/state ile legacy-yeni gerçek route
   karşılaştırması, keyboard/focus, mobile overflow, TR/EN, 10 tema, QR/PDF ve ağ hataları.
   Sonra sıfırdan clone/restore/build/start ve bağımsız commit/push kanıtı kaydedilir.

## Kabul kapıları

- Yeni backend: locked restore + audit, Release build, format, domain/HTTP/gerçek PostgreSQL
  entegrasyon testleri; organization cross-access, membership/product revoke, concurrency rollback,
  private/public snapshot ayrımı, WebP yükleme ve public medya erişimi.
- Yeni frontend: style guard, lint, typecheck, unit, format, production build; izole component
  testi yanında onboarding/dashboard/menu/restaurant/QR/settings ve public hostname gerçek route kabulü.
- Kaynak görünümünün kopyalandığı SHA-256 ile gösterilebilir; değişen adapter/route dosyaları
  source baseline'dan ayrılır ve işlev/görsel testle incelenir. Baseline/guard policy test geçsin
  diye topluca yeniden üretilmez.
- Yeni yerel fixture/test verisi kullanılabilir; canlı Supabase veya ödeme/R2 hesabına otomatik
  test yazması yapılmaz. Eksik sağlayıcı yapılandırması net hata verir, sahte başarı üretmez.
- Kullanıcının istemediği veri aktarımı, eski siteyi kapatma veya canlı deployment yapılmaz.

## Güncel uygulama durumu

24 Ekim 2026: kullanıcı, yalnızca testler kaldığında çalışmanın kesilip testlere daha sonra
devam edilebileceğini belirtti. Aşağıdaki kayıt bu doğrulama sınırını korur; tam ürün kabulü değildir.

- Yeni `huzstudio-dine-web` bağımsız deposunda mevcut sayfa/bileşen/token/font/artwork kaynakları
  korunarak .NET API adaptörleri, ayrı PKCE/HttpOnly oturumu ve merkezi auth/account yönlendirmeleri
  eklendi. Legacy'deki yerel Bahçe değişikliği de kaynak baseline'ına dahildir.
- `huzstudio-dine-backend` içinde .NET/EF/PostgreSQL ürün modeli, menü ağacı, onboarding/işletme,
  yayın/yeniden yayın, yedek/aktarım, QR verisi, R2/WebP/SVG medya, domain adaptörü ve Polar modülü
  uygulandı. Domain'in gerçek Manual modu, mevcut altyapıda DNS TXT sahipliği, A/AAAA/CNAME
  yönlendirmesi ve doğrulanan IP'ye bağlı gerçek HTTPS/TLS/uygulama marker kontrolü yapar;
  henüz yazılmamış bir aracı servis gerektirmez. İsteğe bağlı HTTP broker modu ayrıca vardır.
  API ve yerel çalışma ayrıntıları kendi deposundadır; fixture/gerçek sağlayıcı kanıtları ayrıdır.
- Platform ayrı Dine OIDC client/scope/audience/introspection, güncel organizasyon/üyelik/ürün
  erişimi ve açık/idempotent organizasyon oluşturma sınırını uygular. Public ürün erişim kontrolü de
  organizasyon veya ürün iptalinin müşteri sayfasına yansımasını sağlar.
- Auth `/authorize`, account ve Dine için kesin callback/scope kümesini ayrı doğrular. Dine'ın
  `screen=register` ipucu yalnız sabit kayıt ekranını seçer ve OAuth parametrelerinden çıkarılır.
  Kayıt/doğrulama/giriş sonrası geçerli bekleyen akış Dine'a dönebilir; account token'ı paylaşılmaz.
- Dine ürün ödemesi organizasyona bağlanır. Polar canonical state/ownership, kalıcı bilinmeyen işlem
  rezervasyonu, tek kullanımlık yıllık teklif, fatura ve imzalı webhook kontrolleri kendi backend'indedir.
  Bunlar gerçek para alındığını veya canlı sağlayıcı ayarlarının yapıldığını göstermez.

Kaynak parmak izi karşılaştırmasında yeni web'de **523 public görsel/asset dosyası** ve
**font dizinindeki 25 dosya** aynıdır. **76 CSS dosyası** aynıdır; tek CSS farkı, merkezi auth'a
alındığı için kullanılmayan `.auth-visual-logo .app-logo` kuralının kaldırılmasıdır. OS metadata
`.DS_Store` yeni projeye taşınmaz. Bu kaynak eşitliği gerçek ekran karşılaştırmasının yerine geçmez.

Ürün listelerinde kaynak UI'ın numaralı sayfalama/toplam sayı davranışı ADR-0031'deki dar
`page/pageSize/count` istisnasıyla korunur; Platform organizasyon listeleri gerçek korumalı
cursor kullanmaya devam eder.

Doğrulanan sınırlar: platform54 gerçek PostgreSQL testi ve gerçek Next auth→PKCE→Dine token→
introspection→logout iptali; yeni web248 birim testi ve production build; ödeme modülünde bağımsız
43 pure/9 gerçek PostgreSQL test vakası. Ürün backend'i ve web'in en son bütün kontrol sonuçları,
commit referansları ve kalan durum kendi depo raporlarında tutulur. Test sayıları farklı koşumların
kanıtıdır; tek bir ortak uçtan uca koşumun toplamı olarak sunulmaz.

Auth çalışma ağacında bu iş dışında bulunan `page 2.tsx`/`layout 2.tsx` dosyaları artık bulunmayan
bileşenleri import ettiği için yerel tam typecheck/build'i engelledi; dosyalar silinmedi veya commite
katılmadı. Göreve ait son auth dosyaları SHA-256 eşitliğiyle izole temiz kaynak kopyasında
14 test, lint, `next typegen`+TypeScript, format ve production build'den geçti. Bu, ilgisiz yerel
çalışma ağacının temiz olduğu iddiası değildir.

### Sonraya bırakılacak kabul

- Ayrı frontend/auth/platform/Dine API süreçleriyle girişli gerçek ekranlarda onboarding→menü→
  kategori/ürün→yayın→müşteri→QR akışının ortak fixture üzerinden kapsamlı tarayıcı testi.
- Tüm tema/dil/dolu-boş/hata durumlarının eski-yeni gerçek route mobil/masaüstü karşılaştırması;
  kaynaktaki D1–D4 fixture sınırlarının kapatılması ve büyük veri/ölçek/uzun süreli yük kanıtı.
- Açıkça sağlanmış izole gerçek R2/Polar sandbox ve domain ingress ortamında yükleme/ödeme/fatura/
  webhook/DNS/TLS sağlayıcı kabulü. Sentetik HTTP ve gerçek DB testleri bu dış servis kanıtı yerine geçmez.
- Üretim sunucu/DNS/TLS/anahtar/yedekleme/sır yapılandırması ve canlı rollout ayrı işlerdir;
  aktif legacy'yi kapatma veya müşteri verisi taşıma talimatı yoktur.

### Aktif legacy üretiminin korunması

Kullanıcı `berkayhuz/huzstudio-dine` deposunun aktif müşterilere hizmet verdiğini özellikle
belirtti ve bu ada commit yapılmamasını istedi. Bu çalışma o depoya commit/push yapmaz;
üretim Supabase/Vercel, müşteri verileri ve sırlar üzerinde yazma işlemi yapmaz. Yeni web/backend
uzak adresleri kendi adlarıyla doğrulanır. `capture-legacy.py --check` kaynak parmak izlerinin
ilk incelemedeki kullanıcı çalışma ağacıyla aynı olduğunu doğrular.

### Domain ortamlarının ayrılması

[ADR-0032](../decisions/0032-dine-isolated-domains.md) yerel `.localhost` yayınını ve
mevcut müşterilerden ayrı yeni production namespace'ini tanımlar.
[Yayın planı](domain-rollout.md) Cloudflare/TLS, yeni sunucu ve merkezi kimlik
bağlantıları için uygulanacak adımları açıklar. Yeni sunucu henüz yoktur; hazırlanan
konfigürasyonlar canlı dağıtım veya production DNS/TLS kabulü sayılmaz.
