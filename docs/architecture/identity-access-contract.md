# Kimlik ve erişim başlangıç sözleşmesi

Durum: Kabul edildi — proje sahibinin yanıtları. Kararlar: [ADR-0012](decisions/0012-identity-realm-separation.md), [ADR-0013](decisions/0013-self-hosted-identity-and-verification.md).
Bu belge gereksinimleri tanımlar; auth servisi, ekran, veritabanı veya DNS oluşturmaz.

## Genel kullanıcı kimliği

Genel kullanıcılar auth.huzstudio.com üzerindeki merkezi kayıt akışından kendileri hesap açar.
E-posta doğrulaması kayıt yaşam döngüsünün parçasıdır. /register veya /sign-up route seçimi
arayüz tasarımında netleşecek; bu örnekler oluşturulmuş endpoint değildir.
İlk sürüm yalnızca e-posta ve parola ile giriş sunacak. Google ve Apple ile giriş sonraki
sürümler için gereksinimdir; ilk sürümde uygulanmayacak. Sosyal girişin doğrulanmış mevcut
hesapla güvenli ilişkilendirilmesi ayrıca tasarlanacak; yalnızca e-posta eşleşmesi hesap birleştirme yetkisi değildir.

E-posta doğrulanmamış hesap yalnızca e-posta doğrulama akışına erişebilir. Uygulama oturumu,
ürün/organizasyon kurulumu, davet kabulü, iş verisine erişim ve diğer hesap işlemleri açılamaz.
Şifre kurtarma dahil doğrulama dışı işlemler doğrulama tamamlanmadan kullanılamaz.
Doğrulama için gerekiyorsa sınırlı geçici bağlam, genel kullanıcı oturumu veya API erişim token'ı
olarak kabul edilmez. Kısıt yalnızca ekranda değil backend'de de uygulanır.
Doğrulama bağlantısının süresi/tek kullanımı, yeniden gönderme sınırları ve adres hatası durumundaki
yol, bu yalnızca-doğrulama sınırı korunarak akış tasarımında netleştirilecek.
Doğrulanmış hesapların şifre kurtarması kimlik yaşam döngüsünde ayrıca tasarlanır.

Aynı genel kullanıcı kimliği ana site ve gelecekteki uygulamalarda SSO için kullanılır.
Uygulama geçişinde tekrar parola istememek hedeflenir; bunun için tüm alt alanlara açık tek cookie
veya her API'de geçerli tek token zorunlu değildir. İstemci oturumları ve protokol entegrasyonu ayrıca seçilir.
Bir uygulamanın kayıt/kurulum işlemi merkezi hesap açmaktan ayrıdır; merkezi kayıt ürün profili,
organizasyon, üyelik veya ürün kullanma hakkını kendiliğinden oluşturmaz.
Dine yalnızca bu ayrımı açıklayan örnektir; bu aşamada hiçbir ürün geliştirmesi yapılmaz.

## Kimlik altyapısının işletimi

Kimlik çözümü Huzstudio tarafından yönetilecek; dışarıdan yönetilen bir kimlik hizmeti kullanılmayacak.
Şimdilik yerel geliştirme hedeflenir; gelecekte Hetzner üzerinde işletim planlanır.
Kendi yönettiğimiz çözüm hazır bir kimlik sunucusu veya .NET bileşenleriyle kurulabilir;
bu karar özel kriptografi, protokol veya parola algoritması yazma kararı değildir.
ASP.NET Core Identity + OpenIddict seçildi ([ADR-0014](decisions/0014-identity-stack-proposal.md)). Uygulama ayrı yönetici/genel kullanıcı veritabanı,
oturum izolasyonu, doğrulama kısıtı ve ileride sosyal giriş gereksinimlerini karşılamalıdır.
Güncelleme, yedekleme, anahtar/sır yönetimi ve kurtarma işletim sorumluluğu Huzstudio'dadır.
E-posta gönderim altyapısı henüz seçilmedi; harici kimlik hizmeti kullanmama kararı SMTP
hizmetini kendimiz barındıracağımız anlamına gelmez.

## Organizasyon ve ürün ayrımı

