# Genel kullanıcı auth ve merkezi profil API'si

Backend-only yerel uygulama. Frontend, Dine/Stay, yönetici girişi/rol yönetimi ve canlı dağıtım yoktur.
Karar: [ADR-0017](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/decisions/0017-public-auth-sessions-and-profile.md).
Kayıt/doğrulama sözleşmesi [ayrı belgededir](public-registration-api.md).

## Yerel başlatma ve Postman

```sh
dotnet restore Huzstudio.Platform.sln --locked-mode
dotnet build Huzstudio.Platform.sln -c Release --no-restore
python3 scripts/verify-identity.py --serve
```

Docker çalışmalıdır. Public http://127.0.0.1:5081; admin http://127.0.0.1:5082.
Script iki first-party public test istemcisi oluşturur; kullanıcı hesabı oluşturmaz.
Ctrl+C yalnızca kendi geçici DB/API/mailbox/key verilerini kaldırır. Anahtarlar süreç yeniden
başlatması boyunca korunur; script sona erdiğinde silinir. Kalıcı geliştirme ortamı değildir.

1. POST /auth/v1/registrations ile isim/soyisim/e-posta/parola gönderin.
2. Özel mailbox mesajındaki UserId/Token ile POST /auth/v1/email-confirmations yapın.
3. GET /auth/v1/csrf yapın; Postman cookie jar açık kalsın. Dönen token'ı X-CSRF-Token başlığına koyun.
4. POST /auth/v1/sessions gövdesi `{"email":"test@example.invalid","password":"en-az-15-karakter-parola"}`; başarı 204 ve host-only HttpOnly cookie.
5. Girişten sonra GET /auth/v1/csrf ile yeni, kullanıcıya bağlı CSRF token'ı alın.
6. GET /auth/v1/profile; güncellemede dönen ETag değerini If-Match başlığında gönderin.

GET /auth/v1/csrf anonim veya girişli bağlama bağlı token üretir; login yetkisi değildir.
Giriş ve cookie ile yetkilendirilen tüm yazma işlemleri CSRF ister. Kayıt/doğrulama/kurtarma
başlatma, cookie yetkisine dayanmaz; tamamlamada token ve gerektiğinde parola gerekir.
CORS credentials kapalıdır; wildcard origin/domain cookie yoktur. Gelecek frontend aynı
kimlik origin'i/BFF ile entegre edilmelidir; istemci UI'sı eklenmedi.

Development OpenAPI JSON: GET /openapi/v1.json. Swagger UI veya frontend yoktur.
OIDC protokol keşfi ayrı /.well-known/openid-configuration adresindedir.

## JSON uçları

| Yöntem / yol | Gövde / kapsam | Başarı |
| --- | --- | --- |
| GET /auth/v1/csrf | Cookie bağlamı | 200 token |
| POST /auth/v1/sessions | email, password, CSRF | 204 cookie |
| GET /auth/v1/sessions | Oturum sahibi | 200 en çok 100 etkin oturum |
| DELETE /auth/v1/sessions | Tüm oturumları iptal, CSRF | 204 |
| DELETE /auth/v1/sessions/{id} | Yalnızca sahibinin oturumu, CSRF | 204; yoksa 404 |
| POST /auth/v1/password-resets | email; hesap keşfine karşı genel yanıt | 202 |
| POST /auth/v1/password-resets/complete | userId, token, password | 204 |
| POST /auth/v1/password-changes | currentPassword, newPassword, oturum/CSRF | 204 |
| POST /auth/v1/email-changes | email, password, oturum/CSRF | 202 |
| POST /auth/v1/email-changes/complete | userId, token | 204 |
| GET /auth/v1/profile | Yalnızca kendi merkezi profili | 200 + ETag |
| PUT /auth/v1/profile | Profil alanları, If-Match, oturum/CSRF | 204 + yeni ETag |
| PUT /auth/v1/profile/photo | base64, If-Match, oturum/CSRF | 204 + yeni ETag |
| GET /auth/v1/profile/photo | Yalnızca sahibi | 200 image/webp |
| DELETE /auth/v1/profile/photo | If-Match, oturum/CSRF | 204 + yeni ETag |

