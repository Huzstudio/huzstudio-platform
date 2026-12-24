# Merkezi abonelik ve ödeme yönetimi

Panel yolları `/billing/subscriptions`, `/billing/subscriptions/{businessId}`,
`/billing/orders`, `/billing/settings`'dir. Dine aboneliği işletme/organizasyona
aittir; aynı kullanıcının farklı işletmeleri farklı planlarda olabilir. Listede
sahip adı/e-posta, mevcut Free/Pro erişimi, aylık/yıllık dönem, sağlayıcı durumu,
başlangıç/dönem sonu/yenileme ve bekleyen plan/komut bilgileri bulunur.

## Yetkiler

`products.dine.billing.read` ticari kayıtları, temel sahip özetlerini, faturalama
adresi/vergi bilgisini ve yalnız kartın marka/son dört hane/son kullanma özetini
okur. `products.dine.billing.manage` iptal, yenileme, sonraki dönem plan değişikliği,
eşitleme ve mevcut komut mutabakatını; `products.dine.billing.refund` iadeyi açar.
Yazmalar okuma iznini de gerektirir. Viewer/AccessManager'a yeni izin verilmez;
süper admin özel rol ile açıkça atar. Root dinamik izin kataloğunu kullanır.

## Kaynaklar ve bütçeler

Tarayıcı → admin BFF → AdminApi → Dine iç yönetim API'si kullanılır.
Dine finansal kayıtları Polar'dan; AdminApi sahipleri ayrı Platform ve Public
Identity servislerinden sınırlı iç assertion kapsamlarıyla alır. Hiçbir çapraz DB
sorgusu yoktur. Abonelik listesinde 25 satır, ilk 5 sahip ve kesilme bilgisi vardır.
Filtrelenmiş tarama en fazla 500 işletmedir; boş sayfada devam cursor'ı bulunabilir.
Sahip kaynağı kesintisi `unavailable` olarak gösterilir.

Ödemeler Polar'da yalnız Dine aylık/yıllık ürünleriyle ve işletme seçiliyse
external_customer_id ile filtrelenir; dönen kayıtların ürün/sahipliği tekrar
kontrol edilir. Sayfalama 25'tir. Tutar/vergi/indirim/iade ve fatura indirilebilirliği
ayrıdır. Para birimleri karıştırılarak toplam gelir üretilmez. Fatura mevcut
allowlist/DNS-pin/credential taşımayan SSRF korumalı indirme hattından gelir;
PDF magic ve 10 MiB sınırı Dine/AdminApi/BFF katmanlarında korunur.

Dine'da aynı ayrı `Management__DineSigningKey` kullanılır. GET ADR-0041 imzası;
POST `dine-billing.write\n{actor}\n{unix saniye}\nPOST\n{PathAndQuery}\n{SHA256 gövde HEX}`
mesajıyla imzalanır. Gövde 16 KiB, imza 30 saniye geçmiş/5 saniye ileri sınırındadır.
İç uçlar dış gateway'de yayınlanmaz. Sırlar frontend'e veya loga çıkmaz.

## İşlem güvenliği

Önizleme aktör, işletme/organizasyon, sürüm, hedef sipariş/dönem/tutar ve kanonik
kaynak hash'ini on dakikalık korumalı teklife bağlar. Ayrı onay ve 5–500 karakter
kontrol karakteri içermeyen gerekçe gerekir. Gönderimde kaynak ve fiyat tekrar
okunur. İptal dönem sonundadır; plan değişikliği `next_period` kullanır ve anlık
proration yapmaz. İade kalan vergi hariç net matrahı aşamaz; vergiyi Polar hesaplar.
İade aboneliği iptal etmez veya benefits revoke etmez.

AdminApi komut kabulünü güvenlik kilidi altında güncel yetki ve audit ile
kalıcılaştırır. Dine `BillingCommands` rezervasyonunu dış yazmadan önce commit eder.
Aynı komut kimliği/aynı aktör/aynı gövde tekrarı dış isteği tekrar göndermez;
farklı içerik reddedilir. Komut sonucu pending/unknown/provider_pending ise aynı
işletmede yeni komut ve müşteri çakışan abonelik yazmaları engellenir.

Mutabakat yeni para hareketi göndermez. Komut en az iki dakikalık olmalıdır;
çalışmakta olan isteğin erken sonuçlandırılması önlenir. İadede komut metadata'sı,
sipariş/müşteri/tutar/para birimi; abonelikte kanonik hedef durum eşleşir. Sonuç
yoksa belirsizlik korunur; rezervasyon körlemesine temizlenmez. Geçmişte ilk 100
komut ve son 50 işletme billing olayı gösterilir. İşlem gerekçeleri kişisel veri
ve sır içermemelidir. Bu kayıtlar müşteri workspace'inin silinmesine cascade bağlı
değildir; ticari saklama politikası belirlenmeden otomatik purge yapılmaz.

## Altyapı ve webhook görünürlüğü

