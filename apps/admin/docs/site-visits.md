# Site ziyaretleri

`/site-visits`, `platform.site-visits.read` izniyle Auth, Account ve ana Dine
uygulamasının son 30 günlük sayfa isteklerini gösterir. Site/IP filtreleri,
25 satırlı cursor sayfalama, yükleniyor/boş/hata/yeniden deneme durumları vardır.
Kumo ortak PageHeading/DataTable/CursorPager kullanılır. Her liste okuması
backend'de audit'e yazılır. BFF yalnız GET `/admin/v1/site-visits` açar;
HMAC ingest browser'a veya genel proxy allowlist'ine eklenmez.

Satırlar IP, UTC'den İstanbul'a çevrilmiş zaman, site, sayfa grubu ve tahmini
cihaz/tarayıcı içerir. IP bir kullanıcı hesabının veya ayrı kişinin kanıtı değildir.
Müşteri menülerinin IP içermeyen analitiği `/dine/visits` altında ayrıdır.

API migration ve üç frontend'de ayrı runtime anahtarları gerekir; dağıtılmamış
özellik için sahte kayıt/başarı gösterilmez. Sözleşme: platform `docs/site-visits.md`,
ana depo ADR-0049. Yeni izin normal yerleşik rollere otomatik atanmaz.

“Ülke (IP tahmini)” sütunu `countryCode` değerini Türkçe ülke adı ve koduyla
gösterir. Eski veya ülke bilgisi olmayan satırlarda “Bilinmiyor” görünür. Veri
ADR-0048 ingress eşlemesinden gelir; VPN/proxy ülkesini gösterebilir.
