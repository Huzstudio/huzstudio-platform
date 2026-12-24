# İlk platform API host tasarımı

Durum: Kabul edildi ve yerel host uygulandı. Canlı dağıtım yoktur.
Karar kaydı: [ADR-0010](decisions/0010-local-platform-api-foundation.md).

## Kapsam

Bağımsız huzstudio-platform deposunda, yerelde çalışan ilk ortak .NET API host'u hazırlanacak.
Başlangıç yapılandırması, mevcut HTTP koruma profili, işlem gözlemlenebilirliği,
liveness/readiness ve Docker desteği bu aşamanın kapsamıdır.
Dine ile ilgili hiçbir geliştirme, entegrasyon veya taşıma yapılmayacak.
Auth, PostgreSQL, frontend, iş endpoint'leri ve canlı dağıtım eklenmeyecek.
Gelecekteki sunucu tercihi Hetzner'dir; bugün sunucu, DNS veya canlı ortam bulunmuyor.
Hetzner API'si, Terraform, Kubernetes ve sağlayıcıya özel entegrasyon bu aşamada kurulmayacak.

## Proje yerleşimi

Aşağıdaki ağaç uygulanan temel yerleşimi gösterir; sorumluluk klasörleri yalnızca dosya içerdiklerinde açılır.

```text
huzstudio-platform/
├── AGENTS.md
├── README.md
├── Huzstudio.Platform.sln
├── global.json
├── Directory.Build.props
├── Directory.Build.targets
├── Directory.Packages.props
├── NuGet.Config
├── .editorconfig
├── .gitignore
├── .dockerignore
├── Dockerfile
├── compose.yaml
├── docs/
│   ├── codex.md
│   └── local-development.md
├── scripts/
│   └── verify-local.py
├── .github/workflows/ci.yml
├── src/
│   └── Huzstudio.Platform.Api/
│       ├── Huzstudio.Platform.Api.csproj
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── packages.lock.json
│       └── src/
│           ├── Bootstrap/Program.cs
│           ├── Configuration/
│           ├── Extensions/
│           ├── Health/
│           └── Telemetry/
└── tests/
    └── Huzstudio.Platform.Api.Tests/
        ├── Huzstudio.Platform.Api.Tests.csproj
        ├── packages.lock.json
        └── src/
            ├── Tests/
            ├── Fixtures/
            └── Models/
```

Klasörler gerçek sorumluluk ve dosya oluştuğunda açılır; boş katman oluşturulmaz.
Her C# dosyasında tek adlandırılmış tip bulunur. Kaynaklar her csproj'nin kendi src/ kökü altındadır;
bin/obj ile aynı düzeyde .cs dosyası bulunmaz. Program.cs yalnızca başlangıç bileşimini kurar.
Testler host projesine referans verebilir. Host, ortak paketleri sürümlü PackageReference ile kullanır;
depolar arası ProjectReference ve kaynak kod kopyalama yapılmaz.

İlk aşamada ayrı gateway süreci veya reverse proxy kütüphanesi eklenmez.
Huzstudio.Platform.Api ortak platform host'udur; ürün endpoint'lerini üstlenmez.
İleride servisler oluştuğunda gateway yönlendirmesi/topolojisi ayrı kararla eklenecek.
Domain/Application/Infrastructure projeleri ilk somut iş akışının bağımlılık ihtiyacına göre açılır.

## Yerel çalışma ve yapılandırma

SDK mevcut 10.0.402 seçimiyle sabitlenir; ortak repo ile aynı locked restore, audit,
nullable ve warnings-as-errors politikaları izlenir.
Adresler, koruma seçenekleri ve servis kimliği isimlendirilmiş/doğrulanan yapılandırmadan gelir.
Eksik veya geçersiz zorunlu ayar başlangıcı durdurur; hata mesajında yapılandırma değeri ifşa edilmez.
Yerel varsayılan bağlantı localhost:5080; Docker port yayını 127.0.0.1:5080 ile sınırlıdır.
HTTP yalnızca açık Development profiliyle kullanılabilir. Production HTTPS şartı korunur.
Docker içinde dinleme container ağına uygun olabilir; dış port yalnızca host loopback'e yayınlanır.
Güvenilen proxy ve CORS listeleri yerelde boş başlar; wildcard veya sahte üretim domain'i eklenmez.
Gerçek sır veya üretim bağlantı dizesi gerekmeyecek.

