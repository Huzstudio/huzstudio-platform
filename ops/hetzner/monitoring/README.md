# Hetzner canlı operasyon izleme

Karar: [ADR-0037](../../../docs/architecture/decisions/0037-hetzner-monitoring.md).
Bu dizin backend hostundaki `/opt/huzstudio/monitoring` yapılandırmasının kaynağıdır.
Yerel LGTM all-in-one imajı kullanılmaz. İmajlar resmi projelerin sürümlerine ve
indirilen manifest digest'lerine pinlidir; `latest` kullanılmaz.

## Yerleşim ve erişim

| Servis         | Veri / sınır                                | Ağ                                                 |
| -------------- | ------------------------------------------- | -------------------------------------------------- |
| Grafana        | Kalıcı SQLite/provisioned kaynaklar; 384 MB | Servis ağı HTTPS 3000; host yalnız 127.0.0.1:13030 |
| Prometheus     | 7 gün ve 2 GB retention; 512 MB             | Yalnız internal veri ağı                           |
| Loki           | 72 saat retention; 384 MB                   | Yalnız internal veri ağı                           |
| OTel Collector | Bounded batch/queue; 128 MB                 | Servis ağı TLS 4318; host portu yok                |

API'ler `https://otlp.monitoring.huzstudio.internal:4318` adresine mevcut özel CA
ile doğrulanmış OTLP HTTP gönderir. Collector metrikleri Prometheus OTLP alıcısına,
logları Loki native OTLP alıcısına iletir. Tracing UI bu göreve dahil değildir.
Loki structured metadata açıktır. Ham istek, cookie, e-posta, kullanıcı kimliği,
SQL veya gerçek URL/query toplamak için bir agent/socket mount edilmez. Mevcut
uygulama telemetry'si yalnız güvenli route şablonlarını ve süreç/DB ölçümlerini verir.

Prometheus'un promote ettiği `service.name`/`service.instance.id` etiketleri,
panelin `service_name`/`service_instance_id` sorgularına karşılık gelir.
Runtime `Platform__ServiceName` değerleri tam olarak `huzstudio-platform-api`,
`huzstudio-identity-public`, `huzstudio-identity-admin` olmalıdır; eski kısa
`huzstudio-platform/public/admin` adları panel sorgularıyla eşleşmez.

AdminApi üç özel HTTPS sağlık hedefine ve Grafana'ya bağlanır. Grafana token'ı
Viewer service account'a aittir; tarayıcıya verilmez. Grafana anonim erişimi,
kayıt, analitik ve otomatik plugin indirmesi kapalıdır. Grafana/collector leaf
sertifikaları özel CA ile 397 günlüktür; public ACME bunları yenilemez.

## Kurulum / yapılandırma

Sırlar Git dışındadır:

- `/etc/huzstudio/monitoring/{grafana-tls,collector-tls}`: ayrı sahiplik/0700, private key 0600.
- `grafana-admin-password`: Grafana UID472 tarafından okunabilen 0600 bootstrap credential.
- `grafana-read-token`: root:0600, yalnız AdminApi runtime env'e eklenir.
- `runtime-backup-*`: değişiklik öncesi runtime dosyaları; root:0700 dizin, dosyalar 0600.

`prepare.py` mevcut özel CA ile yeni leaf/credential üretir, var olan dosyaları
silmez veya yeniden üretmez. Top-level monitoring dizini root:0700'dür.
Static config dosyaları root sahipliğinde, container'a read-only mount edilir.

```sh
sudo python3 /opt/huzstudio/monitoring/prepare.py
sudo docker compose -f /opt/huzstudio/monitoring/compose.yaml config -q
sudo docker compose -f /opt/huzstudio/monitoring/compose.yaml run --rm --no-deps \
  --entrypoint /bin/promtool prometheus check config /etc/prometheus/prometheus.yaml
sudo docker compose -f /opt/huzstudio/monitoring/compose.yaml run --rm --no-deps \
  loki -config.file=/etc/loki/config.yaml -verify-config=true
sudo docker compose -f /opt/huzstudio/monitoring/compose.yaml run --rm --no-deps \
  collector validate --config=/etc/otelcol/config.yaml
sudo docker compose -f /opt/huzstudio/monitoring/compose.yaml up -d
sudo python3 /opt/huzstudio/monitoring/configure.py
sudo python3 /opt/huzstudio/monitoring/verify.py
```