Girişte bilinmeyen/yanlış/doğrulanmamış/devre dışı/kilitli hesap genel 401 alır. Beş başarısız
parola girişinden sonra 15 dakika kilit; aynı hesaptaki yarışlar satır kilidiyle seri çalışır.
Aktif kullanıcı başına en çok 20 oturum; 21. giriş en eski oturumu iptal eder. Cookie 8 saat
mutlak, sliding/remember-me yok. Yenileme yetkisi 7 günlük DB oturumuyla sınırlıdır.

Kurtarma yalnızca doğrulanmış aktif hesaba 30 dakikalık, tek kullanımlık token kuyruğa alır;
bilinmeyen/doğrulanmamış hesap aynı 202 alır ve mesaj üretilmez. Hesap/amaç başına 60 saniye
cooldown vardır. E-posta değişikliğinde önce mevcut parola, sonra yeni adresin doğrulanması gerekir;
eski adres tamamlamaya kadar geçerlidir. Sıfırlama/değişiklik otomatik login yapmaz. Parola/e-posta
başarılarında stamp, oturumlar ve mevcut OpenIddict token/grant kayıtları aynı transaction içinde iptal edilir.
Mevcut token ile profil erişimi her istekte token durumu + kullanıcı/stamp/oturum doğrular.
Harici kaynak servisler henüz yoktur; introspection ve iş yetkisi entegrasyonu olmadan anlık uzak
iptal vaadi verilmez. Devam etmekte olan isteklerin iptal edilen işlemi geri aldığı iddia edilmez.

Güvenli validation 400; kimlik 401; eski ETag 412; If-Match yoksa 428; kota 429;
R2 kapalı/erişilemezse 503. Kimlik isteği 16 KiB; yalnızca fotoğraf JSON isteği 12 MiB ile sınırlıdır.
Fotoğrafın sıkıştırılmış girdisi en çok 8 MiB, boyutu 4096x4096; [görsel sözleşmesine](media-storage.md) bakın.
Varsayılan sınırlar 2 eşzamanlı HTTP isteği ve **30/dakika**; instance düzeyindedir.
Test harness'i 1000/dakika kullanır. Görsel decode eşzamanlılığı ayrıca 1'dir.

## Ortak profil

```json
{
  "firstName": "Ada",
  "lastName": "Lovelace",
  "birthDate": "1990-12-10",
  "countryId": 298795,
  "phoneNumber": "+905551234567"
}
```

İsim/soyisim zorunlu, trim ve en çok 100 karakter; diğer alanlar null olabilir.
Doğum tarihi salt ISO tarih, 1900-01-01 ile bugün arasında; yaş/kimlik doğrulaması değildir.
Lokasyon alanları `countryId`, `administrativeAreaId` ve `administrativeDistrictId` GeoNames
kimlikleridir. `countryId` ülke kataloğu kaydını; ADM1 ve ADM2 ise seçilen ülkenin idari alanlarını
gösterir. Bunların yerel adları her ülkede “il/ilçe” karşılığı olmayabilir. İstemciler kayıt öncesi
`GET /locations/v1/entries?kind=country` ile başlamalı; alt seçenekleri `parentId` ile aynı ortak
katalogdan yüklemelidir. İsim, ülke kodu veya serbest metin lokasyon alanı yazma isteğinde kabul
edilmez. `administrativeAreaId` için ülke; `administrativeDistrictId` için ülke ve ADM1 gerekir.
PublicApi her yazmada PlatformApi `POST /locations/v1/selections/validate` çağrısıyla kayıt türünü,
etkinliğini ve ata ilişkisini doğrular. Geçersiz ilişki 400 `validation_failed`; katalog servisi
ulaşılamazsa/yanıtı beklenmiyorsa 503 olur. Çağrı 1 saniye bağlantı ve 3 saniye toplam bütçelidir;
retry yoktur. Üç alan da null ise dış çağrı yapılmaz.
Telefon E.164 biçimi, 8–15 rakam; her zaman phoneNumberConfirmed=false, SMS doğrulaması yoktur.
PUT tam değişimdir; isteğe bağlı alanı null göndermek temizler. `GET /profile` yalnızca bu üç ID'yi
ve olası eski metin değerlerinin incelenmesi için `legacyLocationNeedsReview` boolean'ını döndürür;
adlar/kaynak kayıtları ortak lokasyon API'sinden alınır. Kimlik, rol, doğrulama, fotoğraf
anahtarı gibi sunucu alanları DTO'da yoktur; istemci bunları yazamaz. Profil değişimi ürün
üyeliği/yetkisi oluşturmaz. Doğum tarihi, telefon ve konum access/ID token'larına konulmaz.
Fotoğraf kayıt tamamlanıp giriş yapıldıktan sonra yüklenir; anonim dosya/URL alma yoktur.

