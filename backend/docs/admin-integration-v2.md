# Admin entegrasyonu: kullanıcı yönetimi, MFA, organizasyonlar ve operasyon

Backend contract. The independent huzstudio-admin repository now integrates public user management,
admin self-service MFA, organizations/products and operations with real backend browser tests.
The BFF exposes explicit method/path mappings; keyfi proxy açılmaz. Mevcut cookie, CSRF ve no-store kuralları geçerlidir.

## İzinler

| İzin | Kapsam |
| --- | --- |
| platform.users.read | Mevcut minimal kullanıcı listesi |
| platform.users.profile.read | Ayrıntılı kişisel profil okuma |
| platform.users.manage | Profil düzenleme, erişim durumu ve oturum iptali |
| platform.organizations.read | Organizasyon, üyelik ve ürün erişimleri |
| platform.organizations.manage | Organizasyon ve üyelik/ürün erişimi düzenleme |
| platform.products.read | Ürün kataloğu |
| platform.products.manage | Ürün kataloğu oluşturma/düzenleme |
| platform.operations.read | Sınırlandırılmış operasyon log ve metrik okuma |

Yeni hassas izinler mevcut Viewer/AccessManager rollerine otomatik eklenmez. Kök hesap kataloğu
canlı okur; özel rol oluşturup açıkça atayabilir. UI izni kontrol etse de backend ayrıca doğrular.

## Genel kullanıcı

GET /admin/v1/users/{id}: id/email/emailConfirmed/disabled/profile/legacyLocationNeedsReview/version ve ETag.
profile: firstName,lastName,birthDate,countryId,administrativeAreaId,administrativeDistrictId,phoneNumber;
oluşturulmamışsa null. Lokasyon adları ortak katalog API'sinden alınır; eski metin kayıtları yalnızca
legacyLocationNeedsReview ile işaretlenir.
Bu PII yanıtı profile.read gerektirir. Fotoğraf byte'ı, key, parola/MFA/credential dönmez.

PUT /admin/v1/users/{id}/profile: PublicApi ProfileRequest sözleşmesi; firstName/lastName zorunlu,
doğum gelecekte olamaz, ülke/ADM1/ADM2 GeoNames ID'leri aynı kaynak hiyerarşisinde doğrulanır;
telefon E.164. Serbest metin lokasyon değerleri kabul edilmez. Katalog servisi erişilemezse503.
E-posta, parola veya doğrulama durumu bu yoldan değişmez. Profil yoksa409; yönetici eksik
profil oluşturup e-posta doğrulamasını atlatamaz. Profil yazımı mevcut public profil sürümüyle yarışır.

PUT /admin/v1/users/{id}/status: {"disabled":true|false}. POST /admin/v1/users/{id}/sessions/revoke:
boş gövde. Üç yazma da If-Match (detay GET ETag) ve admin CSRF ister; eksik428/eski412.
Başarı204, bulunamazsa404. Durum değişimi ve revoke tüm oturum/OIDC token/authorization'ları
iptal eder. Kapatma bekleyen challenge ve outbox'ı da kaldırır; yeniden açma giriş üretmez.
Kalıcı silme/anonimleştirme endpoint'i yoktur. Audit kaynak servis transaction'ında PII'siz tutulur.

Yalnız sunucular arası assertion issuer/audience/scope/method/path+query/body hash'e bağlıdır;
yazma assertion'ı public DB'de tek kullanımlıktır. Assertion30s (+5s saat toleransı), HTTPS ve
private network gerekir. Admin kendi DB'sinden public tablo sorgulamaz.

## MFA (iki ayrı kimlik alanında)

