# Uygulama ziyaret kaydı (ADR-0049)

Sunucu proxy adaptörü yalnız bu uygulamanın kesin üretim hostname'inde HTML GET
ve prefetch olmayan RSC gezinme isteklerini kaydeder. API/static/callback istekleri,
menü domainleri, preview host'ları ve health probe'lar hariçtir. IP yalnız güvenilir
Nginx'in `$remote_addr` ile yeniden yazdığı `X-Real-IP` başlığından alınır; doğrudan
Next.js portu internete açılmamalıdır. Forwarded zinciri kullanılmaz.

Runtime: `SITE_VISITS_SIGNING_KEY` (siteye özel base64, en az 32 byte),
`SITE_VISITS_INGEST_URL=https://api.huzstudio.com/admin/v1/site-visits/ingest`,
`SITE_VISITS_TRUST_PROXY=1`. Ayar yoksa toplama kapalıdır. Anahtar browser'a,
NEXT_PUBLIC değişkenlerine veya build argümanına verilmez. Ayrı AdminApi
`SiteVisits__Keys__<site>` anahtarıyla eşleşir. HMAC gövdeyi/zamanı bağlar.

IP, UTC zamanı, site, ilk statik sayfa grubu ve sınıflandırma için sınırlı user-agent
arka planda 1.5 saniye bütçesiyle gönderilir. Query, fragment, cookie, hesap kimliği,
form içeriği veya token gönderilmez. Tam user-agent backend'de saklanmaz.
Aktarım hatası gezinmeyi/girişi durdurmaz; kayıplar mümkündür. Her kayıt sayfa
isteğidir, doğrulanmış giriş veya tekil kişi değildir. AdminApi 30 gün saklar,
admin'de ayrı izinle gösterir ve okumayı audit'e yazar. Menü analitiği değişmez.

`site-visits` testleri imzayı, IP sahteciliği sınırını, host/path/prefetch
istisnalarını ve veri minimizasyonunu doğrular. Uygulama gizlilik metnindeki
IP toplama/saklama açıklaması işletim sahibinin sorumluluğundadır.

İmzalı olaydaki `countryCode`, aynı güvenilir ingress'in üzerine yazdığı
`CF-IPCountry` başlığından alınır. İki harf uppercase kod dışında, XX/ZZ veya
eksik başlıkta `null` gönderilir. Tarayıcı dili ülke yerine kullanılmaz; IP
üçüncü tarafa gönderilmez. Ülke IP tahminidir ve VPN/proxy ülkesini gösterebilir.