Organizasyon işletme/ekip sınırıdır; Dine ve Stay gibi uygulamalar organizasyon değildir.
Bir kullanıcı birden fazla organizasyona üye olabilir; her üyeliğin yetki kapsamı ayrıdır.
Organizasyonun ürünü kullanma hakkı, kullanıcının organizasyona üyeliği ve kaynak üzerinde
izinli olduğu işlem ayrı kontrollerdir. Ortak giriş tüm ürünlere veya tüm müşteri verilerine erişim vermez.
Organizasyon sahipliği, davet, üyelik/rol listesi ve ürün kurulumunun bunları nasıl oluşturacağı açık karardır.

## Yönetim kimliği

admin.huzstudio.com herkese açık kayıt sunmaz. İlk durumda bir süper admin bulunur.
İlk hesabın güvenli kurulumu/teslimi ayrıca tasarlanır; genel kayıt endpoint'i veya kodda parola bulunmaz.
Süper admin başka yönetici hesapları oluşturup rol atayabilir; bu hesaplar otomatik süper admin olmaz.
Ek süper admin oluşturma, mevcut süper adminin devri/kurtarılması ve son hesabın kapatılması
politikası henüz seçilmedi; sıradan yönetici oluşturma yetkisi bu işlemleri kapsıyor sayılmaz.

Yönetici ve genel kullanıcı kimlik alanları tamamen ayrıdır:

- Ayrı hesap ve credential kayıtları; genel kullanıcı hesabı yönetici hesabına dönüştürülmez.
- Ayrı oturumlar, istemciler ve token kabul politikaları; genel kullanıcı SSO'su admin oturumu açmaz.
- Ayrı veritabanları ve ayrı servis erişim kimlikleri; aynı veritabanında user-type kolonu,
  ayrı tablo veya yalnızca ayrı şema bu gereksinimi karşılamaz.
- Genel kullanıcı kimlik servisi yönetici credential veritabanına erişmez; tersi de ortak
  hesap tablosu veya paylaşılan veritabanı parolası üzerinden birleştirilmez.
- Aynı e-posta iki alanda kullanılabilir; bunlar ayrı parola, oturum ve kurtarma akışına sahip
  bağımsız hesaplardır. Otomatik bağlanmaz, doğrulama durumu veya yetki devralmaz.
- Yönetim API'si güvenilen yönetici kimlik alanını ve gereken izni backend'de doğrular;
  sadece arayüz/route ayrımı veya frontend kontrolü yeterli kabul edilmez.

Ayrı veritabanları zorunludur. Ayrı DB cluster'ı, sunucu veya sağlayıcı kullanımı ve ağ topolojisi
veri/dağıtım kararında netleştirilir; bugün ayrı fiziksel sunucular seçilmiş değildir.
Protokol issuer/audience düzeni ve kriptografik anahtar yönetiminin ayrıntıları açık karardır.
Seçilen bileşenlerle kurulacak çözüm bu ayrımı karşılamalı; tek ortak hesap deposuna indirgememelidir.

## Yönetici erişimi ve kurtarma

MFA bu aşamada zorunlu değildir; yönetici girişine zorunlu MFA eklenmeyecek.
Bu karar isteğe bağlı MFA'nın uygulanmış olduğu anlamına gelmez. MFA desteği ve ileride
zorunlu hale getirme ayrı değerlendirilir. Önceki belgelerdeki MFA değerlendirme maddeleri
bu kararla bir zorunluluk olarak yorumlanmaz.

Yönetici şifre kurtarma genel kullanıcı akışından ayrı kimlik alanında çalışır; yönetici hesabı
oluşturamaz, genel kullanıcıyı yöneticiye çeviremez veya rol yükseltemez. Token ömrü, tek kullanım,
oturum iptali ve bildirim politikası uygulama öncesi belirlenecek.
Rol atama ve hesap yönetimi izinleri açık matrisle tanımlanacak; yönetici kendiliğinden sahip
olmadığı yetkiyi başkasına veremez. İşlem aktörü/hedefi/kapsamı/sonucu denetlenebilir olmalı.

