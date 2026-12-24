# ADR-0031: Dine legacy uygulamasının bağımsız .NET backend ile yeniden kurulması

Durum: Kabul edildi. Tarih: 24 Ekim 2026.

## Bağlam ve yetki

Kullanıcı `huzstudio-dine-legacy` uygulamasının görünüm ve Dine davranışlarının
birebir korunmasını, Supabase yerine kendi .NET backend'inin kullanılmasını ve
kimlik/kişisel hesap akışlarının mevcut auth/account projelerinde bulunmasını istedi.
24 Ekim 2026 tarihli devam yanıtında boş veriyle başlangıcı ve ayrı PostgreSQL/EF Core
veritabanı ile platform organizasyon/üyelik/ürün erişimi sınırını açıkça onayladı.

## Karar

- Legacy depo yerinde kalır. Yeni arayüz bağımsız
  `src/project-dine/huzstudio-dine-web/`, ürün API'si mevcut bağımsız
  `src/project-dine/huzstudio-dine-backend/` deposunda geliştirilir.
- Next.js, mevcut `components/ui`, tokenlar, yerel fontlar, görseller, yerleşimler,
  responsive davranışlar ve müşteri menüsü renderer'ları korunur. Yeniden tasarım yoktur.
- Genel kayıt, giriş, e-posta doğrulama, kurtarma ve MFA `huzstudio-auth` arayüzü ve
  Public Identity API'nin sorumluluğudur. Kişisel profil/fotoğraf/e-posta/parola,
  merkezi oturumlar ve hesap yaşam döngüsü `huzstudio-account` üzerinden yönetilir.
  Dine bu sorumluluklar için ikinci bir veri modeli veya credential deposu oluşturmaz.
- Dine istemcisi ayrı OIDC Authorization Code + PKCE kaydı, kesin callback,
  host-only HttpOnly oturum ve Dine API'ye yönelik scope/audience kullanır.
  Account cookie'sini paylaşmak veya account access token'ını Dine yetkisi saymak yoktur.
- Organizasyon, üyelik ve Dine ürün erişimi PlatformApi'nin sahibidir. Dine restoran,
  işletme bilgileri, onboarding, menü, kategori, ürün, seçenek, yayın, QR tasarımı,
  domain, ürün aboneliği, yedek ve ürün medya referanslarının sahibidir.
- Dine ayrı PostgreSQL veritabanı ve çalışma/migration erişim kimlikleri kullanır.
  EF Core migration'ları Dine deposundadır. Identity/Platform tablolarına doğrudan erişilmez.
  Organizasyonun URL'de bulunması ve genel kullanıcı oturumu tek başına yetki değildir.
- Legacy'deki kullanıcı metadata'sına gömülü işletme/onboarding/abonelik verisi Dine
  modeline taşınır. SQL fonksiyonlarının davranışı .NET uygulamasında açık iş sözleşmeleri,
  transaction, eşzamanlılık ve izolasyon testleriyle yeniden karşılanır. Genel amaçlı
  PostgREST/SQL/RPC tüneli veya sahte Supabase uyumluluk servisi oluşturulmaz.
- Dar sayfalama uyumluluğu istisnası: legacy menü/kategori/ürün/operasyon listelerindeki
  numaralı sayfa bağlantıları ve toplam sayı görünümü korunur. Bu Dine endpoint'leri açık
  `page`, `pageSize`, `count` sözleşmesi kullanır; kararlı sıralama + benzersiz ID tie-breaker,
  sınırlar ve geçersiz girdi reddi endpoint'te belgelenir. Kullanılmayan veya yanlış
  `nextCursor: null` alanı eklenmez. ADR-0006'nın genel cursor standardı ve Platform
  organizasyonlarının korumalı cursor'ı değişmez; bu istisna başka ürün/API'lere taşınmaz.
- Yeni sistem boş veriyle başlar. Supabase hesabı, parola/hash, refresh token,
  restoran/menü kaydı, depolama nesnesi veya ödeme müşterisi kopyalanmaz.
  Legacy sırları, `.env` ve Vercel proje bağlantısı yeni depoya alınmaz.
- Dine ürün üyeliği ve faturaları Dine'da kalır; kişisel hesap ile ticari ürün aboneliği
  aynı sorumluluk değildir. Kaynakta çalışan sağlayıcı Polar'dır; Paddle yalnızca eski
  uyumluluk alanlarında bulunur. Bu karar yeni ödeme sağlayıcısı seçmez.
- Yeni Dine runtime'ı Vercel API/cron/hostname değişkenlerine dayanmaz. Domain doğrulama
  iş modeli Dine'da, gerçek DNS/TLS/ingress işlemleri açık bir dağıtım adaptöründe olur.
  Adaptör yokken domain aktif veya yayın başarılı gösterilmez. Üretim ingress/TLS ürünü
  ve sunucu topolojisi bu kararla seçilmiş değildir.
- Ürün görselleri mevcut ADR-0018'in R2/WebP yönünü izler. Dine'ın medya sahipliği,
  yetkilendirilmiş yükleme/önizleme/yayın ve referans güvenli temizliği ürün API'sindedir.
  Merkezi profil fotoğrafı servisi Dine'a ait görsel saklama servisine dönüştürülmez.

## Alternatifler

- Legacy'nin Supabase adresini yeni sunucuya yönlendirmek reddedildi: auth metadata,
  RLS, Storage ve SQL RPC bağımlılıklarını ortadan kaldırmaz.
- Arayüzü yeniden tasarlamak reddedildi: kullanıcının birebir görünüm isteğine aykırıdır.
- Üründe ikinci auth/account uygulaması reddedildi: merkezi kimlik ve oturum sınırını bozar.
- Ana depoda monorepo/ortak solution reddedildi: ADR-0001'e aykırıdır.

## Doğrulama ve tamamlanma

[Geçiş kapsamı](../dine/migration.md), kaynak dosya SHA-256'ları ve route/veri erişim
envanteri kabul temelidir. Kaynak envanteri uygulamanın taşındığı veya çalıştığı anlamına gelmez.
Geçiş ancak gerçek backend'e bağlı Dine ekranları, auth/account geçişi, organizasyon izolasyonu,
plan/yayın/medya/QR/aktarım davranışları ve gerçek route görsel matrisi doğrulanınca tamamdır.
Boş bir iskelet, mocked dashboard veya yalnızca başarılı build birebir uygulama kanıtı değildir.

## Açık işletim işleri

Üretim host/TLS/ingress adaptörü, ödeme/R2 ortam sırları ve canlı dağıtım ayrıca yapılandırılır.
Bu karar dış servislere yazma, DNS değiştirme, gerçek ödeme alma veya mevcut legacy'yi kapatma
işlemi gerçekleştirmez. Yerel uygulama ve izole test verisi geliştirme kapsamındadır.
