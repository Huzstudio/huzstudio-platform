# Yönetim arayüzü sözleşmesi

Ana depo ADR-0020 geçerlidir. Next.js16.4.3, React19.3.1 ve Kumo2.15.0 sürümleri lock dosyasında
sabittir. Kumo'nun Tailwind v4 tokenları ve bileşenleri kullanılır; node_modules source taraması ve
app root isolation vardır. İçerik14px, başlıklar daha büyük; mobile menü ve klavye odakları desteklenir.
Kumo ürün sayfası/iş kuralı sahibi değildir. features/administration ekran akışlarını,
components/ ortak görünümü, lib/contracts HTTP şemasını ve lib/server/ güven sınırını taşır.

## BFF

Tarayıcı yalnız kendi origin'indeki /api yollarını çağırır. BFF sabit server-only backend origin'ine
izinli method/path kombinasyonlarını aktarır. Keyfi URL, iç servis uçları ve genel kullanıcı auth
kanalı açık değildir. Query uzunluğu8KiB, gövde16KiB, yanıt1MiB ve upstream süre6s ile sınırlıdır.
Yazmaların Origin değeri ADMIN_APP_ORIGIN ile tam eşleşir; backend CSRF de gereklidir. CORS yoktur.
Cookie forwarding sadece admin session/CSRF isimlerini kabul eder; public cookie gönderilmez.
Authorization, Host veya forwarded header'lar taşınmaz. Redirect takip edilmez. Backend Set-Cookie
Domain içeriyorsa veya beklenen HttpOnly admin cookie değilse tarayıcıya aktarılmaz.

Cookie gerçek kimlik kanıtıdır; localStorage/sessionStorage'da token saklanmaz. Her SSR panel
isteği backend /me ile doğrulanır. UI izin kapısı gezinmeyi düzenler; backend son yetki sahibidir.
Kişisel yanıtlar no-store; hata mesajları provider/body/token içermez. Request body/query/cookie ve
upstream cevabı loglanmaz. CSP her HTML isteğinde nonce kullanır; script unsafe-inline açılmaz.
Kumo inline style gereksinimi için style-src unsafe-inline vardır. HSTS TLS reverse proxy'de uygulanır.

## Servisler

Genel kullanıcı dizini AdminApi /admin/v1/users üzerinden, platform.users.read ile okunur.
Kullanıcı verisinin sahibi PublicApi'dir; AdminApi ayrı 30 saniyelik management assertion ile
/internal/admin/v1/users çağırır. Bu sır frontend'e verilmez. Minimal liste isim/e-posta/durum içerir. Ayrı platform.users.profile.read izniyle PII ayrıntısı,
platform.users.manage ile kaynak servisin profil/erişim/oturum yazma işlemleri çağrılır.
Yazmalar detay GET ETag değerini aynen If-Match ile gönderir; credential dönmez.
Davet ve rol işlemleri ayrı admin kimlik alanında kalır. Browser'da rol listesi gizlemek yetki değildir.

## Dağıtım ve işletim sınırları

Bütün backend'ler tek backend sunucusunda, frontend'ler başka sunucuda çalışabilir. Next.js yalnız
backend API'lerine bağlanır; DB'ye bağlanmaz. SSR/BFF private ağ veya HTTPS üzerinden erişir.
İki frontend instance kullanılırsa aynı build/asset sürümüyle rollout gerekir; sticky session gerekli
değildir (oturumun sahibi backend DB'dir). Next.js server action kullanılmaz. Sırlar build argümanı
veya NEXT_PUBLIC_ değişkeni değildir. Ortama göre runtime env verilir.

Backend bağlantısı yoksa sahte özet/kayıt verilmez. Yerel --serve DB/mailbox/key verileri geçicidir;
Ctrl+C bunları siler. Admin OIDC, canlı TLS/topoloji ve kalıcı hesap silme bu sürümün dışında kalır.
İsteğe bağlı yönetici MFA ve kullanıcı profil/erişim yazmaları panelde bulunur. audit/list paging sınırları backend sözleşmesidir.

## Cloudflare dashboard görünümü

Arayüzün görsel referansı Cloudflare dashboard'dır. Resmi Kumo Sidebar bileşeni ve CLI ile alınan
PageHeader/ResourceListPage blokları kullanılır; kaynağı Kumo2.15.0 paketidir. Bloklar bu depoda
sahiplenilir; sonraki CLI kurulumunda yerel erişilebilirlik ve action yerleşimi uyarlamalarını koruyun.
İnce global header, hesap bağlamı, gruplu/daraltılabilir sidebar, breadcrumb, kompakt kaynak tablosu
ve sağ hesap ayrıntıları düzeni kullanılır. Yerel promosyon/hero kartları ve sabit Tailwind renkleri yoktur.
Huzstudio kimliği korunur; Cloudflare ürünleri veya işlevsiz destek/ürün bağlantıları kopyalanmaz.
Sidebar mobile dialog odak/Escape davranışı Kumo tarafından yönetilir; link gezinmesi Next LinkProvider
ile entegredir. Yerel menü araması yalnız aktörün görebildiği sayfaları filtreler.

Referans: https://kumo-ui.com/components/sidebar/ ve https://kumo-ui.com/blocks/page-header/.

## Zorunlu UI standardı ve tema

[UI standardı](ui-standard.md) bütün ajanlar için bağlayıcıdır. Açık/Koyu/Sistem tercihi
host-only bir yıllık cookie ile tarayıcıda saklanır. SSR + CSP nonce taşıyan sabit başlangıç
script'i ilk görünümü belirler; ThemeProvider sistem değişimini izler. Kumo html data-mode
attribute'u bütün sayfa ve portalları birlikte boyar. Tercih backend'e gönderilmez.

## Organizasyon, ürün ve operasyon entegrasyonu

ADR-0021 ve backend docs/admin-integration-v2.md sözleşmesi uygulanır. Organizasyon/ürün
verisinin sahibi PlatformApi; kimlik verilerinin sahibi ayrı PublicApi/AdminApi'dir. Frontend
yalnız AdminApi/BFF kanalını kullanır, başka servis DB'sine veya Grafana'ya doğrudan erişmez.
BFF method/path allowlist'i kaynak kimliklerini sınırlar; public MFA ve keyfi sorgu yollarını açmaz.
Ayrı izinler ve ayrıntılar [yönetim kapsamındadır](platform-management.md).

## Kullanıcı destek sınırı

Genel kullanıcı listesinde güvenlik ve görsel bağlantıları ayrı izinlerle açılır.
Güvenlik ekranı yalnız güvenlik durumunu gösterir; oturum/kimlik sırları gösterilmez.
Görsel önizlemesi özel, önbelleksiz BFF bağlantısından WebP olarak gelir; R2 anahtarı dönmez.
Kaldırma CSRF ve metadata ETag gerektirir. Başarısız onaylar dialog'u kapatmaz.
Tarayıcı iptali BFF upstream bağlantısına kadar iletilir; altı saniye üst sınır korunur.