## Sağlık sözleşmesi

- GET /health/live: sürecin HTTP üzerinden yanıt verebildiğini gösterir; dış bağımlılık sorgulamaz.
- GET /health/ready: başlangıç tamamlandığında 200; kapanış başladığında veya hazır değilken 503.
- Yanıt yalnızca sabit sağlık durumu içerir; yapılandırma, exception ve bağımlılık adresi yayımlamaz.
- Sağlık uçları iş API'lerinden ayrı operasyon sözleşmesidir. Readiness'in 200 olması gelecekteki
  auth/veritabanı yeteneklerinin hazır olduğu anlamına gelmez; şu an bu bağımlılıklar yoktur.
- Probe'lar iş trafiğinin 300/dakika kotasını tüketmez; sağlık dalı ortak ingress/host korumasını
  korur ve kendine ait küçük, kuyruksuz concurrency/zaman bütçesiyle sınanır.
- Kapanışta hazır durumu kapatılır; çalışan işler iptal token'ını izler ve graceful shutdown sınırı tanımlanır.

Sağlık dalının middleware sırası, rate-limit muafiyetinin yalnızca bu iki route'u kapsadığı ve
503 yanıtının güvenli olduğu testle doğrulanacak. Eklenmemiş bağımlılıklar için sahte probe yazılmayacak.

## Gözlemlenebilirlik

Huzstudio.Observability servis kimliği/sürüm/ortam ile kurulur. Yalnızca sabit isimli, gerekli
host yaşam döngüsü işlemleri izlenir; health polling için sürekli Info log üretilmez.
Yapılandırılmış console logları yerel inceleme içindir. Ham body/query/token veya kişisel veri kaydedilmez.
Trace ve metrik üretimi ile bunların kalıcı saklanması ayrı sorumluluklardır.
Bu aşamada merkezi log sunucusu, dashboard, exporter veya açık metrik endpoint'i kurulmaz;
telemetri davranışı listener kullanan testlerle doğrulanır.

## Docker ve doğrulama

Dockerfile çok aşamalı restore/build/publish/runtime düzeninde olacak; runtime root olmayan kullanıcıyla çalışacak.
SDK/runtime image sürüm ve digest'leri uygulama sırasında resmi kaynaktan doğrulanıp sabitlenecek.
Build context yalnızca platform deposudur; kardeş repo veya makineye özel yol gerektirmeyecek.
Compose yalnızca API'yi çalıştıracak; veritabanı, cache ve proxy eklenmeyecek.

Kabul kanıtları: locked restore/audit, Release build, format, davranış testleri, sır kontrolü,
gerçek localhost HTTP smoke ve Docker build/run/health/shutdown kontrolü.
İptal, geçersiz startup ayarı, güvenli hata/trace, host/proxy reddi, kota ve sağlık izolasyonu sınanacak.
Docker daemon bulunmazsa bu açıkça raporlanacak; dosya üretmek çalışan container kanıtı sayılmayacak.
CI, GitHub Free özel repo sınırları içinde kurulacak; ücretli branch protection varsayılmayacak.

## Paket tüketim kararı

Observability 0.1.0 ve AspNetCore 0.2.0 henüz registry'ye yayımlanmadı.
İlk tüketici gerçek nupkg kullanır. İki sabit paket, kaynak commit ve SHA-512 manifestiyle
platform deposundaki vendor/nuget feed'inde tutulur; bağımsız CI/Docker token veya kardeş repo istemez.
Bu geçici istisna [ADR-0011](decisions/0011-bootstrap-nuget-feed.md) ile kaydedilmiştir.
Kalıcı registry seçimi, kimlik bilgileri veya otomatik yayın bu tasarımla seçilmiş değildir.
Tek başına klonlama/derleme ve bağımsız Docker context gereksinimi karşılanmadan iskelet tamamlandı denmeyecek.

## Uygulama kanıtı

Bağımsız [huzstudio-platform](https://github.com/berkayhuz/huzstudio-platform) deposu oluşturuldu.
Yedi host davranış testi, gerçek loopback istekleri ve Docker build/run/health/shutdown kontrolleri
yerelde geçti. CI Linux/macOS host kontrollerini ve Linux Docker kontrolünü içerir.
Metrik testi listener kullanır; exporter ve merkezi saklama yoktur. Dine depoları değiştirilmedi.
