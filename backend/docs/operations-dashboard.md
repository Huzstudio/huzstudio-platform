# Merkezi operasyon izleme

ADR-0022 uygulanır. Bu yerel geliştirme altyapısıdır; production LGTM topolojisi değildir.
AdminApi/BFF üzerinden platform.operations.read gerekir. Grafana credential frontend'e verilmez.
Mevcut logs/requests/duration uçları korunur. Ek GET /admin/v1/operations/{kind}:

| kind | Yanıt / kapsam |
| --- | --- |
| health | Üç servis için service/liveness/readiness/checkedAt dizisi |
| metrics | Prometheus matrix; view=traffic/resources/database |
| endpoints | Son5dk p95'e göre top10 route/method, Prometheus vector |
| alerts | items: yalnız Huzstudio grubunun seçili servis kuralları ve durumları |
| alert-history | ALERTS firing örnekleri, Prometheus matrix |
| logs | Loki streams, seçili aralığın en yeni100 kaydı |

service yalnız huzstudio-platform-api/huzstudio-identity-public/huzstudio-identity-admin.
window:15m(default),1h,6h,24h. Grafikte yaklaşık120 örnek. level:all/info/warning/error.
search en fazla100 kontrol karaktersiz literal metin; yalnız log araması. Bilinmeyen/tekrarlı
query parametreleri400; eksik Grafana503; izinsiz403. Serbest sorgu, URL ve mutlak zaman kabul edilmez.
Yanıt256KiB, upstream3sn; health alt istekleri400ms/redirect kapalı. BFF mevcut6sn bütçesini korur.
Okumalar PII'siz audit edilir; filtreler ve log mesajları audit'e yazılmaz.

## Kaynaklar ve DB

Operations__TelemetryEnabled=true ve Operations__OtlpEndpoint açıkça verilirse süreç worker'ı
CPU/working-set/örnek zamanı/readiness ölçer. CPU atanmış işlemci kapasitesine göre0..1;
sunucu toplamı değildir. Örnek10sn,OTLP5sn. İlk CPU örneği NaN olabilir.

DB sahibi host kendi DbContext/runtime connection'ını kullanır. Her15sn tek bounded sorgu:
pg_database_size(current_database()) ve yalnız kendi pg_stat_database satırındaki numbackends,
xact_commit,xact_rollback,deadlocks,blks_hit,blks_read.2sn command/3sn toplam deadline.
Bağlantı scope sonunda havuza döner; superuser/pg_monitor/owner yetkisi eklenmez. Query metni,
SQL parametreleri, tablo/DB adı,parola ve satır verisi ihraç edilmez. Başarısız örnek unavailable=0
ve diğer değerlerNaN olur. İstatistik hızları5dk deriv/clamp_min kullanır; reset sonrası yaklaşık
sonuçtur. Cache oranı paydası0 iseNaN kalır. DB devre dışı modda ölçüm yoktur.

## Sağlık hedefleri

Admin ortamında Operations__Services__huzstudio-platform-api,
Operations__Services__huzstudio-identity-public, Operations__Services__huzstudio-identity-admin
HTTPS origin'leri verilir. Development'da yalnız loopbackHTTP kullanılabilir. Path/query/userinfo
ve bilinmeyen servis reddedilir. Operator yapılandırmasıdır; dış Host/URL'den üretilmez.
Eksik hedef unconfigured; HTTP başarısız unhealthy; bağlantı/zaman aşımı unreachable.

## Uyarılar

ops/observability/prometheus.yml ve alerts.yml mevcut LGTM imajına read-only mount edilir.
Promtool check rules ile21 kural doğrulanır. Değerlendirme30sn; kurallar servis etiketine bağlıdır.
Eşikler: readiness0(1dk),telemetri yok>2dk(1dk),5xx>%5(2dk),p95>1sn(2dk),CPU>%80(2dk),
RAM>1GiB(5dk),DB örneği erişilemiyor(1dk). Bu başlangıç eşikleri temsilî yükle yeniden ayarlanmalıdır.
Eşik değişikliği Git'te incelenir; Prometheus reload/restart gerekir. Geçmiş ALERTS örnekleridir;
olay teslim sistemi değildir. E-posta/SMS/Slack gönderen veya alarm susturan bir işlem eklenmedi.
Yeni bildirim kanalı operatör tarafından açıkça seçilmelidir.

## Yerelde doğrulama

```sh
docker compose -f ops/observability/compose.yml -p huzstudio-telemetry-local up -d
python3 scripts/verify-operations.py
Operations__TelemetryEnabled=true Operations__OtlpEndpoint=http://127.0.0.1:4318 Operations__GrafanaOrigin=http://127.0.0.1:3030 python3 scripts/verify-identity.py --post-check npm --prefix /absolute/path/to/huzstudio-admin run test:e2e
```

Standart CI telemetry smoke process/log/rules kontrolünü çalıştırır. Açık collector entegrasyonu
üç düşük yetkili DB'nin gerçek ölçümlerini ve tüm panel sekmelerini ek olarak doğrular.
Gerçek R2/Resend gönderimi yapılmaz. Compose volume silinmedikçe yerel telemetri korunur.