Public önek /auth/v1/mfa, admin önek /admin-auth/v1/mfa. Cookie ile self-service; hiçbir
platform rolü başka hesabın MFA'sını kaldıramaz. Yazmalar CSRF ister. GET önek/: enabled ve
recoveryCodesLeft. POST önek/setup: {"currentPassword":"..."}; sharedKey/authenticatorUri/expiresAt
bir kez gösterilir. QR kodu UI yerelde üretmelidir; üçüncü taraf QR hizmetine sır gönderilmez.
Setup10 dakika; etkin faktörü tekrar setup etmek409. POST önek/enable: currentPassword/code;
geçerli TOTP ile10 recoveryCodes döner. Activation, disable ve codes yenileme oturumları kapatır.

POST önek/disable ve POST önek/recovery-codes: currentPassword ile code veya recoveryCode
(ikisi birden değil). Kodları yalnız başarılı yanıt sırasında göster/sakla; panel/log/analytics/cache'e
yazma. Kod yenileme önceki bütün kurtarma kodlarını geçersiz kılar. Yanlış kanıt login lockout'una
sayılır. DB'de sır şifreli, kurtarma kodları hash'tir. Realm/user'a bağlı DP anahtar yedekleri gerekir.

Login mevcut /sessions gövdesine isteğe bağlı twoFactorCode veya recoveryCode ekler.
MFA kapalıyken mevcut email/password akışı değişmez. Admin MFA açıkken eksik/geçersiz/tekrar kullanılmış faktör401; session verilmez.
Public girişinde doğru parola ve eksik faktör409 `two_factor_required` döndürür;
geçersiz veya tekrar kullanılmış faktör yine401 döndürür. Hata e-posta/parola/faktör hangisinin yanlış olduğunu açıklamaz.
TOTP6 basamak SHA1/30s ±1 pencere; kullanılan zaman adımı yeniden kabul edilmez.
Kurtarma kodu32 hexadecimal karakterdir, tek kullanımlık ve10 adettir. Parola sıfırlama MFA'yı
kaldırmaz. Cihaz hatırlama, SMS, MFA admin reseti ve break-glass API'si yoktur.

## Organizasyon ve ürün kataloğu

Organizasyon verisi PlatformApi'nin ayrı OrganizationsDbContext/veritabanındadır. Public ve admin
kimlik DB'leriyle tablo/credential paylaşılmaz. Müşteri self-service veya ürün içi kaynak API'si
henüz yoktur; bu uçlar yalnız platform admin yönetim yüzeyidir.

- GET /admin/v1/organizations?pageSize=25&cursor=...: items,nextCursor; boyut1–100, cursor aktöre bağlı15dk.
- POST /admin/v1/organizations: name(1–200),ownerUserId. Sahip doğrulanmış/etkin genel kullanıcı olmalı.201{id}.
- GET /admin/v1/organizations/{id}: organization(id,name,disabled,version,createdAt),members,products ve ETag.
- PUT /admin/v1/organizations/{id}: name,disabled. If-Match gerekir;204.
- PUT /admin/v1/organizations/{id}/members/{userId}: role="Owner"|"Administrator"|"Member".
  İsimlerin UI karşılığı Sahip/Yönetici/Üye. Kullanıcı etkin/doğrulanmış olmalı; If-Match organizasyon ETag.
- DELETE aynı membership yolu: üyeliği kaldırır; son Owner kaldırma/düşürme409.
- GET /admin/v1/products: en çok100 ürün; id,name,disabled,version.
- POST /admin/v1/products: id(küçük ASCIIharf/rakam/tire2–64),name(1–100),disabled;201{id}.
- GET /admin/v1/products/{productId}: ürün detayı ve ETag.
- PUT /admin/v1/products/{productId}: name,disabled; detay GET ETag değeriyle If-Match.
- PUT/DELETE /admin/v1/organizations/{id}/products/{productId}: erişim ver/kaldır; organizasyon ETag.
  Atama yalnız etkin ürüne yapılır. Katalog oluşturmak gerçek Dine/Stay uygulaması oluşturmaz.

