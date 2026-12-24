# Genel kullanıcı kaydı ve e-posta doğrulama

Yalnızca backend JSON API. AdminApi bu endpoint'leri sunmaz. Giriş/SSO, kurtarma, oturum ve
profil işlemleri [genel auth sözleşmesindedir](public-auth-api.md); kayıt/doğrulama otomatik login yapmaz.

## İstekler ve yanıtlar

| Yöntem / yol | İstek | Başarı |
| --- | --- | --- |
| POST /auth/v1/registrations | email, password, firstName, lastName; isteğe bağlı profil alanları | 202 boş |
| POST /auth/v1/email-confirmations/resend | email | 202 boş |
| POST /auth/v1/email-confirmations | userId, token, password | 204 boş |

Content-Type application/json. Kayıt örneği:

```json
{
  "email": "test@example.invalid",
  "password": "Uzun-bir-yerel-test-parolasi!",
  "firstName": "Ada",
  "lastName": "Lovelace",
  "birthDate": "1990-12-10",
  "countryId": 298795,
  "phoneNumber": "+905551234567"
}
```

İsim/soyisim zorunlu, 100 karakter; diğer profil alanları null olabilir. Lokasyon kimlikleri
GeoNames ortak kataloğundan seçilir ve ülke → ADM1 → ADM2 hiyerarşisi kayıt öncesi PlatformApi'de
doğrulanır. İsim/kod/serbest lokasyon metni kabul edilmez. Katalog bağlantısı yoksa kayıt 503 ile
başarısız olur ve kullanıcı/outbox oluşturulmaz. Parola 15–128 UTF-16
karakter, yalnız boşluk olamaz; zorunlu karakter sınıfı yok, Identity hasher 210000 iterasyon.
E-posta trim/en çok 254; Native/Identity validator kullanılır. Ayrıntılı profil/telefon/tarih
sınırları auth sözleşmesindedir. Fotoğraf doğrulanıp giriş yapıldıktan sonra ayrı owner-only yüklemedir.

Geçersiz girdi 400 güvenli Problem Details; yanlış Content-Type 415, gövde 413, trafik 429.
Kayıt ve resend, adres zaten mevcut/bilinmeyen/doğrulanmış olsa da genel 202 kullanır. Yanıt
mesaj teslimini garanti etmez. Hesap ID'si, token, parola, kayıt durumu veya Set-Cookie dönmez.
Mutlak zamanlama eşitliği veya sınırsız hesap keşfi koruması iddia edilmez.

Onay gövdesindeki password e-posta sahibinin nihai parolasıdır; kayıtla aynı olabilir. Onay ve
parola değiştirme aynı transaction'dadır. Böylece başkasının e-postasıyla saldırganın oluşturduğu
bekleyen hesabın ilk parolası, adres sahibi onaylayınca geçerli kalmaz. Geçersiz onay parolası
token'ı tüketmez. Bu akış şifre kurtarma endpoint'i değildir ve normal oturum oluşturmaz.

Geçersiz/eskimiş/kullanılmış token 400; GET onayı tamamlamaz. userId opaktır, mesajdan alınır.
Doğrulanmamış veya devre dışı hesap normal giriş, profil veya ürün yetkisi edinemez.

## Tutarlılık ve teslim

DataProtectorTokenProvider public uygulama/amaç ayrımı kullanır. Onay ömrü 1 saat; hash/expiry
DB'de, doğrulama/resend satır kilitli ve tek kullanımlıdır. Resend 60 saniye cooldown uygular;
yeni token eskisini iptal eder. Identity kriptografik doğrulaması ayrıca gerekir; hash tek başına yetki değildir.

Kayıt/profil/outbox atomiktir. Outbox payload'ı Data Protection ile korunur; açık parola/token SQL
kolonuna yazılmaz. Worker SKIP LOCKED en çok 10 kayıt, sınırlı backoff ve idempotent delivery ID
kullanır. Eski/iptal edilmiş pending mesajlar gönderilmeden atılır. Exactly-once e-posta garantisi yoktur.
Resend seçeneği sabit HTTPS hedefi ve outbox ID ile Idempotency-Key kullanır; gerçek alıcı testi yapılmadı.

## Yerel kullanım

```sh
python3 scripts/verify-identity.py --serve
```

Docker ve Release build gerekir. Public 127.0.0.1:5081, admin :5082. Script özel mailbox yolunu
gösterir; token console/HTTP/loga basılmaz. Özel JSON mesajı Email/UserId/Token/ExpiresAt/Purpose
içerir. Token'ı yalnızca onay POST gövdesine aktarın; log/issue/Git/shell history'ye yapıştırmayın.
Klasörler 0700, mesajlar 0600; en çok 100 mesaj ve expiry cleanup vardır. Dolu mailbox outbox'ı
pending tutar. Ctrl+C geçici hesap/DB/key/mailbox verilerini siler; kalıcı ortam değildir.

Varsayılan Local taşıyıcı yalnızca Development'da; gerçek gönderim yapmaz. --serve --resend ve
ortamdaki Resend ayarları açıkça gerçek gönderimi etkinleştirir. Production/Staging için Resend,
korunan kalıcı key ring ve geçerli ayrı sertifikalar gerekir; [işletim belgesine](identity-operations.md) bakın.
Development XML/PFX anahtarları private izinle korunur, disk üzerinde ayrıca şifrelenmez.
[Microsoft key storage uyarısı](https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-storage-providers?view=aspnetcore-10.0).

Yeni isim alanları, dış/üretim tüketicisi olmayan v1 geliştirme sözleşmesine proje sahibinin açık
talebiyle eklendi. Yayımlanmış API'ye yeni zorunlu alan eklemek major gerektirir; ADR-0017 bu istisnayı kaydeder.

## Auth email design

With a configured public frontend origin, Resend confirmation, password-reset and email-change messages include the shared embedded
`src/Delivery/Templates/AuthAction.html` template plus the existing plain-text fallback.
`docs/design/email-verification.svg` is the supplied visual reference. The template uses live text,
a responsive 600px container, a 471×44px orange CTA at desktop width, inline email-safe styling and
an Outlook VML button. It uses Inter when available and native/system fallbacks otherwise; no
remote font, tracking pixel, JavaScript or screenshot image is required. The action URL
is generated from trusted configuration and HTML-encoded for both button variants. Changing
the template does not change token lifetime, single use, confirmation POST or session behavior.

All three public auth email types use this one HTML layout. `PublicAuthEmailCatalog` supplies
the subject, title, description, CTA label and footer for each purpose; `AuthEmailTemplate`
encodes every field and inserts the trusted purpose-specific action link. Resending verification
uses the same confirmation template. Adding a new public auth mail requires an explicit catalog
entry and trusted link mapping; unknown purposes are rejected.
