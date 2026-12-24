# Huzstudio Building Blocks

Huzstudio backend'lerinin ürünlerden bağımsız teknik altyapısı için çalışma alanı.
İlk çalışma zamanı paketi [Huzstudio.Observability](docs/observability.md),
açıkça seçilen işlemler için log, trace ve metrik üretir.
[Huzstudio.AspNetCore](docs/aspnetcore.md), Minimal API'ler için güvenli hata ve trace yanıtlarını sağlar.
[Host koruma profili](docs/api-protection.md), açık host/proxy/CORS ve kaynak sınırlarını ekler.
Auth veya ürün kodu yoktur.

## Gereksinimler

- .NET SDK **10.0.405**; `global.json` tam sürümü seçer.
- Python 3.11 veya üzeri; kontrol scriptleri yalnızca standart kütüphaneyi kullanır.
- Git; sır taraması Gitleaks 8.30.1 binary'sini resmi yayından indirir ve sabit SHA-256 ile doğrular.
- Restore, NuGet audit ve ilk Gitleaks indirmesi için ağ erişimi.

## Kontroller

```sh
dotnet restore Huzstudio.BuildingBlocks.sln --locked-mode
dotnet build Huzstudio.BuildingBlocks.sln -c Release --no-restore
dotnet format Huzstudio.BuildingBlocks.sln --verify-no-changes --no-restore
dotnet test Huzstudio.BuildingBlocks.sln -c Release --no-build --no-restore
python3 scripts/verify-package.py
python3 scripts/verify-http-load.py
python3 scripts/verify.py
python3 scripts/scan-secrets.py
```

Kontroller Linux ve macOS için tasarlanmıştır; CI ikisinde de çalışır.
Detaylar, kararların gerekçesi ve sınırlamalar [foundation.md](docs/foundation.md) dosyasındadır.

## Düzen

- `src/Huzstudio.Observability/`: İşlem telemetrisi.
- `src/Huzstudio.AspNetCore/`: Minimal API hata/trace davranışları.
- `tests/Huzstudio.Observability.Tests/`: Telemetri davranış ve gizlilik testleri.
- `tests/Huzstudio.AspNetCore.Tests/`: In-process HTTP sözleşme testleri.
- `samples/Observability.Sample/`: Ağ dinlemeyen ve dış telemetri göndermeyen örnek host.
- `samples/Api.Sample/`: Sadece loopback üzerinde çalışan Development koruma örneği.
- `scripts/`: Derleme politikasının entegrasyon testleri ve sır taraması.
- `.github/workflows/ci.yml`: PR, main push, haftalık ve elle tetiklenen CI.
- `Directory.Build.*`: Ortak derleme/analiz politikası; çalışma zamanı kütüphanesi değildir.
- `Directory.Packages.props`: Gelecekteki doğrudan NuGet bağımlılıklarının merkezi sürümleri.

Üst mimari: [mühendislik sözleşmesi](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/engineering-foundation.md),
[ADR-0002](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/decisions/0002-shared-engineering-foundation.md).

C# kaynak yerleşimi: her dosyada tek tip, her proje için src/ altında sorumluluk klasörleri.
Ayrıntılar [kaynak düzeninde](docs/foundation.md#c-kaynak-düzeni) açıklanır.

## Sonraki adım

Observability 0.1.0 ve AspNetCore 0.3.0 olarak yerelde üretilip bağımsız tüketicilerde doğrulanır; registry
yayını henüz yoktur. Platform API iskeleti ve telemetri veri çıkışı ayrı çalışmalardır.
Paket registry'si, yayın kimlik bilgileri ve otomatik yayın bu aşamada kurulmaz.
NuGet.org şu anda yalnızca dış bağımlılık ve audit kaynağıdır; Huzstudio paketlerini orada yayımlama kararı değildir.

C# kaynak kökü her `.csproj` için kendi `src/` klasörüdür; kaynak dosyalarını
`bin/` ve `obj/` ile aynı düzeyde tutma. Örnek: `Proje/src/Problems/ProblemCatalog.cs`.

[Ortak Turnstile](docs/turnstile.md): action/hostname bağlı sunucu doğrulaması, açık endpoint seçimi ve güvenli çalışma sınırları.

## Ortak frontend paketi

`web/turnstile-react`, Next.js/Kumo/auth bağımlılığı olmayan `@huzstudio/turnstile-react` React
widget ve loader paketidir. Frontendler sürümlü `npm pack` çıktısını tüketir; kaynak kopyalamaz.
React peer dependency'dir. Kendi lock dosyası, loader testi, npm audit ve CI kontrolü vardır.

## Shared web localization

[`@huzstudio/i18n` 0.2.0](web/i18n/README.md) provides locale negotiation and an optional React
context for Auth, Account and Dine (workspace ADR-0047). It contains no authentication or
product models. Each frontend vendors a versioned npm tarball; dictionaries stay in the apps.
Run `npm ci`, `npm audit`, `npm run check` and `npm test` in `web/i18n`.

## Platform package releases

The source was imported from personal repository commit `d94b88d782df57abed18f767b9a459505504d935`.
The Building Blocks CI workflow builds and tests this directory and uploads both
versioned NuGet packages. It also checks and packs the shared web libraries.

When updating a consumer, copy the reviewed NuGet artifacts into its local
`vendor/nuget` feed, update the SHA-512 manifest and pinned package versions,
then regenerate and verify its lock files. Platform and Dine both build from
their own pinned feeds. Increment the package version before releasing changes.
