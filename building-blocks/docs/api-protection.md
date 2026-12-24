# API host koruma profili

Huzstudio.AspNetCore 0.2.0, JSON-only Minimal API host için açıkça seçilen kaynak ve ingress politikasıdır.
0.1.0 hata/trace API'leri korunur; yeni profil kendiliğinden etkinleşmez. Registry yayını yoktur.
Platform ve ürün API'lerinde aynı teknik sınırların uygulanması içindir; auth veya iş kuralı içermez.

## Kullanım ve sıra

```csharp
builder.Services.AddHuzstudioApi();
builder.AddHuzstudioApiProtection(new ApiProtectionOptions
{
    AllowedHosts = ["api.example.com"],
    CorsOrigins = ["https://admin.example.com"]
});
var app = builder.Build();
app.UseHuzstudioApi();
app.UseHuzstudioApiProtection();
app.UseRouting();
app.UseHuzstudioApiLimits();
// Gerçek host: authentication, authorization ve endpoint kayıtları ayrıca yapılır.
```

AllowedHosts zorunlu, tam DNS/IPv4 adlarıdır; wildcard/port kabul edilmez. Üretim adresleri
pakette sabit değildir. HTTPS zorunluluğu sadece Development/Testing ortamında kapatılabilir.
HTTP isteği redirect yerine 400 olur. TLS/sertifika kurulumu bu paket tarafından yapılmaz.
TrustedProxies varsayılan boş: forwarded headers kapalıdır. Açık IP listesi verilirse tek hop
X-Forwarded-For ve X-Forwarded-Proto, eşit başlık zinciriyle kabul edilir; forwarded host kabul edilmez.
Proxy zinciri/edge kurulumu gerçek dağıtımda ayrıca sınanmalıdır; proxy adresi kullanıcı girdisi olamaz.
Yapılandırma başlangıçta doğrulanır ve snapshot alınır. Profil aynı host'a bir kez eklenir.

## Başlangıç sınırları

| Kontrol | Varsayılan |
| --- | --- |
| Gövde | 1 MiB; beyan edilen ve okunan gerçek byte sayısı |
| Eşzamanlı istek | Instance başına 64, kuyruk 0 |
| Sabit pencere kotası | Instance başına 300/dakika, kuyruk 0 |
| İstek süresi | 10 saniye, işbirlikçi iptal; yerel deadline 503 |
| Kestrel bağlantı | 128 |
| Başlık | 16 KiB toplam, 64 adet; request line 4096 byte |
| Başlık / keepalive süresi | 10 / 30 saniye |
| JSON derinliği | 32 |
| Dış HTTP | 3 saniye toplam, 1 saniye bağlantı, sunucu başına 16 bağlantı |

Bunlar başlangıç politikasıdır; kapasite/SLO veya DDoS koruması garantisi değildir. Quota IP/kullanıcı
bazlı değildir, replikalar arasında paylaşılmaz ve sabit pencere sınırında burst olabilir.
İstekler 429 ile reddedilir; hesaplanabildiğinde Retry-After döner. Önce concurrency izni alınır.
Timeout RequestAborted üzerinden çalışır: endpoint ve alt çağrılar token'ı kullanmalıdır.
Token'ı yok sayan kod zorla durdurulmaz; başlamış yanıt için güvenli hata gövdesi garanti edilmez.
Debugger altında native timeout devre dışı olabilir. Native Kestrel limitleri alternatif sunucularda
uygulanmış sayılmaz; gövde okuma sınırı middleware tarafından ayrıca korunur, buffer oluşturulmaz.
Sıkıştırılmış istek gövdeleri identity dışında 415 ile reddedilir; decompression etkinleştirilmez.
Streaming/dosya yükleme bu profilin kapsamı dışındadır.

## Güvenlik ve veri gizliliği

CORS yalnızca açık origin listesiyle çalışır, credential izni yoktur. CORS kimlik/yetki kontrolü değildir.
Cookie tabanlı oturum seçilirse CSRF ve credential politikası ayrı tasarlanır.
Yanıtlarda nosniff, no-referrer; cache tercihi yoksa no-store kullanılır. HTTPS zorunlu profilde
HTTPS yanıtına 180 günlük HSTS eklenir; includeSubDomains/preload uygulanmaz. Endpoint cache
açacaksa hassas veri izolasyonu ve geçersizleştirmeyi ayrıca tasarlar.
Kestrel Server başlığı kapalıdır; edge başlıkları ayrıca yönetilir.
Framework HTTP ve işlem telemetrisi kategorilerinde varsayılan Info logları bastırılır.
Bu filtreler bütün logger'ları temizlemez; host/provider ayarları veri gizliliğini korumalıdır.

Adlandırılmış HttpClient: ApiProtectionExtensions.OutboundClientName. Redirect, cookie ve otomatik
retry kapalıdır. Entegrasyon RequestAborted, hedef allowlist, DNS/ağ çıkış kuralları ve yanıt boyutu
sınırını kendisi uygulamalıdır; bu client tek başına SSRF koruması değildir.

## Doğrulama

MSTest; proxy sahteciliği, HTTPS/host, CORS, boyut/derinlik, sıkıştırılmış gövde, kota,
concurrency izinlerinin hata sonrası bırakılması ve işbirlikçi timeout davranışlarını sınar.
`python3 scripts/verify-http-load.py` yalnızca loopback Development örneğini açar ve kapatır:
100 istek/8 concurrency için p95 < 1000 ms yerel regresyon bütçesi, 400 istek/32 concurrency ile
429 davranışı ve gerçek Kestrel başlık sınırı doğrulanır. Bu üretim yük testi değildir.
Gerçek nupkg tüketimi de koruma profiliyle sınanır. Linux/macOS CI aynı kontrolleri çalıştırır.

Auth, organizasyon izolasyonu, PostgreSQL, dağıtık limit, gateway/TLS dağıtımı, exporter ve üretim
SLO doğrulaması henüz uygulanmamıştır. Üst sözleşme:
[host güvenliği ve performansı](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/host-security-performance.md).