## OIDC, PKCE ve API erişimi

Discovery /.well-known/openid-configuration; authorization /connect/authorize; token /connect/token;
revocation /connect/revoke; introspection /connect/introspect. Protokol yanıtları OAuth/OIDC biçiminde,
JSON Problem Details dalından ayrıdır; ingress/kota/timeout/trace uygulanır. Parola/client credentials
ve implicit grant açık değildir; sadece code + S256 PKCE ve dönen refresh desteklenir.

--serve istemcileri local-test-a / local-test-b; exact redirect adresleri sırasıyla
http://127.0.0.1:5099/local-test-a ve /local-test-b. Bunlar bir frontend sunucusu oluşturmaz.
Postman token isteğinde aynı redirect/client_id ve 43–128 karakter PKCE verifier kullanılmalıdır.
Tarayıcı girişi UI'sı yoktur; önce JSON session endpoint'iyle cookie edinilir, ardından authorize
çağrılır. Cookie yoksa veya prompt=login gerekiyorsa login_required döner; API kullanıcıyı bir
olmayan ekrana yönlendirmez. prompt=none mevcut oturumla çalışır. UI daha sonra ayrı geliştirilir.

Access token 5 dakika, code 1 dakika, refresh 7 gün; refresh rotation açık ve reuse leeway sıfırdır.
Yanlış/eksik PKCE, istemci/redirect uyuşmazlığı, kod/refresh replay ve scope ihlalleri reddedilir.
Scope huzstudio.profile kendi profil API'si içindir; hesap/oturum yönetimi huzstudio.account ister.
Cookie aynı yetkileri sahibine verir, CSRF şartı devam eder. Audience huzstudio.public.profile;
issuer açık PublicAuth__Issuer ayarıdır; üretimde mutlak HTTPS, Development'da loopback HTTP olabilir.
Aynı DB sadece bu kimlik host'unda kullanılır; iş servisleri kimlik DB'sine bağlanmayacak.

Operatör istemci kaydı (mevcut runtime DB/key/issuer ayarlarıyla):

```sh
dotnet run --project src/Huzstudio.Platform.Identity.PublicApi -c Release --no-build --no-restore --no-launch-profile -- --register-client client-id https://trusted.example/callback
```

Bu yalnızca operatörün açıkça güvenilen first-party/test istemcisini provision etmesidir. HTTP dynamic
registration, wildcard redirect ve genel üçüncü taraf implicit consent yoktur. Gizli web/BFF client
provisioning ve gerçek uygulamaların entegrasyonu o uygulamalar geliştirildiğinde yapılır.

## Teslim, anahtarlar ve işletim

Varsayılan Delivery__Mode=Local; özel mailbox, gerçek gönderim yoktur. Resend için
Delivery__Mode=Resend, RESEND_API_KEY, RESEND_FROM_EMAIL, RESEND_FROM_NAME ortamdan verilir.
Ortak gönderici adı Huzstudio; önerilen adres noreply@huzstudio.com. Anahtar için gerçek değer içeren
.env dosyası checkout dışında ve 0600 izinli tutulmalıdır. Gönderim hedefi sabit HTTPS api.resend.com;
redirect/HTTP response logu kapalı; outbox Guid'i Idempotency-Key olur. Mesajda plaintext parola yoktur.
Frontend olmadığı için mesaj şu an userId/token/purpose içerir; link URL'si Host/istemci girdisinden üretilmez.

Bu makinedeki geçici Resend ayarları Git dışında ~/.config/huzstudio/resend.local.env içindedir.
Yeni anahtarla güncelledikten sonra dosyayı ortamına yükle (set -a / source / set +a).
Gerçek gönderim yalnızca açık yerel komutla etkinleşir; otomatik doğrulama bunu kapatır:

