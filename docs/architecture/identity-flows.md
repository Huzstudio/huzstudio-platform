# Kimlik akışları ve host sınırları

Durum: Seçilen bileşenlerle ilk akış tasarımı; çalışan auth değildir.
Dayanak: [kimlik sözleşmesi](identity-access-contract.md) ve [ADR-0014](decisions/0014-identity-stack-proposal.md).
Identity üyelik/parola bileşenlerini, OpenIddict OIDC/OAuth katmanını üstlenir.
Kendi parola algoritması, token biçimi veya kriptografi yazılmaz. Bu aşamada frontend ve ürün geliştirilmez.

## İki bağımsız kimlik host'u

| Birim                         | Sahip olduğu veri/yetenek                                                           | Kabul etmediği yetki                                        |
| ----------------------------- | ----------------------------------------------------------------------------------- | ----------------------------------------------------------- |
| Genel kullanıcı kimlik host'u | Genel hesap, parola, e-posta doğrulama, kullanıcı SSO oturumu ve protokol kayıtları | Yönetici credential/oturumları                              |
| Yönetici kimlik host'u        | Yönetici hesabı, parola, doğrulama/kurtarma, yönetici oturumu ve protokol kayıtları | Genel kullanıcı hesabı, herkese açık kayıt                  |
| Platform iş API'si            | Gelecekte organizasyon/üyelik/ürün erişimi iş kuralları                             | Ham parola, kimlik host'larının tablolarına doğrudan erişim |

İki host ayrı süreç/container, veritabanı, servis erişim kimliği, imzalama ve Data Protection
anahtarları kullanacak. Cookie adları/amaçları ve issuer/client kayıtları da ayrı tutulacak.
Ayrı veritabanı yalnızca iki şema anlamına gelmez. Fiziksel DB cluster/sunucu yerleşimi ayrıca kararlaştırılır.
Genel kullanıcı host'u yönetici veritabanına bağlanamaz; ortak DbContext veya ortak credential tablosu olmaz.
Aynı e-posta iki alanda iki bağımsız hesap olabilir; normalize etme hesabı alanlar arasında birleştirmez.
Kimlik referansı gerekirse issuer+subject bağlamında ele alınır; e-posta kaynak kimliği değildir.

Genel kullanıcı girişi için auth.huzstudio.com ayrılmıştır. Yönetici kimlik host'unun üretim
adresi henüz seçilmedi; admin.huzstudio.com gelecekteki panel adresidir.
DNS/sertifika veya yeni domain bugün kurulmaz. Gelecekte api.huzstudio.com altında yönlendirme,
protokol issuer/callback adreslerini kendiliğinden değiştirmez; kesin adres haritası ayrıca yazılacak.

## Hesap durumları ve erişim

Bunlar mantıksal durumlardır; bugün entity, enum veya tablo oluşturulmadı.

| Durum                        | İzin verilen kullanıcı işlemi                                       | Verilmeyen erişim                                                    |
| ---------------------------- | ------------------------------------------------------------------- | -------------------------------------------------------------------- |
| Hesap yok                    | Genel kayıt başlatma                                                | Oturum, ürün ve yönetim erişimi                                      |
| E-posta doğrulaması bekliyor | Doğrulama ve sınırlandırılmış doğrulama e-postası yeniden gönderimi | Normal giriş/SSO, şifre kurtarma, profil, organizasyon/ürün kurulumu |
| E-posta doğrulandı           | Kimlik alanına uygun giriş/kurtarma; iş erişimi ayrıca denetlenir   | Otomatik organizasyon/ürün hakkı veya yönetici yetkisi               |
| Devre dışı                   | Sadece açıkça tasarlanmış kurtarma/itiraz yolu; henüz tanımlı değil | Giriş, refresh ve iş erişimi                                         |

MFA şimdilik giriş şartı değildir. Geçici brute-force kilidi ayrı güvenlik durumudur;
kalıcı devre dışı bırakma veya e-posta doğrulamasıyla karıştırılmaz.

## Genel kullanıcı kaydı ve doğrulama

