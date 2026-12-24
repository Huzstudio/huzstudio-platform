# Yönetici girişi ve erişim yönetimi

Bu host yalnızca yönetim hesaplarına hizmet verir. Genel kullanıcı veritabanı, oturumu, token'ı,
anahtar dizini veya kayıt API'si burada kullanılmaz. Frontend/admin paneli henüz yoktur.
Yetki modeli: ana depodaki ADR-0019. Bu sürüm JSON API ve host'a özel cookie kullanır;
admin OIDC/SSO veya public cookie ile giriş açılmaz. Gelecekteki panel aynı origin/BFF modeliyle
ayrıca bağlanacak; bugün api.huzstudio.com üzerinde gateway yayınlanmış değildir.

## Yerel başlatma ve ilk süper admin

Standart test komutu kendi rastgele port/DB/anahtar dizininde tek kök hesabı oluşturur ve kaldırır.
Elle Postman denemesi için e-postayı ortamdan verin; komut yalnızca geçici yerel mesaj üretir:

```sh
export AdminBootstrap__Email=operator@example.invalid
python3 scripts/verify-identity.py --serve --bootstrap-admin
```

Public localhost:5081, admin localhost:5082 olur. Script'in yazdığı admin private mailbox
konumundaki JSON davetinden userId/token alın; bunlar sırdır, Git'e veya ortak loglara eklenmez.
Ctrl+C tüm bu geçici DB/mesaj/anahtarları siler. Kalıcı geliştirme/üretim kurulumunda önce ayrı
migration credential ile AdminApi --migrate, sonra runtime credential ve ayrı private dizinle
--bootstrap çalıştırılır. Web startup kendiliğinden migration veya hesap oluşturmaz.

Bootstrap yalnızca tamamen boş admin veritabanında çalışır; advisory transaction lock ve
singleton kök kaydı eşzamanlı iki komuttan yalnızca birini kabul eder. Parola üretmez/yazdırmaz.
Davet bir saatliktir; süresi geçerse operatör aynı host ayarları ile
--renew-root-invitation çalıştırabilir. Yenileme yalnızca mevcut, etkin, daveti kabul etmemiş
kök hesap için yapılır; hesabı/parolayı değiştirmez. Komut başarısızlığı güvenli exit code 1'dir.
Kök hesabın davetini kabul ettikten sonra kurtarma normal parola sıfırlama akışıdır.

## Postman akışı

Cookie jar açık olsun; Authorization seçeneğini No Auth yapın. Bu host herhangi bir Authorization
header'ını reddeder. Başlangıçta http://localhost:5082 kullanın.

1. POST /admin-auth/v1/invitations/accept: `{"userId":"...","token":"...","password":"en az 15 karakter"}`.
   204 e-postayı doğrular ve parolayı belirler; otomatik giriş yapmaz. Token tek kullanımlıktır.
2. GET /admin-auth/v1/csrf: dönen token'ı X-CSRF-Token başlığına koyun; csrf cookie'sini koruyun.
3. POST /admin-auth/v1/sessions: `{"email":"...","password":"..."}`. 204 host'a özel HttpOnly cookie verir.
4. Girişten sonra tekrar GET /admin-auth/v1/csrf; yeni kullanıcıya bağlı token'ı kullanın.
5. GET /admin-auth/v1/me, /admin/v1/overview, /admin/v1/permissions ve /admin/v1/capabilities.

Cookie isteyen bütün yazmalar ve login CSRF doğrular. Cookie SameSite=Strict, Domain yok,
Production'da Secure/__Host-. Oturum mutlak bir saat, boşta 15 dakika, kişi başına en çok 10;
her istekte DB durumu/stamp/yetkiler denetlenir. Rol/izin/parola/durum değişince ilgili oturumlar
iptal edilir. Beş hatalı giriş 15 dakika kilitler; başarılı giriş MFA etkin hesabı kabul etmez.
MFA kaydı/doğrulama akışı bu sürümde yoktur, zorunlu değildir.

## API envanteri

