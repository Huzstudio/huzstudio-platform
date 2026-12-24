# ADR-0009: API host koruması ve kaynak sınırları

Durum: Kabul edildi. Tarih: 23 Ekim 2026.

## Bağlam

Hata/trace paketi isteklerin kaynak tüketimini veya proxy güvenini sınırlamıyordu.
Auth ve ürün geliştirmesinden önce platform ve ürün API'leri için ortak teknik politika gerekir.
Kullanıcı bu güvenlik/performance temelinin uygulanmasını onayladı.

## Karar

[Host sözleşmesini](../host-security-performance.md) kabul ediyoruz. Huzstudio.AspNetCore 0.2.0
ayrı opt-in profil sunar; açık host/proxy/CORS yapılandırması, gövde/JSON/bağlantı sınırları,
instance kotası, concurrency, işbirlikçi deadline ve sınırlı dış HTTP client sağlar.
ASP.NET Core yerleşik middleware'leri kullanılır; yeni runtime paketi veya ürün servisi açılmaz.
Deadline 503'tür: yerel servis süresi dolması upstream gateway timeout'u değildir.

## Alternatifler ve sonuçlar

Sadece gateway sınırları servislerin kendi kaynaklarını korumaya yetmez. Dağıtık kota/Redis,
genel resilience framework'ü ve otomatik retry somut ihtiyaç olmadan eklenmez.
Kullanıcı/IP partition yerine tek instance partition kullanımı sınırsız anahtar belleğini önler;
bunun karşılığı adil kullanıcı kotası sağlamamasıdır. Varsayılanlar ölçülerek ayarlanacaktır.
Eski hata/trace API'si korunur; profil açıkça seçilir. Registry yayını yapılmaz.

## Doğrulama ve açık işler

Proxy spoof, host/HTTPS, CORS, gövde/JSON, 429/concurrency ve timeout testleri;
gerçek loopback Kestrel trafik/başlık smoke'u ve nupkg tüketimi CI'a eklenir.
Üretim SLO, auth/organizasyon izolasyonu, PostgreSQL, exporter ve edge dağıtımı açık kalır.
