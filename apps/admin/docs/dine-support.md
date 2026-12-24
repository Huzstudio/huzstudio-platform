# Dine uzaktan destek

Dine işletmeleri → işletme detayında Genel bakış, İşletme bilgileri, Menüler,
Domain ve QR, Medya, Ziyaretler, Yedekler, Destek notları, İşlem geçmişi,
Ekip ve erişim ile Abonelik ve ödemeler bölümleri bulunur.
ADR-0044 bu kapsamın servis ve yetki sözleşmesidir.

- İşletme oluşturma mevcut müşteri organizasyonuna bağlıdır. Gerekirse önce
  organizasyon oluşturulur; sahipler ve Dine ürün erişimi PlatformApi'de yönetilir.
- İşletme adı, açıklama, iletişim, adres, sosyal bağlantılar, çalışma saatleri,
  özel kapanış günleri, logo/kapak, kurulum ve panel dili düzenlenir.
- Menü/kategori/ürün oluşturma, güncelleme, silme/kopyalama; fiyat, görünürlük,
  mevcut/tükendi, öne çıkarma, alerjen/içindekiler ve seçenek grupları desteklenir.
- Menü ayarları, görünüm, yayın zamanları/kampanyalar ve içerik çevirileri düzenlenir.
  Destek değişiklikleri taslaktadır; yayın ayrı onay ve izin ister. Müşteri
  panelinin kendi ürün düzenleme davranışı değiştirilmez.
- Taslak önizlemesi, yayınla/yayından kaldır, yayın geçmişinden yeni taslak,
  menü yedeği, yedek önizleme/indirme/geri yükleme ve arşiv içe aktarma bulunur.
  Geri yükleme mevcut yayının üstüne yazmaz; plan limitleri uygulanır.
- Domain düzenleme, DNS kayıtları, sağlayıcı doğrulama/etkinleştirme; kalıcı QR
  bağlantısından tarayıcıda PNG üretme vardır. QR üretimi dış servise veri göndermez.
- Medyada sayfalı liste, görsel önizleme/yükleme, formlarda görsel seçimi ve mevcut
  referans kontrolleriyle kullanılmayanları temizleme bulunur.
- İstatistikler İstanbul günüyle son 30 gün; son/önceki 7 gün ve cihaz dağılımıdır.
  Ziyaretçi ayrıntısı ayrıca products.dine.visits.read gerektirir. Menü ziyaretlerinde IP tutulmaz.
- İç destek notu ekleme/çözme/yeniden açma ve son 100 destek yazmasının aktör,
  zaman, gerekçe/sonuç geçmişi vardır. Not/gerekçeye parola veya sır yazılmaz.
- Ekip/erişim mevcut organizasyon yetkilerini, ticari işlemler mevcut billing
  yetkilerini kullanır. Erişim kapatma Dine ürün atamasını kaldırarak yapılır.

## Yetkiler ve yazmalar

İşletme listesi/detail için products.dine.read; içerik/iletişim detayını okumak
için ayrıca products.dine.support.read gerekir. Yazmalar ayrıca:
products.dine.content.manage, products.dine.publication.manage,
products.dine.domains.manage, products.dine.media.manage,
products.dine.backups.manage. Menü silme içerik ve yayın izinlerini birlikte ister.
Yeni işletme oluşturma platform.organizations.read de gerektirir.
Hiçbiri Viewer/AccessManager'a otomatik verilmez.

BFF yalnız açıkça tanımlanmış method/path kombinasyonlarını açar:
admin/v1/dine/support/{organizationId}/... . Yazma gövdesi
commandId (UUID), reason (5–500 karakter), data (iş servisi girdisi) taşır.
CSRF ve kesin Origin gerekir. Aynı denemenin kimliği bağlantı hatasında korunur;
belirsiz sonuçta körlemesine yeni işlem gönderilmez. İşlem geçmişi kontrol edilir.
Sürüm çakışmasında yeni veri okunup düzenleme tekrar yapılmalıdır.

## Kurulum ve doğrulama

Önce Dine API'de AdminDineSupport migration'ını owner bağlantısıyla açıkça
--migrate çalıştırın, ardından uyumlu Dine API/AdminApi/admin frontend sürümlerini
yayınlayın. Mevcut Management__DineBaseUrl/Management__DineSigningKey kullanılır;
sırlar frontend'e verilmez. Yeni frontend JSON/görsel bütçeleri yalnız destek
uçları için genişletilmiştir; diğer BFF yazmaları 16 KiB kalır.

Çalışma alanı kökünün scripts/verify-dine-admin.py --browser-only --support
komutu Dine scripts/verify-postgres.py --post-check altında çalışır.
Gerçek Dine/AdminApi/BFF/browser ve sentetik müşteri verisi kullanır. Gerçek
R2 yükleme, domain sağlayıcısı/DNS değişikliği veya finansal yan etki çalıştırmaz.
