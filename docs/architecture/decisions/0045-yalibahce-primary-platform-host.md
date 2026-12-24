# ADR-0045: Yalıbahçe için ana platform alt alan adı

Durum: Kabul edildi. Tarih: 26 Ekim 2026.

Kullanıcı Yalıbahçe adresini açıkça `yalibahcemudanya-dine.huzstudio.com` olarak
istedi. Bu kesin hostname için DNS/TLS/ingress ve sunucu yönetimli web/backend
adres eşlemesi hazırlanır. Önceki `yalibahcemudanya-dine.preview-dine.huzstudio.com`
adresi yeni adrese yönlendirilir. MMOS eşlemesi ve genel preview namespace korunur.

ADR-0040'taki etiket bazlı override mekanizması kullanılır; uygulama kodu veya
genel wildcard politikası değiştirilmez. Mevcut organizasyonun platform binding'i
DNS/TLS/application proof ile gerçek operatör aktivasyonundan geçirilir. Üyelik,
kullanıcı, işletme bilgileri, menüler ve yayın durumu korunur. Bu adres düzeltmesi
taslak menüyü kendiliğinden yayınlamaz.

## Gerçek doğrulama

Kesin A kaydı `192.0.2.10`, DNS-only/TTL300 olarak oluşturuldu. Önce/sonra
kontrolünde MMOS kaydı ve zone wildcard değişmedi. Ayrı Let's Encrypt sertifikası
24 Ocak 2027'ye kadar geçerli; otomatik yenileme yapılandırıldı.

Web override haritasına ve backend'in etiket bazlı override ayarına Yalıbahçe
eklendi. Nginx kesin host ingress'i ve eski preview'den 307 yönlendirmesi hazırlandı.
Uzun hostname için `server_names_hash_bucket_size 128` ayarlandı; gerçek `nginx -t`,
Compose config/health ve HTTPS kontrolleri geçti. Uygulama imajları değiştirilmedi.

Backend'in `--activate-platform-host` komutu gerçek DNS/TLS/application proof ile
başarılı oldu. Domain row karşılaştırmasında yalnız VerifiedPlatformUrl/Version
değişti; mevcut active durumu, işletme bilgileri, QR ve yayın korundu. Tarayıcıda
alan adı paneli yeni hostname'i hem bağlantıda hem form son ekinde ve Etkin
durumda gösteriyor. Kaynak IP'de gerçek HTTPS ile Yalıbahçe menüsü ve MMOS
menüsü doğrulandı; Cloudflare public resolver yeni A kaydını döndürüyor.
Bazı yerel resolver'ların önceki olumsuz DNS cache'i anında temizlenmeyebilir.

Operatör geri dönüş kopyaları sunucularda root-only
`/var/lib/huzstudio/{deploy,frontend-deploy}/yalibahce-host-20261026*/`
altındadır. Yerel DNS/domain kayıtları `.assets/yalibahce-host-20261026/` içinde
Git dışında saklanır. DNS/TLS/ingress işlemi kullanıcı talebindeki kesin hostla
sınırlıdır.
