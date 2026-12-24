# ADR-0024 — Ortak Turnstile koruması

Durum: Kabul edildi. Tarih: 2026-10-24.

Ürün bağımsız doğrulama Huzstudio.AspNetCore paketindedir. Minimal API endpoint'i
RequireHuzstudioTurnstile(action) ile korumayı seçer. Token X-Turnstile-Token başlığındadır;
BFF bu tek başlığı geçirir, doğrulama sahibi backend'dir. Auth, CSRF, rate limit ve izin kontrollerinin
yerini almaz. Makine/servis/OIDC token uçlarına otomatik uygulanmaz.

Siteverify sabit HTTPS adresine, yönlendirmesiz ve üç saniyelik toplam bütçeyle çağrılır.
Token tek kullanımlı ve en fazla 2048 karakterdir; success yanında beklenen action, izinli hostname
ve challenge zamanı doğrulanır. IP/forwarded başlıkları, kişisel veri veya cData gönderilmez.
Token/secret/provider gövdesi loglanmaz, DB'ye yazılmaz. Başarısız doğrulama 400, servis hatası 503.

Development'ta açıkça kapatılabilir; diğer ortamlarda kapatma veya eksik ayar startup hatasıdır.
Development testleri gerçek Cloudflare gerektirmez; sahte sağlayıcı yalnız test DI sınırındadır.
Gerçek anahtarlar ortam değişkenlerindedir. İstemci yalnız site key ve enabled bilgisi alır.
`@huzstudio/turnstile-react` building-blocks/web altında framework bağımsız React paketidir.
Registry seçilene kadar sürümlü npm pack çıktısı tüketicinin vendor/npm dizininden yüklenir;
React peer dependency olur. Panel wrapper yalnız kendi config, tema ve hata görünümünü sağlar.
Diğer frontendler aynı paketi tüketir, widget kodunu kopyalamaz. Panel ortak widget/loader üzerinden explicit render, reset, expiry/error ve unmount temizliği yapar.
Her gönderimden sonra yeni token gerekir. CSP yalnız challenges.cloudflare.com için gereken
frame/connect izinlerini açar; nonce/strict-dynamic ve diğer güvenlik sınırları korunur.

İlk tüketiciler: admin giriş/davet kabulü/parola kurtarma ve public kayıt/giriş/parola kurtarma.
Gelecek formlar aynı action sözleşmesi ve ortak bileşenle katılır; doğrulama kodu kopyalanmaz.
