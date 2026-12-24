# Yerel geliştirme

.NET SDK **10.0.402**, Python 3.11+, Git ve container kontrolleri için Docker Engine/Compose gerekir.
Temiz klon yeterlidir; kardeş kaynak deposu, NuGet token'ı veya registry hesabı gerekmez.

## Günlük kalıcı geliştirme

`python3 scripts/dev.py up` üç API, kalıcı PostgreSQL/anahtarlar ve ayrı admin panelini
başlatır. Panel5304 üzerindedir. [Komutlar, bootstrap ve güvenli sıfırlama](persistent-local-development.md).
Geçici doğrulama scriptlerini günlük veritabanınız gibi kullanmayın.

## Çalıştırma

```sh
python3 scripts/verify-feed.py
dotnet restore Huzstudio.Platform.sln --locked-mode
DOTNET_ENVIRONMENT=Development dotnet run --project src/Huzstudio.Platform.Api --no-launch-profile
```

Adres http://localhost:5080. GET /health/live sürecin yanıt verebildiğini; GET /health/ready
başlangıcın tamamlandığını ve kapanışın başlamadığını gösterir. Hazır olmayan süreç 503 döner.
Yanıt yalnızca sabit status alanıdır; başka servislerin/veritabanının sağlıklı olduğunu iddia etmez.
HEAD desteklenir; diğer yöntemler 405'tir. Başka endpoint henüz yoktur; root 404 döner.

HTTP istisnası yalnızca açık Development/Testing ortamında mümkündür. Production profili HTTPS
zorunluluğunu korur; mevcut Docker Compose yerel geliştirme içindir ve canlı dağıtım tanımı değildir.
Platform ve ApiProtection bölümleri startup'ta doğrulanır. Ortam ayarları çift alt çizgiyle değiştirilebilir;
örneğin ApiProtection__RequestsPerMinute. Geçersiz zorunlu ayar başlangıcı durdurur.
AllowedHosts localhost/127.0.0.1, proxy ve CORS listeleri boştur. Wildcard güveni eklenmez.

## Docker

```sh
docker compose up --build --wait
curl http://127.0.0.1:5080/health/ready
docker compose down
```

Port yalnızca 127.0.0.1:5080 üzerinden yayınlanır; bu port başka uygulama tarafından kullanılıyorsa
önce port çakışmasını çözün. İmaj digest ile sabitlenir, root olmayan kullanıcıyla çalışır.
Compose read-only dosya sistemi, küçük /tmp, CPU/bellek/pid sınırları, capability drop ve
no-new-privileges kullanır. Kapanış için host bütçesi 10 saniye, Compose bütçesi 15 saniyedir.
İmaj HEALTHCHECK, uygulamanın sabit loopback --health-probe modunu kullanır; curl kurulmaz.

## Kontroller

```sh
python3 scripts/verify-feed.py
dotnet restore Huzstudio.Platform.sln --locked-mode
dotnet build Huzstudio.Platform.sln -c Release --no-restore
dotnet format Huzstudio.Platform.sln --verify-no-changes --no-restore
dotnet test Huzstudio.Platform.sln -c Release --no-build --no-restore --filter "TestCategory!=PostgreSQL"
python3 scripts/verify-local.py
python3 scripts/scan-secrets.py
python3 scripts/verify-docker.py
python3 scripts/verify-identity.py
```

verify-local yalnızca kendi geçici loopback sürecini açar/kapatır. verify-docker rastgele Compose
proje adıyla kendi container/ağını temizler; doğrulama için geçici boş bir host portu seçer.
Testler startup/readiness/shutdown, host ve güvenli hata/trace, iptal, telemetri ve sağlık/kota
izolasyonunu sınar. Sağlık dalı da ingress/HTTPS korumasından geçer; ayrı 2 eşzamanlı probe,
kuyruksuz giriş ve 2 saniyelik işbirlikçi süre bütçesi kullanır. İş kotasından muafiyet yalnızca
/health/live ve /health/ready path'leri içindir. Sağlık dalı 503 yanıtları operasyon sözleşmesidir.

## Paket tüketimi

vendor/nuget yalnızca iki Huzstudio nupkg içerir; vendor/manifest.json sürüm/dosya, kaynak commit'i
ve SHA-512 özetlerini kaydeder. Hash kontrolü ve NuGet contentHash lock'ları CI'da zorunludur.
Huzstudio.* sadece bu feed'den; dış bağımlılıklar NuGet.org'dan gelir. NuGet audit low dahil açıkları
ve audit kaynağı hatalarını build hatası kabul eder. Paket kaynak kodu kopyalanmaz.
Bu sınırlı binary feed kalıcı registry kurulurken veya ilk üretim yayını öncesinde kaldırılacak/
yeniden değerlendirilecek; genel artifact arşivi veya imzalı yayın zinciri değildir.
Kaynak: [Building Blocks kaynak kodu](../../building-blocks/README.md)
Paketler kaynak depoda dotnet pack -c Release --no-restore ile üretildi, checksum manifestine işlendi.
Paket güncellemesi yeni sürüm, manifest, lock ve tüm kontrollerle tek incelemede yapılır.
Kalıcı registry veya otomatik yayın henüz yoktur.

## Telemetri ve sınırlar

Ortak paket servis adı/sürüm/ortam kaynak kimliğini ve host.started/host.stopping işlemlerini üretir.
Bunlar lifecycle bildirimlerinin işlendiğini gösterir; tüm startup/shutdown süresini ölçmez.
Yapılandırılmış JSON console lifecycle logları sabit olay adları kullanır. Health polling Info logu yoktur.
Exporter, merkezi saklama, dashboard ve metrik endpoint'i yoktur. Test MeterListener kullanır.
Gizlilik filtresi tüm üçüncü taraf logger'ları otomatik temizlemez; body/query/credential loglamayın.

Identity/OpenIddict ve ayrı PostgreSQL depolarına genel kullanıcı kayıt/giriş/token/SSO, oturum/kurtarma ve merkezi profil API'leri eklendi.
Ayrıntılar [kimlik API geliştirme](identity-development.md) belgesindedir.
Dine, frontend, gateway yönlendirmesi ve Hetzner dağıtımı eklenmemiştir.
Canlıya çıkmadan TLS/proxy topolojisi, auth/izolasyon, sırlar ve gerçek yük/SLO ayrıca tasarlanır.
CI Linux/macOS host kontrollerini, Linux container kontrolünü ve secret taramasını çalıştırır.
GitHub Free özel depoda branch protection yoktur; başarılı CI bir çalışma kuralıdır.

Resmi Docker/health dayanağı: [Microsoft health checks](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0),
[Microsoft non-root containers](https://github.com/dotnet/docs/blob/main/docs/core/docker/introduction.md).

## Yerel operasyon paneli

```sh
docker compose -f ops/observability/compose.yml -p huzstudio-telemetry-local up --detach
python3 scripts/verify-operations.py
```

Grafana http://localhost:3030/d/huzstudio-overview üzerinde; OTLP loopback4318. Uygulamalarda
Operations__TelemetryEnabled=true ve Operations__OtlpEndpoint=http://127.0.0.1:4318 ile açılır.
Bu dev/test all-in-one topology production değildir. Kapatma `docker compose -f
ops/observability/compose.yml -p huzstudio-telemetry-local down`; `--volumes` telemetriyi siler.

## Lokasyon kataloğu

Dünya verisi startup/test sırasında indirilmez. [GeoNames snapshot hazırlama ve açık içe aktarım](locations-api.md)
komutları kalıcı platform veritabanına yükler. Geçici testler yalnız sentetik izole snapshot kullanır.
