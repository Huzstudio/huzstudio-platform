# Panel yönetim kapsamı

Backend sözleşmesi: huzstudio-platform/docs/admin-integration-v2.md; ana depo ADR-0021.

| Ekran                   | Okuma izni                  | Yazma izni                             |
| ----------------------- | --------------------------- | -------------------------------------- |
| Genel kullanıcı listesi | platform.users.read         | —                                      |
| Kullanıcı ayrıntısı     | platform.users.profile.read | platform.users.manage                  |
| Organizasyonlar         | platform.organizations.read | platform.organizations.manage          |
| Ürün kataloğu           | platform.products.read      | platform.products.manage               |
| Operasyon               | platform.operations.read    | Salt okunur                            |
| Kendi yönetici MFA'sı   | Kendi yönetici oturumu      | Mevcut parola ve gereken ikinci faktör |

Organizasyon sahibi/üye seçimi ayrıca platform.users.read ister. Ürün atama seçimi
platform.products.read ister; bu izin yoksa atanmış ürün kimlikleri salt okunur gösterilir.
Mevcut Viewer/AccessManager rolleri yeni hassas izinleri otomatik edinmez. UI yetkisi gerçek
backend denetiminin yerine geçmez. Kök hesap dışındaki yöneticilere özel rol atanabilir.

## Kullanıcılar

Profil isim/soyisim, doğum tarihi, ISO2 ülke, il/ilçe ve E.164 telefon alanlarını kapsar.
E-posta, doğrulama durumu, parola, MFA sırrı ve fotoğraf depolama anahtarı düzenlenmez.
Eksik profil yönetimden oluşturulamaz. Erişimi kapatmak veya oturumları iptal etmek bütün
public oturum/OIDC yetkilendirmelerini geçersiz kılar. Yeniden açmak otomatik giriş oluşturmaz.
Kalıcı silme ve anonimleştirme ayrı, henüz desteklenmeyen işlemlerdir.

## Organizasyon ve ürünler

Sahip, Yönetici ve Üye organizasyon rolleridir; panel yetkisi vermez. Son sahip kaldırılamaz
ve rolü düşürülemez. Sahiplik devri için önce başka kullanıcı Sahip yapılır. Katalog kaydı
çalışan Dine/Stay ürünü oluşturmaz. Kapalı ürün yeni organizasyona atanamaz; eski atamalar
korunur. Organizasyon/ürün kalıcı silinmez, erişimi kapatılır.

Tüm kaynak güncellemeleri detay GET yanıtındaki tam ETag'i taşır. GUID JSON version değerinden
ETag türetilmez.412 hatası güncel veriyi Yenile ile almayı ister; sessizce üzerine yazılmaz.
Kritik eylemler Kumo onayı ister; Vazgeç/Escape HTTP yazma başlatmaz.

## MFA

Yalnız yönetici kendi faktörünü yönetir. Kurulum anahtarı doğrulayıcı uygulamasına elle eklenir
(TOTP/SHA1,6 basamak,30 saniye). Üçüncü taraf QR servisi kullanılmaz. Kurulum10 dakika geçerlidir.
Etkinleştirme, kapatma ve kod yenileme bütün oturumları iptal eder. Kurtarma kodları yalnız
yanıt geldiğinde bellekte gösterilir; cookie/localStorage/URL veya loga yazılmaz. Kullanıcı
kodları kaydettiğini onaylayınca girişe döner. Sayfadan ayrılınca kodlar kaybolur; tekrar
görüntülenemez. Kod yenileme önceki bütün kodları geçersiz kılar.

Girişte MFA kullanan kullanıcı doğrulayıcı veya kurtarma kodunu seçer. Hata hangi kimlik
bilgisinin yanlış olduğunu açıklamaz. Parola kurtarma MFA'yı kaldırmaz. Başka hesabın MFA
sıfırlaması, SMS ve cihaz hatırlama API'si yoktur. Genel kullanıcı MFA self-service ekranı
bu yönetim uygulamasının kapsamı dışındadır; public kimlik kanalı BFF'den geçmez.

## Operasyon

ADR-0022 ve backend docs/operations-dashboard.md sözleşmesi geçerlidir. Genel durum, trafik/
performans, loglar, CPU/bellek, veritabanı ve uyarılar sekmeleri vardır. Zaman aralığı15m/1h/6h/24h
ve servis seçilir. Log seviyesi/literal metin filtresi en fazla100 kayıt okur. HTTP durum sınıfları,
p50/p95/p99 ve en yavaş10 route görülür. Kumo TimeseriesChart/ECharts gerçek örnekleri çizer.
NaN noktaları boş bırakılır; ölçüm yokluğu sıfıra dönüştürülmez. Veri tablosu/örnek zamanı gösterilir.

CPU/bellek uygulama sürecine aittir; fiziksel sunucu toplamı değildir. DB bilgisi yalnız ilgili
servisin kendi düşük yetkili runtime bağlantısıyla topladığı istatistiklerdir. Panel DB'ye bağlanmaz.
Sağlık origin'leri yalnız backend operatör yapılandırmasından gelir. Eksik hedef bilinmiyor gösterilir.

Prometheus21 başlangıç uyarı kuralını panel kapalıyken de30sn'de bir değerlendirir. Panel kural
eşiği/bekleme, güncel değerlendirme durumu ve seçili aralıkta firing örneklerini gösterir.
Eşikler sürümlü altyapı dosyasında yönetilir; frontend'de serbest PromQL editörü veya kural yazma/
susturma API'si açılmaz. E-posta/SMS bildirimi henüz yapılandırılmadı.

Bütün okuma istekleri tek sıradan geçer; yönetici host'un iki eşzamanlı istek bütçesi korunur.
Sayfa/sekme değişince aktif/bekleyen okumalar iptal edilir. Grafana adresi/token browser'a çıkmaz.

## Doğrulama

Unit kontrolleri BFF izinli/yasak method/path'leri, ETag aktarımı ve NaN telemetrisini kapsar.
Gerçek backend Playwright senaryosu geçici public kullanıcı oluşturur/doğrular, profil/erişim
yazmalarını, organizasyon ve ürün erişimini, son sahip engelini, MFA etkinleştirme/kurtarma
koduyla giriş/kapatmayı sınar. Hassas MFA senaryosunda otomatik failure screenshot/trace
kapalıdır. Görsel örnekler MFA sırları gösterilmeden masaüstü/mobil/açık/koyu alınır.

## Denetim kayıtları

/audit en yeni kayıtları önce gösterir. Aktör, işlem kodu, hedef türü/kimliği, sonuç ve gün aralığı
filtreleri URL'de tutulur; bağlantı paylaşılabilir ve geri tuşu önceki filtreye döner. Gün aralığı
operatörün yerel saatine göredir ve bitiş günü dahildir. Satırdaki huni düğmesi aynı aktör, işlem veya
hedefe daraltır. Aktör ve hedef kimlikleri yalnız açılacak sayfanın izni varsa bağlantıdır; oturum,
mail ve operasyon gibi panel sayfası olmayan hedefler düz metin kalır. Bilinmeyen sonuç kodu başarılı
gösterilmez. Filtre değişince sayfalama en yeni kayıttan yeniden başlar.