```sh
python3 scripts/verify-identity.py --serve --resend
```

Üretim/Staging Local taşıyıcıyı reddeder. Resend yanında mutlak private IdentityKeys__Directory,
IdentityKeys__ProtectionCertificatePath/Password, PublicAuth__SigningCertificatePath/Password ve
PublicAuth__EncryptionCertificatePath/Password gerekir. PFX dosyaları 0600, ayrı imzalama/şifreleme
sertifikaları geçerli/private key içermelidir. Data Protection XML üretimde koruma sertifikasıyla
şifrelenir. Development PFX/key ring yalnızca private dizin izinleriyle korunur; test/live anahtarı değildir.

Operasyon logları credential/PII içermez. Ayrı AuditEvents tablosu opak kullanıcı kimliği, sabit olay
adı ve UTC zaman tutar; 90 gün sonra sınırlı batch ile temizlenir. Parola/token/e-posta/telefon/IP yoktur.
Oturum/challenge/token/grant cleanup vardır. Audit başarısı credential değişimiyle aynı transaction'dadır;
kimlik DB'si yokken işlem başarılı sayılmaz. İş servisi denetim sistemi veya harici SIEM kurulmuş değildir.

[İşletim kontrol listesi](identity-operations.md) üretim anahtar rotasyonu/yedekleme gereksinimlerini anlatır.
Gerçek e-posta teslimi, DNS/CDN, üretim TLS/sertifikaları, Hetzner ve temsilî yük testleri bu yerel
kanıtın dışındadır. Google/Apple ve isteğe bağlı MFA sonraki sürümlerdedir.

## Ortak Turnstile

Anonim kayıt, giriş, doğrulama/yeniden gönderim ve parola kurtarma uçları Huzstudio.AspNetCore
0.3.0 ortak filtresini kullanır. `GET /auth/v1/challenge` yalnız enabled/siteKey döner.
İşlem adları: public_register, public_login, public_email_confirm, public_email_resend,
public_password_reset ve public_password_complete. Token `X-Turnstile-Token` başlığındadır.
API doğrudan çağrılsa da kontrol yapılır; UI gizlemek koruma değildir. Token her gönderimde yenilenir.
Development varsayılanı kapalıdır; diğer ortamlarda anahtarlar/hostname listesi olmadan host açılmaz.
Ayrıntı: docs/turnstile.md ve ana repo ADR-0024.

## Auth frontend integration

`huzstudio-auth` consumes the public JSON endpoints through a narrow same-origin Next.js BFF.
It forwards only public HttpOnly cookies and retains CSRF/Turnstile checks; frontend and backend
can run on separate servers. It does not share cookies with admin/account apps or replace OIDC
application integration. `DELETE /auth/v1/sessions/current` accepts cookie authentication plus
CSRF, an `huzstudio.account` bearer with audience `huzstudio.public.profile`, or a Dine bearer with
scope `huzstudio.dine` and audience `huzstudio.dine.api`. It revokes only the caller's current
central session in an audited transaction; cookie calls also clear the central auth cookie. Dine
server-side logout uses its own bearer so the same session is invalidated for Auth, Account and
Dine. Other sessions remain active; repeated calls after logout receive 401.

Set `PublicAuth__FrontendOrigin` to the trusted frontend origin (HTTPS outside Development); the
production Resend configuration should set it to `https://auth.huzstudio.com` so messages use the
designed HTML template and a clickable verification link.
Only an origin with no credentials, path, query or fragment is accepted. Delivery generates
purpose-specific `/verify-email`, `/reset-password` or `/verify-email-change` links; userId/token
are URL-encoded in the fragment, never in the query. Opening a link still does not complete the
action or create a session: the UI requires an explicit POST. Local mailbox messages include the
same optional `ActionUrl`; Resend uses the link in its email body. An unset origin keeps the old
manual userId/token message format for API clients that have no frontend. The daily local
environment sets http://127.0.0.1:3000 as the public frontend and defaults to private Local email. Explicit private
per-state Resend selection is documented in persistent-local-development.md; automated tests retain Local delivery.

## Account arayüzü ve yaşam döngüsü

