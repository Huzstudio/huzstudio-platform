# ADR-0019: Bağımsız yönetici girişi ve izin yönetimi

Durum: Kabul edildi — yönetici girişi/rol yönetimi ve gelecekte merkezi panel talebi.

## Kapsam ve güven sınırı

AdminApi kendi PostgreSQL/credential/DP key ring/application/scheme/cookie/token amaçlarını
kullanır. PublicApi'ye proje referansı veya kullanıcı tablosu erişimi yoktur. Public cookie,
bearer token, rol claim'i veya aynı e-posta yönetim yetkisi sağlamaz. Admin JSON session kanalı
bu aşamanın kapsamıdır; admin OIDC/issuer veya frontend oluşturulmaz. Gelecek admin.huzstudio.com
paneli aynı origin/BFF üzerinden bu API'yi kullanır; .huzstudio.com domain cookie/CORS wildcard yoktur.

Cookie mutlak 1 saat, DB idle 15 dakika, sliding kapalı; her istekte kullanıcı/aktif/onay/stamp,
oturum ve güncel izinler DB'den kontrol edilir. Kullanıcı başına en çok 10 oturum. Login ve
cookie ile yetkili yazmalarda CSRF; başarısız parola 5/15 dakika kilit. MFA zorunlu değildir ve
henüz uygulanmaz; MFA flag'i etkin hesabın sessizce parolayla geçmesine izin verilmez.
Normal login, credential veya kurtarma HTTP yanıtında bearer token üretilmez.

## İlk süper admin ve davet

Bootstrap sadece açık --bootstrap CLI ve ortamdan AdminBootstrap__Email ile yapılır. Web signup,
kodda parola, startup seeding ve idempotent parola sıfırlama yoktur. Singleton DB işareti +
transaction advisory lock eşzamanlı ikinci bootstrap'ı reddeder. Tek root kullanıcı kaydı ve
korunan SuperAdmin rolü oluşturulur; 1 saatlik tek kullanımlık davet özel outbox'a gider.
E-posta sahibi daveti doğrulayıp ilk parolayı kendi belirler; e-postayla parola gönderilmez.
Süresi geçen pending root daveti yalnız açık --renew-root-invitation operatör komutuyla,
60 saniye cooldown ile yenilenebilir; doğrulanmış hesabın parolası bu komutla değişmez.
Davet/kurtarma amacı ve kriptografisi public'den ayrıdır. İlk root işaretinin operatörce silinmesi
tehdit modelindeki DB-owner güvenini aşar; mutlak operator-proof garanti verilmez.

Root HTTP üzerinden devredilemez/silinemez/devre dışı bırakılamaz veya rolü kaldırılamaz.
Yeni SuperAdmin HTTP'den atanamaz. Ek root/devir/break-glass ayrı tasarım ister; sıradan yönetici
oluşturma bu yetkiyi içermez. Gerçek root e-postası seçilmeden bu çalışma canlı hesap oluşturmaz.

## Roller ve izinler

| İzin                                 | İşlem                                        |
| ------------------------------------ | -------------------------------------------- |
| administration.overview.read         | Yönetim özeti/özellik kataloğu               |
| administration.administrators.read   | Yönetici listesi/detay                       |
| administration.administrators.manage | Davet, davet yenileme, etkinlik ve rol atama |
| administration.roles.read            | Rol/izin kataloğu                            |
| administration.roles.manage          | Özel rol oluşturma/izin değiştirme/silme     |
| administration.audit.read            | Yönetim denetim kayıtları                    |

Başlangıç SuperAdmin tüm izinleri taşır. Korunan AccessManager bütün operasyon izinlerini,
Viewer yalnız okuma izinlerini taşır; ikisi SuperAdmin değildir. Özel roller yalnız katalogdaki
izinlerden oluşur; wildcard/istemci claim'i yetki değildir. Bilinmeyen izin reddedilir. Atanan
rolün izinleri aktörün güncel izinlerinin alt kümesi olmalıdır. Aktör kendisini veya kendisinden
fazla yetkili hedefi yönetemez. Root bütün hedefleri yönetebilir; root koruması yine geçerlidir.
Atanmış rol silinemez; built-in roller HTTP ile değiştirilemez. Rol/kullanıcı değişiminde If-Match
ve transaction lock stale/race güncellemelerini engeller. Güvenlik yazmaları aynı DB'de seri,
rol verme işlemi lock altında yeniden yetkilendirilir; değişen kullanıcı/rol oturumları iptal edilir.
İzinler cookie'ye kalıcı role listesi olarak gömülmez. Devam etmekte olan istekler geri alınmaz.

## Kurtarma, kayıt ve gelecek panel

Yalnızca doğrulanmış aktif yöneticinin 30 dakikalık, tek kullanımlık reset isteği teslim edilir;
var/yok/pending/disabled aynı genel 202 alır. Parola değiştirme/reset bütün yönetici oturumlarını
iptal eder; rol veya onay vermez. Yerel private mailbox ve Resend korumalı outbox teknik taşıyıcıyı
paylaşabilir; entity, challenge, payload amacı ve DP key ring'i paylaşılmaz. Gerçek e-posta gönderimi
otomatik testlerde kapalıdır. Denetimde aktör/hedef/olay/sonuç/UTC, sır/PII olmadan 90 gün tutulur.

Korunan yönetim grubu varsayılan ret uygular. Listeler sınırlandırılmış cursor sayfalama kullanır;
OpenAPI Development'da JSON sunar. Özellik kataloğu backend/panel durumlarını açık ayırır;
katalog girdisi public kullanıcı yönetimi veya ürün yönetim endpoint'inin var olduğu iddiası değildir.
Bundan sonraki her özellikte yönetim görünümü/API, izin, audit, veri azaltımı ve test koşulları
aynı işte tanımlanır. Panel henüz yapılmaz; hassas veri, parola hash'i/token/key panel API'sine açılmaz.

Dayanak: [ASP.NET Core roller](https://learn.microsoft.com/aspnet/core/security/authorization/roles?view=aspnetcore-10.0),
[OWASP varsayılan ret](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html),
[DP izolasyonu](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0).
