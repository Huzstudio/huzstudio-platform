# ADR-0021: Genel kullanıcı yönetimi ve isteğe bağlı MFA

Durum: Kabul edildi — kullanıcı erişim kapatma, ayrı kalıcı silme, TOTP/kurtarma kodları ve
Sahip/Yönetici/Üye organizasyon modelini onayladı. Panel tasarımı eşzamanlı ayrı dalda geliştiriliyor;
bu çalışma frontend kaynaklarını değiştirmez.

## Kullanıcı yönetimi

PublicApi kullanıcı/profil/veri sahibi kalır. AdminApi izinli, aktör ve HTTP method/path/body özeti
ile bağlanmış 30 saniyelik assertion kullanır. Okuma scope'u yazma yapamaz; yazma replay koruması
public DB'deki tek kullanımlık assertion kaydıyla aynı transaction'dadır. Admin yetkisi kilit altında
tekrar doğrulanır. Genel kullanıcının cookie/token'ı bu kanala giriş sağlamaz.

platform.users.read liste; platform.users.profile.read ayrıntılı profil; platform.users.manage
profil düzenleme/erişimi kapatma-açma/oturum iptalidir. Yeni hassas izinler otomatik Viewer veya
AccessManager'a eklenmez; kök aktör açıkça yetki verir. If-Match eski veriyle yazmayı engeller.
İsim/soyisim/doğum/konum/telefon düzenlenebilir; email/parola/email doğrulama/MFA durumu yöneticinin
profil gövdesiyle değiştirilemez. Kimlik doğrulama bypass ve kullanıcı adına oturum açma yoktur.
Erişimi kapatma bütün oturum/OIDC yetkilerini ve bekleyen kurtarma taleplerini iptal eder; tekrar açma
yeni giriş gerektirir. Kalıcı silme/anonimleştirme bu uçlarda yoktur; saklama politikası ayrıca tasarlanır.
Yetkili profil okuması ve yazma audit aktör/hedef/işlem/sonuç/zaman içerir; PII body/token içermez.

## MFA

İsteğe bağlı TOTP ve 10 tek kullanımlık kurtarma kodu. Kayıt mevcut parola kanıtı ister; setup
10 dakika sonra geçersiz olur, etkinleştirme geçerli TOTP ister. Authenticator sırrı realm-specific
Data Protection ile şifrelenir; kurtarma kodları yalnız hash saklanır ve üretildiğinde bir kez döner.
TOTP 30 saniye adım, SHA1/6 basamak ve ±1 adım kabul eder; kullanılan zaman adımı tekrar kabul edilmez.
TOTP için Otp.NET1.4.1 kullanılır; zaman adımı/replay koruması transaction altında ayrı sınanır. Login e-posta/parola ve etkinse TOTP veya kurtarma kodunu birlikte ister;
parola geçerli olsa bile ikinci faktörsüz session/token verilmez. Yanlış ikinci faktör lockout sayılır.
MFA kaldırma ve kod yenileme parola + mevcut ikinci faktör ister; oturumlar iptal edilir.
Şifremi unuttum MFA'yı kaldırmaz. Admin reseti MFA bypass etmez. DB sahibi/açık break-glass
operasyonları sıradan yönetim API'sinin dışında kalır.

## Organizasyon ve operasyon sırası

Organizasyon şirket/işletme sınırıdır; üyeler birden fazla organizasyona katılabilir, ürün erişimleri
ayrı tanımlıdır. Sahip/Yönetici/Üye organizasyon rolüdür; platform admin izni değildir. Son sahibi
kaldırmak veya organizasyonu sahipsiz bırakmak reddedilir. Ürün kataloğu/organizasyon erişimi kurulması
Dine veya Stay iş uygulaması oluşturmaz. Somut müşteri self-service akışı ayrı sözleşmeyle açılır.

Log/metric ve dağıtım altyapısı yerel kalır. Servis credential/DB/anahtar sınırları aynı backend
sunucusunda korunur. Canlı dağıtım gerçek sunucu/DNS/TLS/sır bilgileri olmadan yapılmaz.
Panel dalı bu API sözleşmelerini kullanarak kendi arayüzünü ekleyecek; backend envanteri arayüz
varmış gibi panel durumunu güncellemeyecek.

## Uygulanan backend sınırları

Organizasyon modülü mevcut PlatformApi host'unda ayrı OrganizationsDbContext/PostgreSQL veri
alanı kullanır; yeni boş servis veya ürün uygulaması oluşturulmaz. Yönetim audience'i ve imza anahtarı public ve
platform arasında ayrıdır; public host platform yönetim anahtarını almaz. Runtime/migrator credential'ları ayrılır. Yeni hassas izinler mevcut
rollere otomatik verilmez. İlgili kaynak servis audit ve write replay receipt'i aynı transaction'da tutar.

İsteğe bağlı OpenTelemetry1.20.1 OTLP HTTP/protobuf ihracı; sadece sabit lifecycle ve HTTP
method/route şablonu/status logları, istek sayısı/süre ve runtime metrikleri. HTTP body/query/header
ve kullanıcı kimliği ihraç edilmez. Yerel Grafana LGTM digest ile sabitlenir; all-in-one production
seçimi değildir. Log15dk/son25 ve sabit metrik sorguları operations.read ile AdminApi'den okunur.
Frontend/BFF tasarım dalında geliştirildiği için yeni ekranlar planned kalır. API sözleşmesi platform
deposunun docs/admin-integration-v2.md dosyasıdır. İki sunucu Docker/gateway/env/TLS hazırlığı
vardır; gerçek sunucu erişimi, DNS ve kalıcı operasyon verileri olmadan canlı dağıtım yapılmaz.