`account.huzstudio.com` ayrı OIDC code+PKCE istemcisidir; profile/account kapsamlı bearer'ı sadece
kendi sunucusunda saklar. Profil/fotoğraf, e-posta/parola, MFA ve oturum yönetimi bu sınırdan çağrılır.
Cookie çağrıları CSRF istemeye devam eder. MFA ve DELETE sessions/current uygun
`huzstudio.account` bearer çağrısını kabul eder; MFA proof kuralları değişmez. Dine, kendi kapsamlı
bearer'ını yalnızca `DELETE /auth/v1/sessions/current` çağrısında kullanabilir; Dine belirteci diğer
hesap işlemlerine erişim vermez.

- GET `/auth/v1/account`: Frozen, DeletionRequestedAt ve DeletionScheduledAt (JSON camelCase).
- POST `/auth/v1/account/freeze`: `{currentPassword, code?, recoveryCode?}`; etkin MFA için proof.
- POST `/auth/v1/account/deletion`: aynı proof; sunucu saatinden 14 gün sonrasına silme planlar.

Her iki yazma 204 sonrasında tüm oturumları iptal eder. Freeze yalnız başarılı login ile yeniden
açılır. Silme talebi vade öncesi başarılı parola+MFA login ile iptal edilir; başarısız login veya
reset iptal etmez. Vade dolunca login worker çalışmadan da reddedilir. Sınırlı background worker
kimlik kayıtlarını fiziksel siler; fotoğraf için durable cleanup intent'i kalır. Yönetici Disabled
ayrı kalır ve self-service girişle kaldırılamaz. Ayrıntı identity-development.md ve ADR-0030'dadır.

## Dine ürün istemcisi (ADR-0031)

Dine ayrı `huzstudio-dine` istemcisi, `openid huzstudio.dine` scope'u ve
`huzstudio.dine.api` resource audience'ı kullanır. Account/admin credential'ları
Dine yetkisi değildir. Explicit istemci/resource provisioning, her istekte güncel
hesap/oturum introspection kontrolü ve PlatformApi ürün erişim sınırı
[Dine entegrasyon sözleşmesinde](dine-product-access.md) açıklanır. Ürün iş verileri
Identity veya Platform tablolarına taşınmaz.

## Password-first MFA continuation

`POST /auth/v1/sessions` returns HTTP 409 with `{ "code": "two_factor_required" }`
only after valid email/password checks for an eligible MFA-enabled account when neither
factor is provided. It creates no session/cookie and does not count the missing factor as
a failed login. Invalid credentials and invalid supplied factors still return generic 401
and keep the existing lockout policy. The client continues to its two-factor screen, keeps
credentials only in memory, and resubmits credentials with TOTP/recovery proof; only that
validated request may return 204 and create the authenticated session.

## Explicit legacy-account password import

The public identity host supports operator-imported `legacy-supabase-bcrypt-v1:`
hashes only. Correct proof returns `SuccessRehashNeeded`; Identity upgrades to
its current hash inside the normal successful login transaction. Wrong passwords
retain the legacy hash and normal lockout/session/MFA checks apply. No legacy
sessions, reset tokens or auth credentials are accepted as new sessions. bcrypt
cost is bounded to 4–14; new/reset passwords always use the current Identity
hasher and password policy. Login accepts existing nonempty passwords up to 128
characters; creation/reset validation still enforces the current minimum.

## Shared application language (ADR-0047)

GET `/auth/v1/preferences/language` returns `{language: "auto" | "tr" | "en"}` for the current
verified public cookie caller, profile/account bearer, or Dine bearer with its own audience/scope.
PUT with the same shape accepts only account bearer or public cookie + CSRF; unsupported/null
values return 400, anonymous/revoked/wrong-scope callers 401. Responses use no-store. Dine gets
read access only; no profile/account write permission is added. Identity owns this display-only
claim in the existing user claims table; it is not emitted in OAuth tokens. Writes serialize on
the user's row; auto removes the explicit preference. No schema migration or session revocation.

Uygulama dili tercihi `/auth/v1/preferences/language` GET/PUT üzerinden `auto | tr | en | ru`
değerlerini destekler. Rusça tercihi de aynı kullanıcıya özel claim ve account/CSRF
yetki sınırlarını kullanır; migration veya token kapsamı değişikliği gerekmez.
