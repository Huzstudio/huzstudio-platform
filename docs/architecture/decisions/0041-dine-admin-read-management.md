# ADR-0041: Dine işletmeleri için merkezi yönetim okuma yüzeyi

Durum: Kabul edildi. Tarih: 25 Ekim 2026.

Kullanıcı merkezi admin panelinde işletme listesi, işletme detayı ve sorunlar
görünümünü backend desteğiyle istedi. Bu aşama salt okunurdur.

## Karar

Tarayıcı → mevcut admin BFF → AdminApi → Dine API yolu kullanılır. Dine kendi
veritabanının tek sahibidir; AdminApi ürün tablolarına bağlanmaz. Organizasyon
ve sahip ayrıntıları mevcut, ayrı izinli organizasyon ekranına bağlantıyla açılır.

- `products.dine.read` ayrı izindir. Root mevcut dinamik izin kataloğundan erişir;
  Viewer/AccessManager ve özel rollere otomatik verilmez. İzinli özel rol açıkça atanır.
- AdminApi `GET /admin/v1/dine/businesses`, `/businesses/{id}`, `/issues` sunar.
  Dine aynı yolları `/internal/admin/v1/dine/` altında sunar; gateway bu iç yolları yayınlamaz.
- AdminApi `Management:DineBaseUrl` ve iki backend aynı bağımsız
  `Management:DineSigningKey` kullanır. Anahtar base64 en az 32 rastgele byte'dır;
  frontend'e verilmez, mevcut kimlik/platform/introspection sırları yeniden kullanılmaz.
- Salt okunur imza protokolü HMAC-SHA256'dır. UTF-8 mesajı tam olarak
  `dine-management.read\n{actor UUID}\n{Unix saniye}\nGET\n{PathAndQuery}` olur.
  `X-Dine-Actor`, `X-Dine-Time`, `X-Dine-Signature` (hex) başlıkları kullanılır.
  En fazla 30 saniye eski / 5 saniye ileri istek kabul edilir; yöntem, aktör ve
  sorgu imzaya bağlıdır. Sabit süreli karşılaştırma yapılır. Aynı GET bu kısa
  pencerede tekrar okunabilir; protokol hiçbir yazma işlemini yetkilendirmez.
- HTTPS sabit origin, redirect/cookie kapalı HTTP istemcisi, 3 saniye bütçe ve
  512 KiB yanıt sınırı uygulanır. Eksik entegrasyon 503, imzasız iç istek 401'dir.
- Admin okuması aktör/hedef/sonuçla mevcut admin audit deposuna yazılır. Audit
  başarısızken veri yanıtı teslim edilmez. Arama metni ve müşteri ayarları loglanmaz.
- Liste `pageSize` 1–100, işletme adı alt dize araması (en çok 100 karakter),
  aktör/sorgu/liste türü/sayfa boyutuna bağlı imzalı 15 dakikalık cursor kullanır.
  PostgreSQL UUID artan sıralama vardır; snapshot garantisi yoktur.
- Sorun taraması istek başına en fazla 500 işletmedir. Boş sayfada da devam
  cursor'ı bulunabilir. Detay ilk 100 menü/yayın kaydını ve kesilme bilgisini verir.

## Görünür veri ve sınırlar

İşletme/organizasyon kimliği, işletme adı, kurulum, plan/abonelik durumu,
menü/yayın sayıları, domain kayıtları, menü metadata'sı ve görsel/yedek sayıları
seçilir. Ham ayarlar, müşteri iletişim bilgileri, provider kimlikleri, doğrulama
anahtarları, medya anahtarları, taslak veya yayın snapshot'ları dönmez.

Sorunlar mevcut kayıtların durumudur: eksik kurulum, tamamlanan kurulumda yayın
olmaması, etkin domain olmaması, bekleyen özel domain, past_due/unpaid ödeme.
Canlı DNS/TLS testi, yayın erişilebilirliği, Platform erişim hakkı veya Polar ile
anlık mutabakat değildir. Sahibi silinen işletme kurtarma, askıya alma, ödeme
ve domain yazmaları bu sürüme dahil değildir.

## Doğrulama

İmza/zaman/hedef/cursor bağlama, gerçek PostgreSQL arama/sayfalama/detay/gizlilik,
admin anonim/yetkisiz/izinli erişim ve audit testleri bulunur. Çapraz servis ve
Playwright akışı `scripts/verify-dine-admin.py` ile izole Dine PostgreSQL runner'ı
altında çalışır; sentetik kayıtlar, ayrı geçici kimlik DB'leri ve yerel servisler
kullanır. Bu testler canlı dağıtım veya production sır yapılandırması kanıtı değildir.
