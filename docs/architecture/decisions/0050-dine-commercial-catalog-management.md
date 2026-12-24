# ADR-0050: Dine fiyat ve kupon yönetimi

Durum: Kabul edildi. Tarih: 30 Ekim 2026.

Kullanıcı merkezi admin panelinde fiyat değişikliği ve kapsamlı indirim kuponu yönetimini
istedi. Bu karar ADR-0043'ün fiyat/kupon yazma kısıtını bu sınırlı katalog yüzeyi için genişletir.
Merchant sırları ve keyfi sağlayıcı proxy'si kapsam dışıdır.

## Kapsam ve sahiplik

Dine, Polar 2026-10 API üzerinden yalnız yapılandırılmış aylık/yıllık Pro ürünlerini yönetir.
AdminApi güncel oturum/izin ve CSRF denetimiyle imzalı iç API'ye gider; BFF açık allowlist kullanır.
`products.dine.billing.catalog.manage` ayrı hassas izindir; mevcut özel/yerleşik rollere otomatik
atanmaz. Okumalar `products.dine.billing.read` gerektirir. SuperAdmin canlı kataloğu kullanır.

Fiyat değişikliği aynı üründe yeni sabit fiyat oluşturur; eski fiyat yeni satıştan kaldırılır.
Para birimi mevcut ürünün para birimidir. Bu işlem mevcut abonelik fiyatlarını topluca değiştirmez;
plan geçişleri mevcut ayrı next-period akışına tabidir. Ürün adı/açıklaması düzenlenebilir;
kimlik, dönem, benefit ve merchant ayarları değiştirilemez.

Kuponlarda yüzde/sabit tutar, ilk ödeme/her ödeme/belirli ay süresi, başlangıç/bitiş,
toplam ve müşteri başına kullanım sınırı, aylık/yıllık/iki ürün kapsamı, oluşturma/düzenleme/
yeni kullanımlara kapatma/silme vardır. Global veya başka ürüne de etki eden kuponlar bu kanaldan
yönetilemez. Sabit tutarda seçili ürünlerin para birimi aynı olmalıdır. Kullanım sayaçları
sağlayıcıdan okunur; silme mevcut abonelik indirimlerini kaldırma iddiası taşımaz.

## Yazma güvenliği ve hata davranışı

Önizleme normalize edilmiş payload, aktör, ortam/ürün kimlikleri ve kaynak sürüm hash'ini
10 dakikalık korumalı teklife bağlar. Gönderim gerekçe, açık onay ve benzersiz komut ID ister.
Katalog komutu PostgreSQL advisory lock altında kalıcı rezerve edilir; aynı ID'nin aynı aktör/
istekle tekrarı sağlayıcıya ikinci yazma göndermez. Aynı anda yalnız bir katalog komutu yürür.
Kaynak değişmişse 412; geçersiz/eskimiş teklif 409; belirsiz sonuç yeni katalog yazmalarını engeller.
Provider'a yazma başladıktan sonra zaman aşımı başarı veya kesin başarısızlık sayılmaz.
Mutabakat yalnız GET ile, en az iki dakika sonra, komut metadata'sı ve istenen alanların tam
uyumuyla tamamlanır. Oluşturmada arama sayfalıdır; sonuç bulunamaması tekrar gönderme izni değildir.
Katalog komut geçmişi ayrı tabloda payload/aktör/gerekçe/durum/zaman tutar; sır ve kart verisi içermez.
Admin audit niyeti dış yazmadan önce commit edilir. Gerçek müşteri üzerinde test para hareketi yapılmaz.

## Doğrulama ve işletim

Sentetik Polar yanıtları, izole PostgreSQL, imza/CSRF/izin ve browser testleri kullanılır.
Polar anahtarı products:read/write ve discounts:read/write kapsamlarını gerektirir;
sadece token bulunması yazma yetkisinin kanıtı değildir. Canlı fiyat/kupon değişikliği test amacıyla yapılmaz.
Yeni tablo açık migration gerektirir; kaynak kodun push edilmesi canlı deployment kanıtı değildir.
