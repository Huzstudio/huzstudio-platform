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


## Commercial catalog (ADR-0050)

`products.dine.billing.catalog.manage` is a separate sensitive permission; billing.manage
alone cannot change prices or discounts. It is never added to existing Viewer/AccessManager
or custom roles. SuperAdmin resolves the live catalog. Reads require billing.read.
The BFF exposes GET catalog/products, discounts and catalog/commands; POST catalog/preview,
catalog/commands and catalog/commands/{commandId}/reconcile under /admin/v1/dine/billing.
Write admission rechecks the actor under the security lock, commits audit intent first,
and signs the exact method/path/body for Dine. CSRF, body and response budgets are preserved.
Legacy direct discount write routes are removed in favour of the preview/command protocol.
Dine owns all pricing/discount rules and durable commands; AdminApi never queries its DB.
New-sales pricing does not bulk change existing subscription prices. Provider write access
requires products:write and discounts:write; credentials remain server-only.