Ortam, satış kapısı, ürün kimlikleri, token/webhook sırrının yalnız yapılandırılmış
olma durumu, katalog fiyatları ve bekleyen komut sayısı okunur. Sır/fiyat/merchant
ayarları HTTP üzerinden değiştirilmez. Bu sürümden itibaren imzası doğrulanan
webhook teslimleri OperationEvents/Events içinde `billing_webhook` olarak
processing/processed/no_change/ignored/failed sonucuyla izlenir; gövde, başlık veya
secret kaydedilmez. İmzasız ve eski teslimler geçmişte bulunmaz. İşleme başarısızlığı
sağlayıcıya hata döner; otomatik başarılı yanıt verilmez. Çöken işlem processing
kalabilir ve başarı olarak gösterilmez.

## Kurulum ve doğrulama

Dine'da yeni `AdminBillingCommands` migration'ı ayrı owner credential ile açıkça
`--migrate` çalıştırılmalıdır; startup kendiliğinden migration yapmaz. Runtime
`BillingCommands` tablosuna diğer Dine tabloları gibi sınırlı DML erişimi kullanır.
Mevcut Polar/runtime anahtarları ve yönetim bağlantısı korunur.

İzole doğrulama: Dine `scripts/verify-postgres.py` finansal komut, tekrar, sahiplik,
eski sürüm, fiyat değişimi, kayıp yanıt, mutabakat ve imzalı HTTP testlerini çalıştırır.
Platform `scripts/verify-identity.py` yetki/CSRF ayrımını doğrular. Çalışma alanındaki
`verify-dine-admin.py --billing`, gerçek Dine/AdminApi/BFF browser akışını sentetik
Free/Pro kayıtlarıyla test eder. Canlı doğrulamada yalnız okumalar yapılır; gerçek
müşteri üzerinde iade, iptal veya tahsilat test edilmez.

## Fiyat ve kupon yönetimi (ADR-0050)

`/billing/products`, `/billing/discounts`, `/billing/catalog-history` menüleri
`products.dine.billing.read` ile açılır. Yazma ve mutabakat ayrı
`products.dine.billing.catalog.manage` izni ister. Eski billing.manage bu izni vermez.
SuperAdmin dinamik izin kataloğundan erişir; diğer hesaplara özel rolle açıkça atanır.

Ürün adı/açıklaması ve aynı para birimindeki yeni satış fiyatı değiştirilebilir.
Fiyat, aynı ürüne yeni sabit fiyat olarak yazılır; mevcut abonelikler topluca zamlanmaz.
Kupon oluşturma/düzenleme, yeni kullanımlara kapatma ve silme; yüzde/sabit tutar,
aylık/yıllık ürün seçimi, ilk/her/belirli ay ödeme süresi, başlangıç-bitiş,
toplam/müşteri başına kullanım sınırı ve sağlayıcı kullanım sayaçlarını kapsar.
Global veya başka ürünleri de kapsayan kuponlar gösterilmez/değiştirilmez.
Liste sağlayıcı sayfalarını izler; kapsam dışı kuponlar nedeniyle boş ara sayfa olabilir.
Sabit tutar için seçili ürünlerin para birimi aynı olmalıdır. Tarihler yerel saatten UTC'ye çevrilir.

POST `/admin/v1/dine/billing/catalog/preview` normalize edilmiş taslağı önizler.
POST `/catalog/commands` commandId/action/token/reason ile onaylanır.
GET `/catalog/products`, `/discounts?page=1`, `/catalog/commands?page=1` salt okunur.
POST `/catalog/commands/{commandId}/reconcile` reason ile yalnız GET mutabakatı yapar.
Tüm yollar `/admin/v1/dine/billing` önekine göre verilmiştir; BFF yalnız bunları açar.

Korumalı teklif aktör/ortam/ürün/kaynak hash'i ve 10 dakika süresine bağlıdır.
PostgreSQL kilidi ve kalıcı rezervasyon, aynı isteği ikinci kez sağlayıcıya göndermez.
Pending/unknown yeni katalog yazmalarını durdurur. Kesin 400/409/422 ve yetki reddi
rejected olarak tutulur; zaman aşımı/5xx/mismatched başarı unknown kalır.
Mutabakat iki dakika sonra en fazla 250 sağlayıcı kaydında tam metadata/içerik
uyumu arar; bulunamazsa yeni yazma yapmaz ve belirsizliği korur. Sonraki inceleme
aynı kaydı tekrar okuyabilir. Gerekçe/aktörlü mutabakat kayıtları da geçmişte tutulur.

Polar kapsamları products:read/write ve discounts:read/write gereklidir.
Anahtarın varlığı yazma yetkisinin kanıtı değildir; eksik yetki panelde başarı sayılmaz.
Dine `CommercialCatalogCommands` migration'ı açık owner/migrator adımıyla uygulanmalıdır.
Merchant sırları ve satış kapısı panelden değişmez. Gerçek müşteri üzerinde test kuponu,
fiyat değişikliği veya tahsilat yapılmaz.
