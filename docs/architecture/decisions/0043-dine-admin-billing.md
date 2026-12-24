# ADR-0043: Merkezi Dine abonelik ve ödeme yönetimi

Durum: Kabul edildi. Tarih: 26 Ekim 2026.

Kullanıcı Free/Pro ve aylık/yıllık abonelikler için kullanıcılarla ilişkili ayrıntılı
bir yönetim tablosu ve ödeme altyapısının merkezi yönetimini istedi. Sonraki açık
onayı kontrollü abonelik iptali/yenileme, plan değişikliği ve iadeleri kapsar.
Bu yetki, gerçek müşteri üzerinde test tahsilatı/iadesi yapılması anlamına gelmez.

## Veri sahipliği ve görünürlük

Abonelik organizasyona aittir. Aynı kullanıcının işletmelerinin planları farklı
olabilir. Panel işletme/abonelik satırında sahip kullanıcıları gösterir; kullanıcıya
tek bir küresel Pro bayrağı atanmaz. Dine yerel erişim modelinin, Polar finansal
kaynakların, Platform üyeliklerin, Public Identity kullanıcı özetinin sahibidir.
Hiçbir host başka servisin DB'sine bağlanmaz.

`/admin/v1/dine/billing` altında abonelik listesi, detay, Polar doğrulaması,
faturalama müşterisi/kartın maskeli özeti, ödemeler/iadeler, fatura indirme,
altyapı ve katalog görünümleri sunulur. Ham kart verisi, merchant/customer token'ı,
webhook sırrı, invoice sağlayıcı URL'si ve ham müşteri ayarları dışarı çıkarılmaz.
Sahip özeti ayrı, sınırlı iç assertion kapsamlarıyla okunur; kişi başına profil
API çağrısı yapılmaz. Listede 25 işletme, işletme başına ilk 5 sahip ve kesilme
bilgisi vardır. Kaynak kesintisi boş/başarılı sahip listesi gibi gösterilmez.

Mevcut Free/Pro erişimi ile kayıtlı dönem ve sağlayıcı durumu ayrı alanlardır.
Süresi bitmiş ücretli plan, mevcut Pro erişimi olarak sunulmaz. Yerel kayıt ile
anlık Polar sorgusunun zamanı ayrıdır. Tutarlar para biriminin en küçük biriminde
saklanır; farklı para birimleri tek bir gelir toplamına eklenmez.

## Yetki ve servis sınırı

- `products.dine.billing.read`: ticari abonelik, temel sahip adı/e-posta, ödeme,
  maskeli kart/faturalama ve sır içermeyen yapılandırma okuma.
- `products.dine.billing.manage`: iptal/yenileme, sonraki dönem plan değişikliği,
  eşitleme ve mevcut komutun sağlayıcı sonucu ile mutabakatı.
- `products.dine.billing.refund`: iade önizleme ve gönderme.

Yerleşik Viewer/AccessManager rollerine izin eklenmez. AdminApi mevcut oturum ve
güncel izinleri denetler, yazma kabulünü admin güvenlik kilidi altında denetim
kaydıyla kalıcılaştırır. CSRF/Origin ve BFF method/path allowlist'i korunur.
Dine iç endpoint'i yalnız imzalı servis isteği alır. GET mevcut ADR-0041 protokolünü
kullanır; POST mesajı tam olarak
`dine-billing.write\n{actor}\n{Unix saniye}\nPOST\n{PathAndQuery}\n{SHA256 gövde HEX}`
olur. Aynı ayrı yönetim anahtarı, 30 saniye/5 saniye saat toleransı, sabit süreli
imza kontrolü ve 16 KiB gövde üst sınırı vardır. Yazma imzası GET yerine geçmez;
gövde değiştirilirse istek reddedilir. İç yollar gateway'de yayınlanmaz.

## Kontrollü işlemler

Önizleme; aktör, işletme/organizasyon, yerel sürüm, işlem, sipariş, dönem/tutar,
para birimi ve kanonik sağlayıcı kaydının hash'ini 10 dakikalık korumalı teklife
bağlar. Kullanıcı gerekçesi ve açık onay gerekir. Gönderimde sürüm, sahiplik,
sağlayıcı durumu ve plan fiyatı tekrar doğrulanır.

Dine `BillingCommands` tablosuna aktör, işlem, hedef, gerekçe, durum, sağlayıcı
referansı ve zamanları yazar. Benzersiz komut kimliği ve istek hash'i; cevap
kaybolduğunda aynı komutun ikinci kez gönderilmesini önler. Dış POST/PATCH öncesi
rezervasyon commit edilir. Sonucu belirsiz veya sağlayıcıda bekleyen komut,
aynı işletmede yeni komutları ve müşteri tarafından çakışan abonelik yazmalarını
engeller. HTTP zaman aşımı para hareketinin başarısız olduğunun kanıtı sayılmaz.

Yenileme iptali dönem sonundadır; Pro günleri kesilmez. Plan değişikliği yalnız
`next_period` ile uygulanır; anlık proration/tahsilat yapılmaz. İade yalnız işletmeye
ve Dine ürününe ait ödenmiş siparişte, kalan vergi hariç matrah sınırında yapılır.
Polar vergiyi hesaplar; iade aboneliği kendiliğinden iptal etmez ve benefits revoke
edilmez. Merchant iadeye `dine_admin_command_id` metadata'sı eklenir.

Mutabakat yeni ödeme göndermez: iade için aynı komut metadata'sı, sipariş,
müşteri, tutar ve para birimi; abonelik değişikliği için doğrulanmış kanonik
hedef durum eşleşmelidir. Eşleşen sonuç yoksa rezervasyon silinmez ve komut
körü körüne tekrar edilmez. Başlangıçta `pending` kalıp süreç çökerse aynı kural
geçerlidir. Kaynak taraflı belirsizlik operatöre açık gösterilir.

## Sınırlar ve kabul

Fiyatlar ve satış kapısı görüntülenir; fiyat/kupon/merchant sırrı değiştirme,
manuel Free→Pro bağışı veya keyfi sağlayıcı proxy'si açılmaz. Fatura, mevcut
SSRF korumalı indirme hattından en çok 10 MiB PDF olarak geçer. BFF'nin diğer
JSON yanıtlarının bütçesi genişletilmez. Başarılı yerel billing olayları webhook
tesliminin tamamının kanıtı olarak sunulmaz. İmzası doğrulanan yeni webhook teslimlerinin
processing/processed/no_change/ignored/failed sonucu ayrıca kaydedilir; gövde/başlık
saklanmaz. Mutabakat komut en az iki dakikalık olduğunda yapılabilir.

İmza/gövde, actor/organizasyon, CSRF/izin ayrımı, eski teklif, fiyat değişimi,
komut tekrarı, kayıp yanıt ve mutabakat testleri sentetik sağlayıcı yanıtları ve
izole gerçek PostgreSQL ile çalışır. Tarayıcı testleri gerçek AdminApi/BFF/Dine
zinciri kullanır. Canlı kontrolde yalnız okumalar yapılır; gerçek müşteri iadesi,
iptali veya tahsilatı doğrulama amacıyla tetiklenmez.

Uygulama ve canlı doğrulama: [26 Ekim kabul kaydı](../dine/admin-billing-acceptance-20261026.md).

30 Ekim 2026: Kullanıcının kapsamlı fiyat ve kupon yönetimi talebiyle, yukarıdaki
fiyat/kupon yazma sınırı yalnız kontrollü ticari katalog yüzeyi için
[ADR-0050](0050-dine-commercial-catalog-management.md) ile genişletildi.