Ürün/organizasyon kalıcı silinmez. Yazmalar DB transaction/advisory lock, sürüm ve tek kullanımlık
assertion ile korunur. Üyelik organizasyon başına100, erişim64, katalog100 sınırındadır; sınır409.
İkinci owner ekleyip eski owner rolünü düşürmek sahiplik devridir; atomik son-owner kontrolü vardır.
Genel kullanıcı başka organizasyonun verisini okumak için bu admin kanalı kullanamaz.

## Operasyon

GET /admin/v1/operations/{kind}?service=...; kind logs|requests|duration. service yalnız
huzstudio-platform-api|huzstudio-identity-public|huzstudio-identity-admin. operations.read gerekir.
JSON Grafana veri kaynağı cevabıdır (status,data.result); logs15dk/son25; requests5dk istek hızı,
duration5dk p95 saniye. Serbest LogQL/PromQL, URL veya zaman parametresi kabul edilmez.
Yanıt en çok256KiB, bağlantı1s/toplam3s; eksik/kapalı Grafana503. Okuma audit'e yazılır.

Yerel Grafana paneli ops/observability ile3030 portundadır. All-in-one imaj yalnız geliştirme/test
çözümüdür; production kurulmuş sayılmaz. Gönderilen operasyon logları yalnız lifecycle ve sabit
method/route şablonu/status içerir; gerçek URL/query/body/cookie/Authorization/PII/IP yoktur.
Admin audit kaydıyla operasyon logunu birbirine karıştırmayın. Panel integration is implemented for user management, own admin MFA, organizations, products
and operations. Public self-service frontend, media management, permanent deletion and a combined
service-health panel remain outside this completion statement.

PlatformApi yönetim imzası için Management__PlatformSigningKey, PublicApi için ayrı
Management__SigningKey kullanılır. PublicApi platform yönetim anahtarını almaz; frontend ikisini de almaz.


Genişletilmiş merkezi izleme uçları, filtreler ve ölçüm/uyarı sınırları:
[operasyon paneli sözleşmesi](operations-dashboard.md). ADR-0022 geçerlidir.

## Kullanıcı desteği ve görsel moderasyonu (ADR-0023)

`GET /admin/v1/users/{id}/security`: yalnız `platform.users.security.read` izniyle doğrulama,
erişim, MFA, geçici kilit bitişi ve etkin oturum sayısı. Kimlik sırları/oturum anahtarları dönmez.
`GET /admin/v1/users/{id}/media` ve `/photo`: `platform.users.media.read`; metadata ETag ve
hasPhoto, fotoğraf yalnız önbelleksiz WebP. `DELETE /photo`: `platform.users.media.manage`, CSRF ve
metadata ETag/If-Match zorunlu. PublicApi assertion/makbuz/audit sınırları korunur. Fiziksel nesne
silme mevcut bekleyen silme işçisiyle gerçekleşir. Yeni izinler yerleşik rollere eklenmez.

## Mail merkezi

Genel kullanıcı mail gönderimi, otomatik güvenlik maili geçmişi, iptal ve yeniden deneme
sözleşmesi: [mail merkezi](mail-center.md). Üç yeni mail izni yerleşik rollere eklenmez.

### Kullanıcının kendi hesap yaşam döngüsü

Public account freeze/delete, yönetici Disabled durumundan ayrıdır. Yönetici erişim açma işlemi
FrozenAt veya DeletionScheduledAt alanlarını temizlemez; yönetici kapatması ise kullanıcı başarılı
girişiyle aşılamaz. Yeni işlemler public self-service account scope'undadır; admin rol izinleri
veya platform ürün üyelikleri otomatik genişletilmez. Kalıcı kimlik silmesinde profile/session,
public mail ve kullanıcıya bağlı public audit kayıtları temizlenir. Harici ürün/organizasyon
verilerinin sahibi ilgili servislerdir; bu sürüm başka DB'deki veriyi sildiğini iddia etmez.
