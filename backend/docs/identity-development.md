# Kimlik API geliştirme

Bu depo ayrı public/admin Identity/OpenIddict PostgreSQL temellerini içerir. Public host'ta kayıt,
doğrulama, giriş/code+PKCE/refresh, oturum/kurtarma ve merkezi profil API'leri vardır.
Admin host ayrı DB/credential kullanır; public kayıt veya public protokol endpoint'i açılmaz; ayrı admin girişi/rol API'leri vardır.
Frontend, Razor/MVC ekranı, Dine/Stay ve canlı dağıtım yoktur.

Güncel sözleşmeler: [kayıt](public-registration-api.md), [auth/profil](public-auth-api.md),
[R2/WebP](media-storage.md), [işletim sınırları](identity-operations.md), [admin giriş/roller](admin-access-api.md).

## Proje sahipliği

- Huzstudio.Platform.Hosting: üç host'un teknik startup/health/telemetri bileşimi.
- Huzstudio.Platform.Api: iş API iskeleti; kimlik veritabanlarına doğrudan bağlanmaz.
- Huzstudio.Platform.Identity.Hosting: ortak teknik EF/Identity/DB sağlık temeli.
- Huzstudio.Platform.Identity.PublicApi: public hesap/profil/oturum ve protokol, kendi DbContext/migration'ı.
- Huzstudio.Platform.Identity.AdminApi: ayrı hesap/oturum/davet/kurtarma/rol/izin/audit ve kendi migration'ları.
- Huzstudio.Platform.Media: kimlik entity'si içermeyen WebP/R2 teknik modülü.
- Huzstudio.Platform.Identity.Tests: yapılandırma, görsel/taşıyıcı ve gerçek HTTP/PostgreSQL testleri.

Ortak User entity/DbContext, admin/public credential veya kullanıcı tipi kolonu yoktur.
Her csproj kendi src/ kökünü, sorumluluk klasörlerini ve tek tip/dosya kuralını izler.
Public cookie/key ring/issuer/istemcileri admin host'unda kullanılmaz. İki kimlik veritabanı
ayrı container'larla kanıtlanır; bu üretim fiziksel sunucu/topoloji kararı değildir.

## Çalıştırma ve doğrulama

.NET SDK 10.0.402, Python 3.11+, Docker Engine gerekir. SDK/bağımlılık grafiği kilitlidir.

```sh
python3 scripts/verify-feed.py
dotnet restore Huzstudio.Platform.sln --locked-mode
dotnet build Huzstudio.Platform.sln -c Release --no-restore
dotnet format Huzstudio.Platform.sln --verify-no-changes --no-restore
dotnet test Huzstudio.Platform.sln -c Release --no-build --no-restore --filter "TestCategory!=PostgreSQL"
python3 scripts/verify-identity.py
```

İlk test komutu 7 host ve 17 kimlik/bağlantı/taşıyıcı/görsel testini çalıştırır. Script 44 gerçek
PostgreSQL/HTTP testi için üç geçici DB ve loopback süreç açar; yalnızca kendi kaynaklarını temizler.
Doğrulama-bekleyen hesap kısıtı, iki istemci SSO/PKCE, code/refresh replay, reset/parola/e-posta
sonrası iptal, profil sahipliği/CSRF/ETag, WebP ve admin ayrımı sınanır. Başlangıç/DB kesintisi,
migration idempotency ve ayrı DB'ye yedek restore kontrolü de vardır. Gerçek alıcı veya R2'ye gitmez.
R2'nin açık gerçek smoke komutu ayrı verify-r2.py dosyasındadır; CI'da kullanılmaz.

```sh
python3 scripts/verify-identity.py --serve
# Optional first-party account browser fixture (Local email only):
python3 scripts/verify-identity.py --serve --account-client-redirect http://127.0.0.1:3202/auth/callback
```

Kullanıcısız public 127.0.0.1:5081 ve admin :5082 açık kalır. İki first-party public test istemcisi
vardır; mevcut :5080 API'sine dokunulmaz. Health /health/live ve /health/ready; public geliştirme
OpenAPI /openapi/v1.json. Ctrl+C geçici hesap/DB/mailbox/key verilerini siler; kalıcı geliştirme ortamı değildir.
Gerçek R2 verisi geçici DB ile birlikte silinmez; bu modun sınırlamaları media-storage.md içindedir.

## Veri erişimi ve migration

Runtime rolü sadece kendi DB'sine CONNECT, şemasına USAGE, gerekli tablo DML ve sequence izinleri
alır; superuser/schema CREATE/rol oluşturma yoktur. PostgreSQL bunları gerçekten reddeder.
Migration ayrı owner credential ile açık CLI işlemidir; HTTP startup otomatik migration/provision yapmaz.

```sh
DOTNET_ENVIRONMENT=Development dotnet run --project src/Huzstudio.Platform.Identity.PublicApi -c Release --no-build --no-restore --no-launch-profile -- --migrate
```

Identity__MigrationConnectionString ortamdan gelir; CLI argümanı/kaynakta parola yoktur. Migration
modu auth/key/mail taşıyıcı kurulumu yapmaz, ilgili sırları istemez. Public altı, admin üç migration'a sahiptir.
Admin için kendi proje/bağlantısını kullanın. Public user, profile, session ve outbox admin'e kopyalanmaz.

