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

## Uzaktan destek

İşletme detayındaki düzenleme, yayın, medya/domain ve yedek akışları
[dine-support.md](dine-support.md) ve ADR-0044 ile eklenmiştir. İlk salt okunur
kapsamın üstüne ayrı izinlerle açılır.
