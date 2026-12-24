# ADR-0020: Next.js yönetim arayüzü ve ayrı sunucu BFF sınırı

Durum: Kabul edildi — kullanıcı Next.js/Kumo yönetim arayüzü ve ayrı backend/frontend sunucuları istedi.

## Karar

src/huzstudio-admin bağımsız, özel Git deposudur. Next.js App Router, TypeScript ve Kumo kullanır.
Önceki API-only sınırı bu açık frontend talebiyle genişletildi. Backend servisleri bir sunucuda,
frontend uygulamaları ayrı frontend sunucusunda çalışabilecek; fiziksel sunucu paylaşımı kimlik,
credential, servis ve veri sahipliği sınırlarını kaldırmaz. Henüz sunucu/DNS/canlı dağıtım yoktur.

Tarayıcı yalnız admin.huzstudio.com origin'ine bağlanır. Next.js BFF açık izinli yönetim yollarını
sunucudan api.huzstudio.com/backend hedefine taşır. Backend adresi runtime server-only ayardır;
Next.js statik export değildir. Geniş CORS veya .huzstudio.com ortak cookie kullanılmaz.
Yalnız admin session/CSRF cookie'leri aktarılır, HttpOnly/host-only/Secure/Strict korunur.
Yazmalarda tam eşleşen frontend Origin ve backend CSRF doğrulanır. Login/kurtarma/anahtar verisi
loglanmaz; kimlik verisi/yanıtları cache edilmez. Backend her istekte asıl yetki kontrolünü yapar.

Panel yönetici/rol/oturum/audit/özellik API'lerini kullanır. Kullanıcı listesi sahibi PublicApi'dir;
AdminApi public DB'ye erişmez. Bu okuma için ayrı kısa ömürlü, yalnız sunucular arası management
assertion ve platform.users.read izni kullanılır; genel kullanıcı bearer/cookie'si kabul edilmez.
Assertion yalnız sabit issuer/audience/algoritma/amaç ve en çok 30 saniye ömürle geçerlidir;
anahtarı public/admin cookie ve OIDC anahtarlarından ayrıdır. HTTPS/özel ağ canlı işletim koşuludur.
Arayüzde gizlenen düğme güvenlik sınırı değildir. Yeni iş alanları ayrı izin ve sahip servis API'si ister.

## Doğrulama ve sınırlar

Üretim derlemesi, tür/lint/bağımlılık kontrolleri, BFF origin/path/cookie/timeout testleri ve
iki ayrı portlu gerçek backend ile browser login/yetki/listeler doğrulanır. Hazır olmayan
özellikler açık durumla sunulur; örnek kullanıcı veya uydurma metrik gösterilmez. MFA, ürün iş
akışları, organizasyon yönetimi, müşteri adına giriş ve canlı deployment bu kararla eklenmez.

Kaynaklar: [Kumo kurulumu](https://kumo-ui.com/installation/),
[Next.js self-hosting](https://nextjs.org/docs/app/guides/self-hosting).
