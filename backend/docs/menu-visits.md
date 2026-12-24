# Menü ziyaret kayıtları

Dine kendi PostgreSQL verisinde ziyaretleri saklar. `MenuVisits` anonim tarayıcı
kodu, işletme/menü kimliği, hostname, IP (biliniyorsa), cihaz/tarayıcı/OS sınıfı ve
UTC zamanı içerir. Ham user-agent, referrer, URL query veya hesap kimliği tutulmaz.
Ayrıntılar yalnız son 30 gün sorgulanır; saatlik worker 5.000 satırlık batch'lerle
eski kayıtları siler (pass başına en çok 100.000). Worker hatası sabit olayla
bildirilir; query sınırı eski kaydı temizleme gecikse de göstermez.

`MenuVisitTotals` yalnız menü kimliği, işletme kimliği ve toplam sayıyı süresiz tutar.
Ayrıntı temizliği, domain/menü kaldırılması sayacı azaltmaz. Yedekleme bu iki tabloyu
da kapsamalıdır. Toplamlar feature'ın etkinleşmesinden başlar; geçmiş tahmin edilmez.
Ziyaretçi tekrar sayısı aynı işletmedeki son 30 günlük kayıtlardan hesaplanır.

## Toplama

Web yalnız görünür yayınlanmış menü açılışında POST eder; metadata, medya, HEAD,
RSC yenilemeleri ve prefetch otomatik sayılmaz. Yeniden sayfa açma yeni olaydır.
Tarayıcı cookie'si host-only HttpOnly SameSite=Strict, 30 gün ve imzalıdır.
İşletme kapsamlı hash ile farklı işletmeler arasında ortak ziyaretçi kodu verilmez.

Web sunucusu `DINE_VISIT_SIGNING_KEY`, API `Visits__IngestionKey` kullanır:
aynı, bağımsız, base64 en az 32 rastgele byte. Gövde UTF-8 JSON; HMAC-SHA256 mesajı
`menu-visit.write\n{unixSeconds}\n{exactBody}`. `X-Visit-Time` ve hex
`X-Visit-Signature` başlıkları kullanılır; 30 saniye geçmiş/5 saniye ileri kabul edilir.
`POST /dine/v1/public/menu-visits` en çok 4 KiB kabul eder. Yayın/domain/ürün erişimi
backend'de tekrar denetlenir. Olay UUID'si unique'tir; ayrıntı INSERT ve toplam
artışı tek DB transaction'ıdır. Aynı olay retry/replay ile tekrar sayılmaz.
Analitik başarısızlığı menü kullanımını kesmez; sayılar garantili kişi sayısı değildir.

## Yönetim

`GET /admin/v1/dine/visits` ve `/visit-totals`, ayrı
`products.dine.visits.read` izni ister. AdminApi, mevcut management imzasıyla
`/internal/admin/v1/dine/` yolundan okur. PII okumaları mevcut admin audit'e yazılır.
İşletme okuma izni bu izni vermez; yerleşik Viewer/AccessManager'a otomatik eklenmez.

pageSize 1–100 (25), restaurantId/menuId UUID, hostname tam eşleşme, menuName
alt dize filtreleri vardır. Ziyaretlerde visitor (64 hex), device
mobile/tablet/desktop/bot/unknown, from/to ISO UTC kullanılır. Sabit sıralama
ziyaretlerde CreatedAt/Id azalan; toplamlarda MenuId artandır. İmzalı cursor 15
dakikalık ve aktör/filtre/sayfa boyutu/liste türüne bağlıdır. Snapshot garantisi yoktur.
Ziyaretçi kodu ve IP audit veya genel uygulama loglarına yazılmaz.

## Devreye alma

`--migrate` açık migration komutunu yeni API imajıyla, ayrı migrator env ile çalıştırın.
Web `DINE_VISIT_IP_HEADER` yalnız güvenilir ingress'in yeniden yazdığı tek-IP
başlığına (mevcut Nginx için `x-real-ip`) ayarlanır. Uygulama portları loopback/private
kalmalıdır. Ayar yoksa IP null'dır; virgüllü X-Forwarded-For otomatik kullanılmaz.
Eksik ingestion anahtarı kayıt endpoint'ini 401 yapar; web 503 verir, menü çalışır.
Yerel/CI sentetik testler gerçek müşteri verisini kullanmaz.