Npgsql max pool 10, connect/command 3/5 saniye; SQL/parametre/driver logu yoktur. Readiness kendi
2 saniye bütçesini kullanır. Production bağlantısı VerifyFull TLS ister. Runtime yerine owner credential
vermeme işletim sorumluluğudur. İki deponun aynı e-postayı bağımsız tutması testlidir; her depoda
NormalizedEmail unique index'i uygulama kontrolünden bağımsız yarış güvenliği sağlar.

Model/migration araçları:

```sh
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/Huzstudio.Platform.Identity.PublicApi --configuration Release
dotnet ef migrations has-pending-model-changes --project src/Huzstudio.Platform.Identity.AdminApi --configuration Release
```

Design-time factory gerçek DB'ye bağlanmaz. Yeni migration'ı proje src/Persistence/Migrations altında
üretin; namespace'te src segmenti bırakmayın. EF Designer partial çıktısını aynı tipin migration
metotlarıyla tek eşleşen dosyada birleştirin; DbContext/Migration attribute'ları ve BuildTargetModel'i
koruyun. Snapshot ayrı dosyadadır. Önceden yayımlanmış migration'ı değiştirmeyin; yeni migration ve
idempotent script inceleyin. Release build ile --configuration Release aynı derlemeyi hedeflemelidir.

OpenIddict uçları JSON-only Problem Details middleware'inden ayrı dalda çalışır. Protokol hataları,
issuer/redirect/PKCE, ingress/kota/zaman ve credential loglamama kendi dalında korunur.
Frontend ve ürün yetkisi oluşturulmaz; merkezi SSO her ürüne erişim hakkı vermez.

Yönetici ilk kurulum ve Postman akışı [admin API](admin-access-api.md) belgesindedir.

PlatformApi organizasyon modülü ayrı DB/migration kullanır; varsayılan yalın host kurulumu DB
istemeden çalışmaya devam eder. Yeni uçlar ve MFA için [entegrasyon v2](admin-integration-v2.md).

## Ayrı account uygulamasının istemcisi

Auth/account OIDC entegrasyonu mevcut code + S256 PKCE protokolünü kullanır. Public API özel
runtime ortamıyla `--register-client huzstudio-account http://127.0.0.1:3002/auth/callback`
komutunu açıkça çalıştırın. Komut mevcut istemciyi değiştirmez; exact redirect kaydı gerekir.
Production için `https://account.huzstudio.com/auth/callback` ayrı deployment veritabanında kayıt
edilir. Bu işlem admin kimliğine veya ürün izinlerine erişim vermez; parola/cookie paylaşımı yoktur.
Sunucu issuer'ı account yapılandırmasındaki issuer ile birebir aynı olmalıdır.

## Hesap yaşam döngüsü

GET `/auth/v1/account` kendi durumunu verir. POST `/auth/v1/account/freeze` ve
`/auth/v1/account/deletion` gövdesi `currentPassword`, isteğe bağlı `code` veya `recoveryCode`
(MFA etkinse zorunlu) içerir. `huzstudio.account` bearer veya public cookie + CSRF gerekir.
Başarı 204; tüm oturumlar/grant'lar iptal edilir. Freeze yönetici `Disabled` alanından bağımsızdır.
Dondurma sonrası başarılı giriş yeniden açar. Silme talebi tam 14 gün sonra vadelidir; yalnız
vadeden önce **başarılı** parola+MFA girişi talebi iptal eder. Başarısız giriş, parola sıfırlama,
sayfa açma ve arka plan isteği iptal etmez. Süre dolunca giriş worker gecikse de reddedilir.

Dakikalık worker, indeksli vade sorgusundan 25 kullanıcıyı FOR UPDATE SKIP LOCKED ile alır.
Giriş ve silme aynı satır kilidini kullanır. Kullanıcı, profil, kimlik token/claim/login kayıtları,
oturumlar, challenge/outbox, mail ve kullanıcıya bağlı audit kayıtları silinir. OpenIddict subject
kayıtları da kaldırılır. Fotoğraf temizleme intent'i aynı transaction'da saklanır; R2 temizleyicisi
nesneyi yeniden denemeli kaldırır. R2 kesintisinde SQL silme geri alınmaz; intent kaybolmaz.
Yedeklerin saklama süresi ve harici ürün verilerinin yaşam döngüsü ayrı sözleşmelerdir; bu worker
harici ürün veritabanlarında silme yapmaz. Erişim iptali public backend'de anlıktır.

MFA yönetimi artık cookie+CSRF yanında `huzstudio.account` bearer kabul eder. Mevcut parola,
TOTP/recovery proof, satır kilidi ve değişiklik sonrası toplu iptal aynen korunur. Account BFF
browser token'ı veya ortak domain cookie'si kullanmaz. GET `/auth/v1/mfa` durum verir;
POST setup/enable/disable/recovery-codes aynı proof sözleşmesini kullanır.

## Dine ürün istemcisi (ADR-0031)

Dine ayrı `huzstudio-dine` istemcisi, `openid huzstudio.dine` scope'u ve
`huzstudio.dine.api` resource audience'ı kullanır. Account/admin credential'ları
Dine yetkisi değildir. Explicit istemci/resource provisioning, her istekte güncel
hesap/oturum introspection kontrolü ve PlatformApi ürün erişim sınırı
[Dine entegrasyon sözleşmesinde](dine-product-access.md) açıklanır. Ürün iş verileri
Identity veya Platform tablolarına taşınmaz.