| Yol | İşlem / izin |
| --- | --- |
| /admin-auth/v1/me | GET, kendi hesabı/izinleri/oturum ID |
| /admin-auth/v1/sessions | GET kendi oturumları; DELETE hepsini kapat |
| /admin-auth/v1/sessions/{id} | DELETE yalnızca kendi oturumu |
| /admin-auth/v1/password-changes | POST currentPassword/newPassword; yeniden giriş gerekir |
| /admin-auth/v1/password-resets | POST email; her geçerli biçimli adres için 202 |
| /admin-auth/v1/password-resets/complete | POST userId/token/password; 204, otomatik giriş yok |
| /admin/v1/overview | GET administration.overview.read; yalnızca admin hesap sayıları |
| /admin/v1/capabilities | GET administration.overview.read; backend/panel durum envanteri |
| /admin/v1/permissions | GET administration.roles.read; sabit izin kataloğu |
| /admin/v1/administrators | GET administration.administrators.read; POST .manage |
| /admin/v1/administrators/{id} | GET administration.administrators.read; ETag verir |
| /admin/v1/administrators/{id}/roles | PUT administration.administrators.manage; roleIds |
| /admin/v1/administrators/{id}/status | PUT administration.administrators.manage; disabled |
| /admin/v1/administrators/{id}/invitations | POST administration.administrators.manage; davet yenileme |
| /admin/v1/roles | GET administration.roles.read; POST .manage |
| /admin/v1/roles/{id} | GET .read; DELETE .manage |
| /admin/v1/roles/{id}/permissions | PUT administration.roles.manage |
| /admin/v1/audit-events | GET administration.audit.read; actorId/event/targetType/targetId/outcome/from/to |

Yönetici oluşturma gövdesi email/firstName/lastName/roleIds içerir; parola almaz. Davet kabulü
e-posta doğrulaması ve kendi parola seçimi içindir. Davet yenileme/sıfırlama en az 60 saniye
aralıklıdır; doğrulanmamış/pasif/yok hesap için reset mesajı çıkmaz. Reset 30 dakika ve tek
kullanımlıktır. Davet/reset mesajları ayrı korumalı outbox ve admin taşıyıcısından gider.

Özel rol oluşturma: name (3–64 ASCII harf/rakam/tire/alt çizgi), description (en çok 250),
permissions (katalogdaki benzersiz değerler). Güncelleme description/permissions alır; rol adı
bu sürümde değişmez. Wildcard/uydurma izin reddedilir. Boş izin/rol listesi geçerlidir.

SuperAdmin tek kök hesaba ayrılmıştır; HTTP üzerinden atanamaz. AccessManager bütün mevcut
yedi izne, Viewer beş okuma iznine sahiptir. Yerleşik roller değiştirilemez/silinemez. Kök hesabın
rolü/durumu HTTP ile değişmez. Yönetici kendinin rolünü/durumunu veya kendi bağlı özel rolünün
izinlerini değiştiremez. Yöneticiler yalnızca kendi etkin izinlerinin alt kümesini verebilir,
aynı sınırdaki diğer yöneticileri/rolleri yönetebilir. AccessManager kök hesap değildir.
Atanmış rol silinmez (409). Hesap silme, yönetici profil düzenleme ve MFA yönetimi eklenmedi.

Rol/hesap değişikliği için detay GET ETag değerini aynen If-Match başlığına koyun; eksik 428,
eski 412. Yazmalar DB kilidi içinde aktörü/yetkiyi tekrar doğrular. İki eski sürümlü eşzamanlı
istekten biri başarılı olur. Liste uçları pageSize (1–100, varsayılan25)/cursor alır;
items/nextCursor döner. Cursor 15 dakika, aktör ve liste türüne bağlıdır; değişiklik/geçersizlik400.
Tam snapshot garantisi yoktur; yeni eklenen kayıtlar sonraki sayfalarda görünebilir.

## Gelecekteki admin paneli

/capabilities backendState/panelState/managementState alanlarıyla mevcut durumu
bildirir. Public auth/profil/görsel özellikleri backend'de vardır; bunları yöneten admin API'leri
henüz yoktur. Admin yönetimi public DB'ye çapraz sorgu yapmaz. Bundan sonra her özellik için
panelde gösterilecek veri/işlem, yönetim API'si, izin, audit ve gizlilik sözleşmesi birlikte
belirlenecek. PanelState ancak gerçekten arayüz ve yetki testleri tamamlanınca güncellenir.