## Uygulama öncesi kararlar ve kabul örnekleri

Bileşen seçimi tamamlandı. Sonraki tasarım adımı [akışlar ve host sınırlarını](identity-flows.md)
uygulama ayrıntılarına dönüştürmektir.
Sağlayıcı, ayrı kimlik depoları, kullanıcı SSO'su ve yönetici kurtarması birlikte değerlendirilir.
Rol/izin matrisi, başlangıç süper admin kurulumu, üyelik yaşam döngüsü, oturum süreleri,
yetki iptali gecikmesi ve e-posta teslimi sağlayıcı seçimiyle birlikte netleştirilecek.

Uygulamada en az şu negatif senaryolar sınanacak:

- Doğrulanmamış hesap doğrulama dışı endpoint, şifre kurtarma veya ürün/organizasyon işlemine erişemez.
- Aynı e-postanın bir kimlik alanında doğrulanması diğer alandaki hesabı doğrulamaz.
- Genel kullanıcı token/cookie'siyle yönetim API'sine erişim reddedilir; aynı e-posta eşleşmesi bunu değiştirmez.
- Genel kayıt veya şifre kurtarma isteği yönetici hesabı oluşturamaz/değiştiremez.
- Bir organizasyondaki üyelik/rol diğer organizasyonda yetki sağlamaz.
- Ürün erişimi olmayan kullanıcı yalnızca SSO oturumu var diye ürün verisini göremez.
- Sınırlı yönetici yetkisini aşan rol atayamaz ve kendi yetkisini yükseltemez.

Bu senaryolar bugün çalışan auth testleri değildir; auth uygulamasının kabul koşullarıdır.

Kendi yönetilen adayların [karşılaştırması ve önerisi](identity-solution-evaluation.md) hazırlandı;
ASP.NET Core Identity + OpenIddict [ADR-0014](decisions/0014-identity-stack-proposal.md) ile kabul edildi.

İlk veri temeli [ADR-0015](decisions/0015-identity-api-storage-foundation.md) ile uygulanıyor;
genel kullanıcı kayıt/doğrulama API'si [ADR-0016](decisions/0016-public-registration-confirmation-api.md)
ile yerel teslim üzerinden eklendi. Login ve SSO henüz yoktur. Frontend kapsam dışıdır.

## Genel kullanıcı auth ve profil uygulaması

[ADR-0017](decisions/0017-public-auth-sessions-and-profile.md) ile public giriş/code+PKCE/refresh,
oturum yönetimi, kurtarma/parola/e-posta değişimi ve merkezi profil API'si eklenir. İsim/soyisim
kayıtta zorunlu; doğum tarihi/lokasyon/telefon isteğe bağlıdır. Lokasyon alanları ülke ve ADM1/ADM2
GeoNames ID'leriyle [ortak kataloğa](decisions/0027-profile-location-references.md) bağlanır;
isim/kod istemciden kabul edilmez ve hiyerarşi PublicApi tarafından PlatformApi üzerinden doğrulanır.
Telefon doğrulanmış sayılmaz.
Fotoğraf doğrulama/giriş sonrası yüklenir. Tüm görseller [ADR-0018](decisions/0018-r2-webp-media.md)
işlem hattıyla R2'de WebP saklanır. Admin girişi/rol yönetimi bu değişikliğin parçası değildir.

## Güncel yönetici uygulaması

[ADR-0019](decisions/0019-admin-auth-and-permissions.md) ile yönetici cookie girişi, davet/kurtarma,
tek kök kurulumu, altı izin ve özel rol yaşam döngüsü uygulanmıştır. Public token/cookie kabul edilmez.
Yönetici OIDC veya frontend yoktur. Ayrıntılı yollar ve Postman/operatör komutları platform deposunun
[admin API sözleşmesindedir](https://github.com/berkayhuz/huzstudio-platform/blob/main/docs/admin-access-api.md).
Bundan sonraki özelliklerde admin yönetim API/izin/audit/gizlilik ve panel görünümü sözleşmesi aynı
kapsamda ele alınır; henüz yapılmayan panel/işlemler özellik kataloğunda planlı olarak belirtilir.