1. E-posta/parola girdisi doğrulanır; hesap doğrulama-bekliyor durumunda oluşturulur.
   Bu kayıt işlemi ürün profili, organizasyon veya üyelik oluşturmaz.
2. E-posta doğrulama mesajı güvenilen yapılandırmadan üretilen adrese hazırlanır.
   İstemci Host/returnUrl girdisi doğrudan doğrulama linkinin hedefi olamaz.
3. Kayıt yanıtında normal oturum veya uygulama access/refresh token'ı verilmez.
   Gerekirse doğrulama-bağlamı yalnızca bu akışta geçerlidir, bearer kimliği olarak kabul edilmez.
4. Doğrulama linki hesabı, kimlik alanını ve amacını bağlar. Süre aşımı, tekrar kullanım,
   eşzamanlı kullanım ve eski linkin iptali sunucu tarafında denetlenir.
5. Linki GET ile açmak otomatik oturum oluşturmaz. E-posta tarayıcılarının linke önceden
   gitmesine karşı tamamlamanın kullanıcı niyetiyle yapılacağı adım akış testinde doğrulanır.
6. Başarılı doğrulama yalnızca hesap durumunu değiştirir. Normal giriş ayrı adımdır;
   başlangıçta doğrulamadan otomatik login/SSO yapılmaz.

Parola ve token ham değerleri loglanmaz. Var olan/olmayan/doğrulanmamış hesap için kayıt,
yeniden gönderim ve kurtarma yanıtı hesap varlığını açık etmemelidir; gerçek gönderim ayrıca sınırlandırılır.
Yeniden gönderim kimlik alanı ve amaçla sınırlıdır; e-posta gönderimi sınırsız kullanıcı anahtarlı
in-memory partition oluşturmamalı. Sayısal limitler uygulama öncesi belirlenecek.
Doğrulanmamış hesap şifre kurtarma isteğinde dışarıya genel yanıt dönebilir fakat kurtarma mesajı/token'ı üretilmez.

## Giriş ve SSO

Tarayıcı girişinde hedef OIDC Authorization Code + PKCE'dir; parola grant'i veya özel JWT giriş
protokolü tasarlanmaz. OpenIddict PKCE zorunluluğunu sunucu seviyesinde destekler.
[Resmi PKCE yapılandırması](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange).

1. Kayıtlı istemci yalnızca allowlist redirect URI ve yetkili scope/audience ile giriş başlatır.
2. Kimlik host'u hesabın doğrulanmış ve aktif olduğunu denetler; e-posta/parola kontrolü Identity ile yapılır.
3. Kullanıcı kimlik host'unda dar kapsamlı oturum edinir. Başka kayıtlı kullanıcı istemcisine
   geçtiğinde geçerli merkezi oturum üzerinden yeniden parola istemeden kod akışı yürütülebilir.
4. Kodun ve PKCE doğrulamasının sonucu ilgili istemciye/izinli API'ye bağlıdır; tek evrensel token verilmez.
5. Ürün kurulum/organizasyon yetkisi iş API'sinde ayrıca doğrulanır.

Kimlik cookie'si tüm .huzstudio.com alanına yayılmaz; host'a ait Secure/HttpOnly cookie ve
protokole uygun SameSite/CSRF politikası tasarlanır. Cookie adlarını ayırmak tek başına
izolasyon değildir; bağımsız anahtarlar ve explicit authentication scheme/policy gerekir.
İstemcilerin BFF/server-side session veya doğrudan browser client seçimi henüz kesin değildir.
Şimdilik yalnızca test istemcileriyle protokol kanıtı planlanır; frontend oluşturulmaz.

## Şifre kurtarma ve oturum iptali

Doğrulanmış aktif hesap için kurtarma her kimlik alanında ayrı çalışır. Parola sıfırlamak
rol değiştirmez, hesabı doğrulanmış saymaz ve yeni hesap oluşturmaz. Genel kullanıcı kurtarma
token'ı aynı e-postalı yönetici hesabında geçerli olamaz; ters yön de reddedilir.
Başarıdan sonra otomatik oturum açılmaz; mevcut oturum/refresh yetkilerinin iptali iş akışının parçasıdır.
Identity doğrulama/kurtarma bileşenlerinin kullanılması uygulama seviyesinde bütün tekrar kullanım
ve oturum iptali şartlarını kendiliğinden kanıtlamaz; olumsuz testler gerekir.
[Microsoft doğrulama ve kurtarma](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/accconfirm?view=aspnetcore-10.0).