## İşletim

AdminIdentity__Directory mutlak private dizindir; public dizinle paylaşılmaz. Development'ta
AdminDelivery__Mode=Local; üretimde Resend ve AdminIdentity__ProtectionCertificatePath/ProtectionCertificatePassword
zorunludur. Resend ayarları mevcut Resend__ApiKey/FromEmail/FromName'dir. Public PFX/key ring
admin'e verilmez. Admin oturum/davet/outbox koruma amaçları public'ten ayrıdır.
Audit aktör/hedef/sabit işlem/sonuç/zaman içerir; PII/token/body içermez,90 gün tutulur.
Audit listesi en yeni kayıttan eskiye sıralanır. Filtreler tam eşleşmedir: event/targetType/outcome
küçük harf kodu, actorId/targetId en fazla128 karakterlik kimliktir; from dahil, to hariç anlıktır.
Geçersiz değer veya from>=to 400 döner. Cursor filtre imzasına bağlıdır; başka filtreyle kullanılamaz.
Hedef ve işlem aramaları için (TargetType, TargetId, OccurredAt) ve (Event, OccurredAt) indeksleri vardır.
Harici immutable audit, gateway/TLS, gerçek e-posta teslim ve yük testleri üretim öncesi ayrı iştir.
OpenAPI yalnızca Development /openapi/v1.json; frontend/Swagger UI oluşturulmadı.


## Next.js paneli ve kullanıcı dizini

Bağımsız huzstudio-admin deposunda Next.js/Kumo paneli vardır (ana depo ADR-0020).
Panel/BFF frontend sunucusunda, API host'ları backend sunucusunda çalışır. Tarayıcı admin origin'ine
bağlanır; yönetici cookie'si host-only kalır. Backend adresi frontend runtime server-only ayarıdır.
Genel kullanıcı yönetimi için GET /admin/v1/users, platform.users.read iznini gerektirir.
pageSize1–100, email başlangıcına göre search (en çok100), actor/search bağlı cursor desteklenir.
Yanıt items/nextCursor; kullanıcı id/email/firstName/lastName/emailConfirmed/disabled içerir.
Profilin diğer PII alanları, parola hash'i ve token dönmez. Bu sürüm salt okunurdur.

AdminApi public DB'ye erişmez. Management__PublicBaseUrl ve iki backend'de aynı bağımsız
Management__SigningKey (base64 en az32 rastgele byte) ayarlanır. Key frontend'e verilmez.
AdminApi30 saniyelik dar issuer/audience/type/scope doğrulamalı assertion ile PublicApi
/internal/admin/v1/users çağırır. Bu iç yol yalnız backend ağına açılmalıdır; gateway dışarı
yayınlamamalıdır. Genel kullanıcı token/cookie'si reddedilir. Eksik yapılandırmada admin listesi503,
public iç endpoint kapalıdır. Otomatik test script'i anahtarı geçici üretir; gerçek sır yazdırmaz.
Yeni izin migration'ı Viewer/AccessManager/SuperAdmin rollerini günceller ve mevcut ilgili
oturumları iptal eder; özel rollere kendiliğinden izin eklenmez. E-posta prefix indeksi yeni
PublicApi migration'ıyla gelir. Public altı, admin üç migration'a sahiptir.

Yeni backend aşaması: [kullanıcı yönetimi, MFA, organizasyon/operasyon sözleşmesi](admin-integration-v2.md).
Önceki salt-okunur ve MFA-yok notları önceki sürümü anlatır. Tasarım dalındaki frontend
entegre edilene kadar bu yeni yeteneklerin panelState değeri planned kalır.

## Ortak Turnstile

Anonim giriş/davet/kurtarma uçları ADR-0024 ve [ortak Turnstile](turnstile.md) sözleşmesini uygular.
Config GET anonimdir; secret hiçbir yanıtta dönmez. Yeni handler bazında sabit action seçilir.