`configure.py` Grafana'nın hazır olmasını bekler, Viewer service account/token'ı
bir kez oluşturur. Backend deploy helper ile aynı kilidi kullanarak runtime
ayarlarını ekler; diğer env değerlerini korur. Her API'yi sırayla recreate eder
ve CA/hostname doğrulanmış readiness bekler; hata durumunda ilgili servisin
önceki env dosyasını geri koyar. Oturum/keyring/DB verisini değiştirmez.
Ayarlar env dosyasında kaldığından sonraki GitHub deploy'ları da bunları kullanır.
Resolved Compose config, env dosyası veya token terminal/CI çıktısına basılmamalıdır.

Kontrollü restart kabulü, yalnız bakım sırasında açıkça çalıştırılır:

```sh
sudo python3 /opt/huzstudio/monitoring/check-restart.py
```

Bu komut dört izleme servisini yeniden başlatır; iş API'lerini veya DB'yi
başlatmaz/durdurmaz. Önceden var olan bir Prometheus ve Loki örneğinin restart
sonrasında aynı timestamp/değerle korunduğunu ve mevcut Viewer token'ının
çalıştığını doğrular. İzleme sorguları kısa süre erişilemeyebilir.

## Kabul ve bakım

`verify.py`, güvenli gerçek katalog/challenge GET'leri üretir; kullanıcı hesabı veya
mail/ödeme oluşturmaz. Üç API'nin HTTPS readiness'ini, gerçek HTTP histogram/sayıcı,
CPU/bellek, kendi DB ölçümleri, Loki loglarının varlığını ve 21 değerlendirilen
kuralı kontrol eder. Log içerikleri/kimlik bilgileri yerine yalnız sayıları yazdırır.
Viewer ile service-account yönetiminin 403 döndürdüğünü de sınar.

21 kural `huzstudio-platform` grubunda 30 saniyede bir çalışır. Kaynak,
platform deposundaki ADR-0022 `ops/observability/alerts.yml` dosyasıdır; dağıtım
kopyası bu dizinde sürümlenir. Kural güncellemesinde iki tanımın eşleşmesini
kontrol edin ve `promtool check rules`/config kontrolü sonrasında Prometheus'u
yeniden başlatın. E-posta/SMS/Slack bildirimi yoktur. Aktif uyarı yoksa geçmiş
boş olabilir; sahte firing verisi oluşturulmaz. Geçmiş yalnız kurulumdan sonraki
retention kapsamındaki gerçek örnekleri içerir.

Container'larda `restart: unless-stopped`, non-root UID, dropped capabilities,
read-only root filesystem ve bellek/CPU/pid/log limitleri vardır. Volume'ler
restart/recreate sırasında kalır. `down --volumes` kullanmayın. Retention bir
anlık disk kotası değildir; disk alanını ayrıca takip edin. Prometheus WAL/head
ve Loki index/compactor geçici alanı disk bütçesine dahildir.

Başlangıç verileri geriye dönük üretilemez. CPU uygulama sürecinin atanmış CPU
kapasitesine göre oranıdır; fiziksel host toplamı değildir. DB ölçümleri kendi
runtime DB'sine aittir. Prometheus rate/deriv için ilk örneklerin birikmesi gerekir.
Grafana bootstrap credential ve Viewer token rotasyonunda önce yeni token'ı
oluşturup AdminApi env'ini güncelleyin; başarılı sorgu sonrası eskisini iptal edin.
Özel sertifikaları süre dolmadan yenileyin; CA/private dosyalarını loglamayın.

Prometheus/Loki operasyon geçmişi tek host/volume üzerindedir; HA veya sunucu
dışı yedek değildir. İş uygulamalarının DB/keyring yedek kabulü bu görevle
sağlanmış sayılmaz. Sunucu kaynakları büyüdüğünde ayrı izleme hostu değerlendirilebilir.

Resmi dayanaklar: [Collector yapılandırması](https://opentelemetry.io/docs/collector/configuration/),
[Loki native OTLP](https://grafana.com/docs/loki/latest/send-data/otel/),
[Prometheus OTLP](https://prometheus.io/docs/guides/opentelemetry/).