OpenIddict token kaydı tutabilir; API doğrulamasında token durumunu her istekte kontrol etmek
varsayılan değildir. Dış servisler için introspection ve yerel token doğrulama farklı maliyet ve
iptal gecikmesi getirir. Kimlik veritabanını API'lerle paylaşarak bu fark gizlenmez.
[Resmi token storage açıklaması](https://documentation.openiddict.com/configuration/token-storage).
Access token, refresh ve cookie süreleri ile kullanıcı/admin iptal gecikmesi ayrı kararda sayısallaştırılacak;
şu aşamada anlık tüm oturumların iptali garantisi verilmez.

## İlk süper admin ve ek yöneticiler

İlk süper admin, yalnızca operatörün eriştiği tek seferlik kurulum yoluyla oluşturulacak;
web üzerinden genel admin kayıt endpoint'i veya kaynakta başlangıç parolası olmayacak.
Başlatma işlemi mevcut hesap/kurulum işareti varsa tekrar süper admin oluşturamayacak ve
parolasını her startup'ta yeniden ayarlamayacak. Eşzamanlı iki kurulum isteği de test edilecek.
Operatörün veritabanındaki kurulum işaretini silmesini önleyen mutlak güvenlik garantisi verilmez;
bu yetki ayrı işletim güven sınırıdır. Süper adminin felaket kurtarma yolu ayrıca tasarlanır.

Süper adminin oluşturduğu diğer yöneticiler başlangıçta kendi e-postasını doğrulama ve ilk parola
kurulum akışını izler; parola e-postayla gönderilmez. İlk parola belirleme normal şifre-kurtarma
amacıyla karıştırılmaz ve doğrulama sonrası açık yönetici aktivasyon bağlamında yürür.
Önceden atanmış rol doğrulanmadan aktif yönetim erişimi vermez. Yeni hesaplar süper admin olmaz.
Kimin hangi rolü atayabileceği açık izin matrisiyle uygulanacak; rol adı/istemci claim'i tek başına yetki değildir.
İlk kurulum ve hesap/rol değişiklikleri sır içermeyen denetim kaydı gerektirir.

## Uygulama yerleşimi ve ilk doğrulama kapsamı

Platform deposunda iki ayrı kimlik host'u hedeflenir; mevcut Huzstudio.Platform.Api iş API'si olarak kalır.
Kesin proje isimleri, migration projeleri ve veri motoru/EF sağlayıcısı ilk uygulama planında seçilecek.
Kod yazıldığında her csproj'nin kendi src/ kökü, sorumluluk klasörleri ve tek tip/dosya kuralı korunacak.
Building Blocks'a hesap entity'si, ortak User tabanı veya ürün/üyelik modelleri eklenmez.
Ortak teknik kod yalnızca kimlik verisi ve alanlar arası güven taşımadan gerçekten ortaksa ayrılır.

JSON-only Huzstudio.AspNetCore hata middleware'i OIDC redirect/form/token uçlarına doğrudan uygulanmaz.
Kimlik host'ları için protokole uygun ingress, hata, CSRF, cookie, logging ve timeout davranışı
hazırlanır; protokol uçları iş API zarfına dönüştürülmez.

İlk küçük yerel doğrulama şu kanıtları hedefler:

- İki bağımsız kimlik host/veritabanı/anahtar kümesi ve yalnızca loopback portları.
- Genel kullanıcı doğrulama-bekliyor kısıtı ve iki test istemcisinde Authorization Code + PKCE.
- Aynı e-postalı iki bağımsız hesap ve çapraz token/kurtarma reddi.
- Admin kaydının dışarıya kapalı olması; yönetim rolü yazılmış kullanıcı token'ının reddi.
- Geçersiz redirect URI, eksik/yanlış PKCE, yanlış issuer/audience ve tekrar kod kullanımının reddi.

Süper admin/rol matrisi ve yaşam döngüsünün tümü bu küçük protokol kanıtıyla tamamlanmış sayılmaz;
ayrı testli aşamalarda uygulanacak. İki ayrı DB kimliğinin diğer depoya erişemediği veri motoruyla sınanmalı;
sadece farklı connection string veya in-memory test bu şartın kanıtı değildir.
Yerel e-posta testi gerçek alıcıya gönderim yapmaz; izole test taşıyıcısı kullanır, token loglamaz.
Google/Apple, frontend, Dine, canlı SMTP ve Hetzner dağıtımı bu aşamaya dahil değildir.

## Uygulama öncesi açık ayarlar

Paket sürümleri/.NET 10 uyumu, veri motoru ve migration işletimi, kesin yerel/üretim issuer adresleri,
istek/yeniden gönderim/kilit limitleri, parola politikası, doğrulama/kurtarma süreleri,
admin rol matrisi, audit saklama/hata davranışı ve anahtar yedekleme/rotasyonu netleştirilecek.
Bunlar gizli SDK varsayılanlarına bırakılmadan uygulama planında somutlaştırılacak.
Bu belgede belirtilen auth davranışları henüz test edilmedi; doğrulama bu turda belge düzeyindedir.

## İlk veri temeli uygulaması

[ADR-0015](decisions/0015-identity-api-storage-foundation.md) kapsamında iki kimlik API host
projesi, ayrı kullanıcı/DbContext ve PostgreSQL migration temeli oluşturuldu. Ortak teknik hosting
platform deposunda paylaşılır; kimlik kayıtları paylaşılmaz. Bu aşamada frontend yoktur.
OpenIddict core storage vardır; discovery/authorize/token ve hesap endpoint'leri açılmadı.
İlk veri izolasyonu testleri kayıt/giriş/SSO akışlarının tamamlandığı anlamına gelmez.

## Kayıt ve doğrulama uygulaması

[ADR-0016](decisions/0016-public-registration-confirmation-api.md) kapsamında public kayıt,
yeniden gönderim ve doğrulama POST API'leri eklendi. Mesajlar sadece Development ortamında özel
yerel dosya taşıyıcısına gider; HTTP/loglarda token veya parola yoktur. Outbox korumalıdır ve
kayıtla aynı transaction'da yazılır. E-posta sahibi onay sırasında parolayı kesinleştirir; başka
birinin bekleyen hesaba koyduğu parola onaydan sonra geçerli kalmaz. Bu işlem normal parola
kurtarma veya oturum açma değildir. Admin kayıt yolu açılmadı; login/OIDC/SSO hâlâ ayrı sonraki adımdır.

## Genel kullanıcı oturumu ve profil uygulaması

ADR-0017 sonrası public protokol/giriş/oturum/kurtarma ve profil API'leri yerelde çalışır;
bu belgedeki önceki veri-temeli aşaması kapalı uç notları tarihsel kapsamı anlatır. Ayrı admin
realm/protokol/giriş yönetimi henüz yoktur. Uygulama sözleşmesi ve test kapsamı platform
deposundaki docs/public-auth-api.md, docs/media-storage.md ve docs/identity-operations.md içindedir.
R2 erişimi ve WebP normalizasyonu ADR-0018'e tabidir; frontend oluşturulmaz.

## Yönetici giriş/rol aşaması

[ADR-0019](decisions/0019-admin-auth-and-permissions.md) yönetici oturumunu mutlak bir saat/boşta
15 dakika, daveti bir saat ve kurtarmayı 30 dakika olarak belirler. Açık operatör bootstrap komutu,
tek kök işareti, davet kabulü, ayrı cookie/CSRF, güncel DB izinleri, özel roller, hesap etkinliği,
oturum iptali ve audit API'leri uygulanmıştır. Admin OIDC/issuer veya frontend bu aşamada yoktur.
Önceki kapalı admin endpoint notları veri temeli aşamasını anlatır; geçerli API kapsamı
[platform admin belgesindedir](https://github.com/berkayhuz/huzstudio-platform/blob/main/docs/admin-access-api.md).
