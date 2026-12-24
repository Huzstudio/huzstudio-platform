# MMOS ana platform alt alan adı

Yetki: [ADR-0040](../decisions/0040-mmos-primary-platform-host.md).
Hedef `mmos-dine.huzstudio.com`; eski adres
`mmos-dine.preview-dine.huzstudio.com` yeni adrese yönlendirilir.

Backend'de `DomainIngress__PlatformDomainOverrides__mmos-dine=huzstudio.com`,
web'de `DINE_PUBLIC_PLATFORM_DOMAIN_OVERRIDES={"mmos-dine":"huzstudio.com"}`
yalnız bu etiketi değiştirir. Genel namespace `preview-dine.huzstudio.com` olarak
kalır. MMOS custom domain'i `mmos.coffee`, QR kimliği ve yayın snapshot'ları korunur.

Sıra: ayrı DNS-01 sertifikası → yeni web/backend kalite ve dağıtımı → root-only
runtime/Nginx/domain-row geri dönüş kopyaları → kesin host ingress ve eşleşen runtime
politikası → yalnız yeni kesin DNS kaydı → gerçek Manual verifier ile açık
`--activate-platform-host` komutu → menü/medya/QR/redirect kabulü.

İlk incelemede MMOS'un platform adresi aktif değildi ve verified URL boştu;
custom domain pending idi. Bu nedenle yalnız bir DNS alias'ı veya sahte active
alanı yeterli değildir. Operatör komutu gerçek DNS/IP/TLS/application proof'undan
sonra yalnız platform binding alanlarını günceller; işletme taslağını yayınlamaz.

Geri dönüşte yalnız MMOS'un yeni kesin DNS kaydı ve bu göreve ait runtime/ingress
değişiklikleri geri alınır. Domain row root-only önceki kayda compare-and-set ile
döndürülebilir. Wildcard, diğer müşteri domainleri veya kullanıcı menü değişiklikleri
geri alınmaz. Operatör kopyaları sunucuda root-only, DNS receipt'i yerel `.assets/`
altında Git dışında tutulur.

Aynı görev sırasında bildirilen ürün detayındaki "Kayıt bulunamadı" sorunu,
aktarılmış 120 üründe redundant `category_id` bulunmamasından kaynaklandı.
Backend kategori bağını mevcut menü ağacından türetir; toplu veri yeniden aktarımı
veya ürün kimliği/fiyat/seçenek değişimi yapılmaz. Gerçek PostgreSQL regresyon testi
okuma, kategori çözümleme, storage'ın okumada değişmemesi ve kaydetmeyi kapsar.

## Gerçek kabul sonucu

25 Ekim 2026 geçiş tamamlandı. Kesin MMOS A kaydı `192.0.2.10`, DNS-only,
TTL 300; wildcard değişmedi. Ayrı Let's Encrypt sertifikası 23 Ocak 2027'ye kadar
geçerli. Backend'in kendi CLI'si gerçek DNS/TLS/application proof ile aktivasyonu
yaptı; önce/sonra domain row karşılaştırması yalnız platform binding/version
alanlarının değiştiğini doğruladı. Root-only geri dönüş kaydı iki sunucuda
`/var/lib/huzstudio/{deploy,frontend-deploy}/mmos-host-20261025/` altındadır.

Backend `027dbbf`, web `3ae2955` linux/amd64 imajları mevcut deploy helper'larıyla
sağlık kontrolünden geçerek dağıtıldı. GitHub Actions ödeme/harcama limiti nedeniyle
runner başlatmadı; CI başarılı gösterilmedi. Temiz commit kopyalarında yerel 106
backend, 274 web ve 256 tarayıcı testi geçti; Docker production build'leri başarılı.
Son public-lookup düzeltmesi ayrıca adres testleri, lint, typecheck ve Linux Docker
production build ile doğrulandı. Kullanıcının ilgisiz çalışma değişiklikleri image'a
katılmadı. Faturalandırma ayarları değiştirilmedi.

Canlı Safari'de MMOS ürün detayı fiyat ve seçenekleriyle açıldı. Kullanıcının sonraki
"Single Espressoo" güncellemesi taslakta ve yayın snapshot'ında eşleşiyor; 19000 minor
unit fiyat korunuyor. Önceki kurulum hatası, aktif olmayan platform domaininin
otomatik yeniden yayını engellemesiydi; gerçek host aktivasyonu bu koşulu giderdi.
Operatör ürün adı/fiyatını değiştirmedi veya formu göndermedi.

Yeni public menü HTTPS 200 ile MMOS markasını ve güncellenmiş ürünü render ediyor;
API 1 yayın / 120 ürün döndürüyor. Eski preview adresi yeni hosta 307 yönleniyor.
Mevcut restoran UUID'siyle stable QR endpoint'i yeni MMOS hostunu döndürüyor.
`mmos.coffee`, diğer restoranlar, kimlik/tokenlar ve legacy verileri değişmedi.

## mmos.coffee DNS geçişinin başlangıcı

Kullanıcı 25 Ekim'de GoDaddy kök A kaydını 192.0.2.10 yaptı. Yetkili NS'ler ilk
kontrolde farklı yanıt verdi. Yeni sunucuda HTTP ACME ingress ve 23 Ocak 2027'ye
kadar geçerli ayrı Let's Encrypt sertifikası oluşturuldu. Yeni IP'de HTTPS doğrulandı.
`ops/hetzner/mmos-coffee.conf` geçici 302 ile çalışan MMOS platform hostuna gider;
DNS yayılımından sonra eski yayın yerine güncel yayın açılır. Custom domain henüz
backend'de aktif gösterilmez. Yeni TXT sahiplik kaydı operatör/kullanıcı tarafından
GoDaddy'de uygulanmalıdır; verifier atlanmaz. www hâlâ ayrı legacy CNAME'dir.

25 Ekim devamı: Kullanıcı yeni TXT değerini GoDaddy'de uyguladı; iki authoritative
NS aynı beklenen değeri döndürdü. Kök özel domain ingress'i orijinal Host'u koruyan
Dine proxy'sine alındı; nginx syntax/reload geçti. Dine panelindeki gerçek
"Bağlantıyı kontrol et" akışı çalıştırıldı; backend DomainStatus=active doğrulandı.
Public `https://mmos.coffee/` HTTP 200 ile güncel ürünleri render ediyor; Next 404
fallback'i yok. Geçici platform-domain yönlendirmesi kaldırıldı. www ayrı legacy
CNAME olarak kaldı; bu kabul yalnız kök domaini kapsar.
