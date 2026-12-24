# ADR-0044: Dine merkezi uzaktan destek yönetimi

Durum: Kabul edildi. Tarih: 26 Ekim 2026.

Kullanıcı Dine işletmelerini, müşteri bilgilerini ve menülerini merkezi admin
panelinden uçtan uca düzenlemeyi açıkça istedi. ADR-0041 salt okunur yönetim
kanalı, mevcut Dine iş servisleriyle yazma yeteneklerine genişletilir.

Tarayıcı → admin BFF → AdminApi → Dine iç destek API sınırı korunur.
Müşteri hesabı taklit edilmez; yönetici hesabı ve izinleri işlemin aktörüdür.
Organizasyon/üyelik/ürün erişimi PlatformApi'de, Dine verisi Dine'da,
ödeme komutları ADR-0043 kanalında kalır. Çapraz DB sorgusu eklenmez.

Yeni izinler: products.dine.support.read, content.manage, publication.manage,
domains.manage, media.manage ve backups.manage (son beşinin de products.dine
öneki vardır). Yerleşik okuma/erişim rollerine verilmez. İçerik yönetimi yayın
yetkisi değildir: destek ürün düzenlemeleri taslaktadır; müşteri panelinin
mevcut ürün güncelleme davranışı korunur. Menü silme ayrıca yayın yetkisi ister.

İç destek istekleri aktör, zaman, HTTP yöntemi, kesin path/query, komut kimliği,
base64 gerekçe ve SHA256 gövde hash'iyle ayrı amaçlı HMAC imzasına bağlanır.
Yazmalar admin CSRF, güncel yetki kontrolü ve kalıcı audit niyeti gerektirir.
Dine, etki öncesinde komut rezervasyonu yazar; aynı kimlik/içerik tekrarı ikinci
bir etki üretmez. Başarılı tekrar tamamlandığına dair makbuz döndürür; farklı
içerik/aktör/işletme ve bekleyen/belirsiz sonuç 409'dur. Sonucu belirsiz yazma
otomatik yinelenmez. İşlem geçmişi en son 100 kaydı gösterir.

İş servislerinin sürüm/plan/domain/medya sahiplik kontrolleri korunur.
Yayınlama taslak parmak izi ve yayın revizyonunu doğrular. Geri yükleme yeni
menü taslağı üretir; mevcut yayının üstüne yazmaz. İç notlar yalnız operatörlere
açıktır; 2000 karakter ve sürümlü çözüm durumu vardır. Gerekçe en çok 500
karakterdir. Komut kaydı ham gövde/görsel/içerik kopyası saklamaz; destek
notları ve işlem gerekçelerine sır yazılmaması arayüzde belirtilir.

BFF/API destek gövdeleri normalde 2 MiB, görsel yükleme 8 MiB ile sınırlıdır;
asıl görsel en çok 5 MiB ve mevcut WebP normalizasyonundan geçer. Diğer admin
uçlarının 16 KiB sınırı akış okuyucusunda korunur. Destek yanıtı en çok 8 MiB,
iç çağrı 8 saniye, BFF 10 saniyedir. Anonim ziyaret ayrıntıları ayrı ziyaret
izninde kalır; IP alanı ADR-0046 ile kaldırılmıştır. Toplu istatistikler son 30 güne aittir.

Dine AdminDineSupport migration'ı açık operatör --migrate adımıdır. Üretim
migration'ı veya müşteri üzerinde destek değişikliği bu kararın varlığıyla
gerçekleşmiş sayılmaz. Sentetik PostgreSQL/HTTP ve gerçek AdminApi/BFF tarayıcı
testleri uygulanır; gerçek R2/domain sağlayıcısı ve canlı ödeme işlemleri
otomatik kabul testinin parçası değildir.

## Doğrulama ve yayın kaydı

26 Ekim 2026: admin lint/type/28 unit testi/format/production build ve audit geçti.
Dine 82 unit ve 39 PostgreSQL testi, Platform 52 unit ve 62 kimlik entegrasyon
testi geçti. Gerçek Dine → AdminApi → BFF → Playwright akışı işletme bilgisi,
menü/kategori/ürün, yayın, yedek, not/çözüm, QR ve tema/mobil kontrolünü geçti.
Üç uygulama imajı linux/amd64 olarak commit arşivinden üretildi; ilgisiz yerel
değişiklikler yayına katılmadı. Platform container health/non-root/read-only ve
graceful stop testi de geçti.

GitHub Actions ödeme/harcama sınırı nedeniyle job başlatamadı; workflow kapıları
değiştirilmedi. Yerel kontrollerden geçen imajlar mevcut Hetzner deploy helper'ı
ile yayımlandı. Dine owner-only migration komutu başarıyla çalıştı. Canlı private
TLS destek workspace/menu/history/notes/analytics/media okumaları 200, imzasız
destek ve oturumsuz AdminApi/BFF okumaları 401; admin login 200 olarak doğrulandı.
Gerçek müşteriye ait içerik, R2 nesnesi veya DNS/ödeme durumu test için değiştirilmedi.
