# Ortak form koruması

Widget/loader/lifecycle sahibi bağımsız `@huzstudio/turnstile-react` 0.1.0 paketidir;
`huzstudio-building-blocks/web/turnstile-react` kaynağından üretilen vendor/npm paketiyle tüketilir.
React peer dependency; Next.js/Kumo/auth bağımlılığı yoktur. Gelecek frontendler aynı paketi
kullanır; bu uygulamanın bileşenlerini veya widget kodunu kopyalamaz.

Panel `TurnstileChallenge` wrapper'ı config endpoint'i, Kumo hata/retry görünümü ve ortak tema
tercihini bağlar. Form yalnız action, reset revision ve token setter verir. Giriş, davet kabulü,
kurtarma ve parola yenileme bu bileşeni kullanır. `write` token'ı X-Turnstile-Token başlığına koyar;
form DTO/body'sine, URL'ye, cookie veya storage'a eklemez. Secret yalnız backend ortam ayarıdır.
NEXT_PUBLIC_TURNSTILE_SECRET_KEY gibi bir ayar yoktur; frontend build'e gerçek anahtar gerekmez.

Her işlemden sonra widget yenilenir. Expiry/error token'ı geçersiz kılar; yükleme hatası formu kapalı
tutar ve erişilebilir yenileme düğmesi gösterir. Unmount temizliği ortak pakettedir. Birden fazla
widget tek script kullanır. Config GET yalnız admin-auth/v1/challenge yolundan BFF ile gelir;
public realm endpoint'i proxy'ye açılmaz. BFF 2048 karakter token sınırı uygular, auth/CSRF korunur.
Nonce/strict-dynamic CSP devam eder; yalnız challenges.cloudflare.com frame/connect izni eklenir.

Cloudflare widget ayarında localhost'a izin verilmelidir. Yerel backend Turnstile ayarları yoksa
Development'ta kapalıdır; API'nin enabled=false yanıtı olmadan frontend kendi başına korumayı atlamaz.
Üretimde backend eksik/kapalı yapılandırmayı reddeder. Sağlayıcı gerçek başarı üretmediyse UI bunu
başarılı göstermez. Login otomatik testleri sentetik sağlayıcı script'ini yalnız test interception ile
kullanır; production paketinde test modu/sihirli token yoktur. Backend testleri gerçek ortak filtrede
Siteverify yanıtının action/hostname/zaman ve hata sınırlarını ayrıca doğrular.
