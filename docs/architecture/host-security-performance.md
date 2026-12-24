# API host güvenliği ve performansı

Durum: Kabul edildi. Tarih: 23 Ekim 2026. Karar: [ADR-0009](decisions/0009-api-host-protection.md).
Bu sözleşme JSON-only Minimal API host'larının teknik başlangıç profilini tanımlar.
Çalışan platform API, DNS, gateway, TLS veya üretim kapasitesi beyanı değildir.

## Uygulanan ortak profil

Building Blocks içindeki Huzstudio.AspNetCore 0.2.0, eski hata/trace kaydından ayrı opt-in profil sunar.
Platform ortak API'leri ve Dine/Stay gibi ürün API'leri aynı ingress ve kaynak kurallarını kullanabilir.
Host tam allowed-host listesi vermeden başlamaz. Üretimde HTTPS zorunludur; HTTP redirect yerine 400 olur.
Güvenilen proxy listesi boşken forwarded headers kapalıdır; açık IP listesinde tek hop for/proto
kabul edilir, forwarded host kullanılmaz. Çok proxy'li dağıtım ayrı karar ve test gerektirir.
CORS açık origin allowlist, credentials kapalıdır. CORS erişim yetkisi değildir.

| Sınır              | Başlangıç değeri                                             |
| ------------------ | ------------------------------------------------------------ |
| Gövde              | 1 MiB, gerçek okuma da sınırlı                               |
| Eşzamanlı istek    | Instance başına 64, kuyruksuz                                |
| Trafik             | Instance başına 300/dakika, sabit pencere, kuyruksuz         |
| Deadline           | 10 saniye, işbirlikçi iptal, yerel timeout 503               |
| Kestrel            | 128 bağlantı; 16 KiB/64 başlık; 4096 byte request line       |
| Başlık / keepalive | 10 / 30 saniye                                               |
| JSON               | Derinlik 32                                                  |
| Dış HTTP           | Toplam 3 saniye, bağlantı 1 saniye, hedef başına 16 bağlantı |

Sıkıştırılmış istek gövdesi identity dışında reddedilir. No-store varsayılanı, nosniff,
no-referrer ve HTTPS zorunlu profilde 180 günlük HSTS uygulanır. Ham HTTP Info logları bastırılır;
bu tüm logların temizlenmesi anlamına gelmez. Dış HTTP client redirect/cookie/retry açmaz.

Bu sayılar kapasite tahmini değildir; gerçek host/endpoint yüküne göre ölçülerek değiştirilir.
Kota replikalar arasında paylaşılmaz ve kullanıcı bazlı değildir; sabit pencere burst yapabilir.
Timeout token'ı endpoint/DB/dış çağrılar kullanmalıdır; yok sayan işlem zorla durdurulmaz.
Kestrel/edge seviyesinde reddedilen isteklerin JSON/trace sözleşmesini taşıması garanti edilmez.
Streaming ve dosya yükleme ayrı profil gerektirir.

## Host ve dağıtım sorumluluğu

Gerçek host middleware sırasını, TLS sertifikasını, ağ izolasyonunu ve gerçek proxy zincirini doğrular.
Gateway/edge dağıtık kota, DDoS önlemi ve gelen trace örnekleme bütçesini ayrıca belirler.
Proxy dışarıdan gelen forwarded başlıkları güvenli biçimde yeniden üretir. Servisler dışarıya
istenmeden açılmaz; Kestrel ayarları seçilen sunucu/topolojiyle tekrar test edilir.
Dış entegrasyon hedef allowlist, DNS/ağ çıkışı, yanıt boyutu ve iptal token'ını uygular;
standart client tek başına SSRF koruması değildir. Otomatik retry/idempotency henüz yoktur.
Cookie oturumu seçilirse CSRF ve credential politikası ayrıca tasarlanır.

## Sonraki aşamalarda zorunlu kabul koşulları

- Auth öncesi izin matrisi: varsayılan ret, audience/issuer doğrulama, servis tarafı kaynak yetkisi,
  organizasyonlar arası negatif testler ve yetki iptalinin yansıma süresi. Platform operatörü ile
  müşteri yöneticisi ayrı; yönetim için MFA/step-up ve denetim ihtiyacı tasarlanır.
- PostgreSQL aşamasında parametreli sorgu, veri sahipliği/ayrı erişim kimlikleri, bounded pool,
  sorgu/komut iptali, migration/geri dönüş, yedekten geri yükleme kanıtı; gerçek sorgu planına göre
  indeks, cursor sayfalama ve N+1 kontrolleri. ORM/veritabanı topolojisi henüz seçilmiş değildir.
- Telemetri exporter aşamasında kuyruk/bellek/maliyet sınırı, erişim ve saklama/silme politikası;
  exporter kesintisinde istek davranışı sınanır. Audit normal log örneklemesine bırakılmaz.
- Üretim öncesi temsilî veri ve gerçek hosting üzerinde hedef trafik, p95/p99, hata oranı,
  CPU/bellek/bağlantı havuzu ve uzun süreli yük ölçülür; SLO ve kapasite bu kanıtla belirlenir.

Bu maddeler uygulanmış özellikler değildir; auth/DB/dağıtım işlerine geçildiğinde kabul kapılarıdır.
Şimdiki doğrulama 65 .NET davranış testi, bağımsız nupkg tüketimi ve loopback Kestrel smoke kontrolüdür.
Yerel 100 istek/8 concurrency için 1000 ms p95 regresyon bütçesi ve 400 istek/32 concurrency ile
429 doğrulaması üretim yük testi yerine geçmez. CI Linux/macOS üzerinde aynı kontrolleri çalıştırır.

## Kaynaklar

- [Microsoft request timeouts](https://learn.microsoft.com/en-us/aspnet/core/performance/timeouts?view=aspnetcore-10.0)
- [Microsoft rate limiting](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0)
- [Microsoft proxy güveni](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0)
- [OWASP API4 kaynak tüketimi](https://owasp.org/API-Security/editions/2023/en/0xa4-unrestricted-resource-consumption/)

Yönetici MFA kararı [ADR-0012](decisions/0012-identity-realm-separation.md) ile netleşti:
MFA bu aşamada zorunlu değildir. Kimlik/veritabanı ayrımı [kimlik sözleşmesini](identity-access-contract.md) izler.
