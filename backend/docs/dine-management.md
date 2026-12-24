# Dine merkezi yönetimi

İlk sürüm salt okunur işletme listesi, işletme detayı ve sorunlar ekranlarını sunar.
API: `GET /admin/v1/dine/businesses`, `/admin/v1/dine/businesses/{id}` ve
`/admin/v1/dine/issues`. İzin `products.dine.read`'dir; yerleşik Viewer ve
AccessManager rollerine eklenmez. Süper admin özel rol üzerinden açıkça atayabilir.

AdminApi ortamında `Management__DineBaseUrl` (Dine API HTTPS origin'i; yalnız
Development loopback HTTP kabul edilir) ve `Management__DineSigningKey` ayarlanır.
Dine API ortamında aynı `Management__DineSigningKey` gerekir. Anahtar diğer
servis sırlarından bağımsız, base64 en az 32 rastgele byte olmalıdır. Frontend'e
verilmez. Eksik yapılandırma admin ekranında servis hatası, iç uçta 401 üretir.
Startup anahtar biçimi/origin ayarlarını doğrular; migration gerekmez.

Dine iç uçları `/internal/admin/v1/dine/` altındadır; dış gateway üzerinden
 yayınlanmaz. AdminApi her okumada güncel yönetici iznini denetler, 30 saniyelik
aktör/yöntem/sorgu imzası üretir ve sonucu mevcut audit deposuna kaydeder.
Ham ayarlar, snapshot'lar, iletişim bilgileri ve provider/doğrulama sırları dönmez.

Liste pageSize 1–100 (varsayılan 25), search (işletme adı, en çok 100 karakter)
ve 15 dakikalık imzalı cursor kabul eder. Cursor aktör, arama, sayfa boyutu ve
liste türüne bağlıdır. Sorun görünümü istek başına en çok 500 işletme tarar;
boş sayfada da sonraki sayfa bağlantısı bulunabilir. Detay ilk 100 menü ve yayın
kaydını, kesilme bilgisini ve toplam medya/yedek sayısını gösterir.

Sorunlar: tamamlanmamış kurulum, kurulum tamamlandığında yayın kaydı/etkin domain
bulunmaması, bekleyen özel domain ve gecikmiş/ödenmemiş abonelik durumu.
Bunlar canlı DNS/TLS, Platform erişim uygunluğu veya Polar mutabakat testi değildir.
Organizasyon ve sahipler ayrı organizasyon izniyle mevcut ekrandan incelenir.

Çapraz servis ve gerçek browser testi çalışma alanı kökünden:

```sh
python3 src/project-dine/huzstudio-dine-backend/scripts/verify-postgres.py \
  --post-check python3 /absolute/workspace/scripts/verify-dine-admin.py
```

Bu akış yalnız kendi geçici PostgreSQL ve API süreçlerini kullanır. Yerel admin
production build'i ve Playwright browser'ı hazır olmalıdır. Ekran görüntüleri
`/tmp/huzstudio-dine-*.png` altında üretilir; production kabulü değildir.

## Operator support — ADR-0044

Explicit /admin/v1/dine/support/{organizationId}/... routes add customer
workspace/content editing, publication, media/domains, backups and support
notes/history. Dine remains the sole data owner. The six new support/content/
publication/domains/media/backups grants are excluded from built-in roles.
Every write requires support.read plus its specific grant, CSRF, reason and
a UUID command. Deleting a menu also requires publication.manage. Initializing
a workspace requires organizations.read and verifies the organization through
the existing signed Platform management API.

AdminApi persists intent under the security lock before calling Dine, signs the
method/path/body/actor/reason/command, and audits its result. The Dine command
reservation handles replay and unknown outcomes. Other admin writes retain
their 16 KiB stream limit. Support body limits are 2 MiB (8 MiB for media);
bounded no-store JSON/WebP replies and an 8-second internal deadline apply.

Deploy the compatible Dine API with its explicit AdminDineSupport migration
before exposing the new frontend workflow. Existing Dine origin/key settings
are reused; no customer login cookie or impersonation token is issued.
DineSupportAccessTests cover read/write grants, CSRF and existing body limits.
