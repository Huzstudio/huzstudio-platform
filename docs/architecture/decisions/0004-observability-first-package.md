# ADR-0004: İlk gözlemlenebilirlik paketi ve GitHub Free çalışma düzeni

- Durum: Kabul edildi — ADR-0002'nin ilk runtime paketi.
- Tarih: 23 Ekim 2026.
- Kapsam: Açık işlem telemetrisi; HTTP API, auth, exporter veya üretim dağıtımı yoktur.

## Bağlam

API ve worker uygulamaları aynı işlem kimliği, süre, sonuç ve trace ilişkisine ihtiyaç duyar.
Önce bu ortak davranış test edilmelidir; merkezi log sunucusu seçmek için henüz gereksinimler yeterli değildir.
Kullanıcı GitHub Free planında kalacağını belirtmiştir; ücretli plan bir ilerleme koşulu değildir.

## Karar

`huzstudio-building-blocks` içinde `Huzstudio.Observability` 0.1.0 geliştirildi.
Paket standart ILogger, ActivitySource ve Meter API'lerini OpenTelemetry.Extensions.Hosting 1.20.1
ile birleştirir. Domain sınıflarına zorunlu bağımlılık getirmez; host başlangıcında açıkça eklenir.

API senaryosu için `catalog.read`, worker senaryosu için `sync.execute` gibi sabit işlemler seçilir.
En fazla 64 işlem adı başlangıçta kaydedilir. İstek, kullanıcı veya organizasyon verisi işlem adı değildir.
İşlem tamamlandığında log, sayaç ve saniye cinsinden süre; seçildiğinde trace üretilir.
Sonuç success/failure/abandoned ile sınırlıdır. Parent-based tracing, kökte yüzde 10 örnekleme
kullanır; metrikler örneklenmez. Host sampler'ı standart OTel API'si üzerinden değiştirebilir.

Scope ve formatted message log toplaması kapalıdır. Exception metni veya serbest etiket kabul edilmez.
HTTP, SQL ve HttpClient otomatik instrumentation eklenmez. Exporter veya ağ hedefi kurulmaz.
Bu bir genel amaçlı log temizleyici değildir; tüketicinin diğer logger ve telemetry ayarları kendi sorumluluğudur.
Detaylı public API ve sınırlamalar paket deposundaki
[observability.md](https://github.com/berkayhuz/huzstudio-building-blocks/blob/main/docs/observability.md) belgesindedir.

İlk C# davranış testleri MSTest 4.5.1 ve VSTest tabanlı Test SDK 18.11.0 kullanır.
Lock dosyaları commit edilir. CI'a solution restore/build/format/test, gerçek nupkg tüketimi
ve ağ dinlemeyen örnek host çalıştırması eklendi. Registry'ye paket yayını yapılmaz.

## Alternatifler ve sonuçlar

- Başlangıçta Serilog/merkezi collector kurmak: Veri çıkışı, saklama ve operasyon kararlarını
  erkene çeker. Bu sürüm standart .NET API'leri ve OTel ile sınırlıdır; exporter seçimi ayrıdır.
- Her logu otomatik temizlediğini iddia etmek: Serbest metin ve üçüncü taraf provider'lar için
  güvenilir garanti vermez. Bunun yerine paketin kendi olayları dar ve test edilebilir tutulur.
- Bütün trace'leri örneklemek: Operasyon maliyetini artırabilir. Varsayılan yüzde 10 kök örnekleme
  seçildi; kayıp trace ihtimali vardır, log ve metrik davranışları ayrıca değerlendirilir.
- İlk sürüme HTTP/SQL enstrümantasyonu eklemek: Henüz seçilmemiş veri ve API sözleşmelerini etkiler.
  Somut API çalışması ve gizlilik incelemesine bırakıldı.

## Free planı ve bilinen koruma açığı

ADR-0003'te kayıtlı GitHub branch protection kısıtı devam eder. Depo özel ve Free planda kalır;
public yapma veya plan yükseltme yapılmaz. ADR-0003'ün koruma kısıtını ilk yayın öncesi çözme
beklentisi yerine bu belgede tanımlanan Free plan istisnası geçerlidir. Başarılı CI ve kaynak incelemesi çalışma kuralıdır,
GitHub tarafından zorunlu merge/push kapısı değildir. Yerel Git hook'u da bunun garantili karşılığı sayılmaz.

Bu istisnanın sahibi Huzstudio proje sahibidir; kapsam özel depoların zorunlu merge/push kontrolleridir.
İlk paket yayınında veya en geç 23 Ocak 2027 mimari değerlendirmesinde tekrar gözden geçirilir;
plan satın alma zorunluluğu doğurmaz. Başarısız CI düzeltilmeden paket yayını yapılmaz.

## Kabul kanıtları

- 12 C# testi: servis kimliği doğrulaması, log/trace ilişkisi, hassas veri ve scope dışlama, metrik boyutları,
  async parent bağlamı, sonuçlar, tekrar dispose, varsayılan sampler ve registry kopyalama.
- Locked restore, uyarısız Release build ve format kontrolü.
- Gerçek nupkg'nin bağımsız bir tüketicide restore edilip çalıştırılması.
- Önceki yedi altyapı testi, sır taraması ve örnek host çalıştırması.

[GitHub CI çalışması](https://github.com/berkayhuz/huzstudio-building-blocks/actions/runs/39980856611)
Ubuntu, macOS ve Secrets kontrollerini başarıyla tamamladı. Checkout 7.0.1 ve setup-dotnet 6.0.0
Node.js 24 tabanlıdır ve commit SHA ile sabitlenmiştir.
Bu kanıtlar üretim telemetri altyapısının kurulduğu anlamına gelmez.

## Sonraki karar

Exporter ve veri çıkışı politikası: hedef sistem, kuyruk/bellek sınırı, timeout, log seviyesi,
örnekleme, retention ve erişim modeli. Merkezi sunucu kurulumu ve gerçek ürün entegrasyonu ayrı kapsamdır.

## Başvurular

- [.NET ve OpenTelemetry](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/observability-with-otel)
- [OpenTelemetry.Extensions.Hosting 1.20.1](https://www.nuget.org/packages/OpenTelemetry.Extensions.Hosting/1.20.1)
