# Uygulama ziyaretleri (ADR-0049)

AdminApi kendi `SiteVisits` tablosuna Auth/Account/ana Dine uygulama sayfa
isteklerini kaydeder. Müşteri menüleri ve kullanıcı kimliği eşleştirmesi kapsam dışıdır.
IP, site, ilk route grubu, UTC zamanı ve sınıflandırılmış browser/device tutulur;
query, cookie, token ve tam user-agent tutulmaz. 30 gün görünürlük, dakikada 5000
satır retention temizliği vardır. Aktif yedeklerin ayrı saklama süresi geçerlidir.

POST `/admin/v1/site-visits/ingest`: en fazla 2048 byte Content-Length'li JSON:
`id` (UUID), `site` (`auth|account|dine`), `ipAddress` (IPv4/IPv6), `route` (tek
statik grup, ör. `/signin`), `userAgent` (en fazla 512, sınıflandırıldıktan sonra atılır).
`X-Visit-Time` Unix saniyesi, `X-Visit-Signature` hex HMAC-SHA256:
`huzstudio-site-visit.v1\n{time}\n{uppercase SHA256(body) hex}`.
Site başına bağımsız `SiteVisits__Keys__auth|account|dine` base64 random anahtar
(en az 32 byte), 60 saniye pencere, UUID primary key ile idempotent tekrar.
Cookie/admin izni ingest yetkisi değildir; yanlış imza 401, geçersiz girdi 400.
Uç normal host kota/timeout korumasına tabidir; kimlik veya DB anahtarı vermez.

GET `/admin/v1/site-visits?site=auth&ip=192.0.2.1&cursor=...` ayrı
`platform.site-visits.read` izni gerektirir. 25 satır ve `nextCursor`, en yeni önce;
filtre ve aktöre bağlı 15 dakika cursor. IP normalize edilir, IPv4-mapped IPv6
IPv4'e çevrilir. IPv4/IPv6 tam eşleşmesi desteklenir. Son 30 gün dışında kayıt
worker gecikse de dönmez. Her okuma `site_visits_read` audit'i oluşturur (IP içermez).
Capability: `platform.site_visits`; frontend: admin `/site-visits`.

Yeni migration `AddSiteVisits` AdminApi'nin açık `--migrate` komutuyla runtime
başlamadan önce uygulanır. Normal owner default grant'ları yeni tabloya runtime
DML erişimini sağlar. Startup otomatik migration yapmaz.

Ana depoda `ops/hetzner/configure-site-visits.py --apply` root-only runtime
dosyalarını ayrı site anahtarlarıyla hazırlar; sır yazdırmaz, mevcut farklı
anahtarları döndürmez, deployment/restart/migration yapmaz. Nginx `X-Real-IP`
üzerine `$remote_addr` yazmalı, doğrudan uygulama portları dışarıya kapalı olmalıdır.
Frontend runtime ayarları: `SITE_VISITS_SIGNING_KEY`, `SITE_VISITS_INGEST_URL`
(`https://api.huzstudio.com/admin/v1/site-visits/ingest`), `SITE_VISITS_TRUST_PROXY=1`.
Eksik ayarlarda frontend kayıt göndermez. Aktarım arızası gezinmeyi engellemez;
bu trafik kaydı giriş başarısı veya tekil kişi sayacı değildir.

Doğrulama: `SiteVisitTests`, geçici PostgreSQL üzerinde `SiteVisitAccessTests`
(`python3 scripts/verify-identity.py`) ve üç frontend'in `site-visits` testleri.

## IP ülke bilgisi

İsteğe bağlı `countryCode` alanı Nginx'in ADR-0048 yerel IP eşlemesinden yeniden
yazdığı `CF-IPCountry` başlığından gelir. İki harfli kod uppercase normalize
edilir; XX/ZZ, eksik veya bozuk değer `null` olur. Kod imzalı gövdenin parçasıdır;
tarayıcı dili veya hesap profili ülke yerine kullanılmaz. Üçüncü tarafa ziyaretçi
IP sorgusu gönderilmez. `AddSiteVisitCountry` nullable sütun ekler; eski kayıtlar
ve eski frontend olayları `null` kalır. Saklama/izin/audit sınırları değişmez.
Ülke IP tahminidir; VPN/proxy ülkesini gösterebilir.
