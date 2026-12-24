# Huzstudio.Observability 0.1.0

.NET 10 host'ları için açıkça seçilen işlem telemetrisi. Paket henüz bir registry'de yayımlanmamıştır.
Dine, auth veya bir veritabanına bağımlılığı yoktur.

## İki kullanım senaryosu

- Bir API'nin uygulama katmanındaki sabit `catalog.read` işleminin süre ve sonucunu ölçmek.
- Bir arka plan worker'ının sabit `sync.execute` işlemini aynı log/trace/metrik düzeniyle izlemek.

İş alanı bu isimleri başlangıçta seçer; paket bu işlerin nasıl yapıldığını bilmez.
Örnek host ürün kodu değildir; ağ dinlemez ve dışarıya telemetri göndermez.

## Kurulum ve kullanım

Host oluşturulurken `AddHuzstudioObservability` çağrılır. İşlem adları yalnızca güvenilen,
statik başlangıç yapılandırmasından gelir; istek, kullanıcı, organizasyon veya URL verisi olamaz.

```csharp
builder.AddHuzstudioObservability("huzstudio-worker", "0.1.0", "sync.execute");
```

`OperationTelemetry` DI üzerinden çözülür. Singleton'ın yaşam döngüsünü host yönetir.
Domain sınıfları bu paketi referans almaz; ölçüm uygulama/altyapı sınırında yapılır.

```csharp
using ObservedOperation operation = telemetry.Start("sync.execute");
try
{
    // İşlemi çalıştır.
    operation.Complete();
}
catch
{
    operation.Fail();
    throw;
}
```

İşlem scope'u oluşturulduğu async akışta, iç içe scope'lar ters sırayla dispose edilmelidir.
Aynı scope farklı akışlarda eşzamanlı paylaşılmaz. Host aktif işlemler bittikten sonra durdurulur.
İlk `Complete` veya `Fail` sonucu geçerlidir. Sonuç işaretlenmeden dispose edilirse `abandoned`
kaydedilir; böylece hata nedeniyle yarıda kesilen iş varsayılan başarılı görünmez.
İptal şimdilik ayrı sonuç değildir, açıkça tamamlanmayan işlem `abandoned` olur.
Tekrar dispose aynı işlemi ikinci kez saymaz. Exception nesnesi kabul edilmez.

## Üretilen veri

| Sinyal | Alanlar / davranış |
| --- | --- |
| Kaynak kimliği | `service.name`, `service.version`, `deployment.environment.name` |
| Trace | ActivitySource: `Huzstudio.Observability`; sabit işlem adı ve `operation.outcome` |
| Log | Event 1001: `OperationCompleted`; sabit şablon, işlem adı ve sonuç |
| Sayaç | `huzstudio.operation.completed`; birim `{operation}` |
| Süre | `huzstudio.operation.duration`; birim saniye (`s`) |
| Metrik boyutları | Yalnızca `operation.name`, `operation.outcome` |

Sonuçlar `success`, `failure`, `abandoned` ile sınırlıdır. Başarı logu Information, diğerleri Warning;
trace durumu başarıda Ok, diğerlerinde Error olur. Kayıt en fazla 64 farklı işlem adı kabul eder.
Kimlik ve işlem adları 1–64 ASCII harf, rakam, nokta, tire, alt çizgi veya artı karakterinden oluşur.
Bu kontrol kişisel veriyi otomatik tanımaz; izinli isimlerin hassas veri taşımaması uygulamanın sorumluluğudur.

Trace örneklemesi parent-based'dir; kök işlemlerin yüzde 10'u seçilir. Üst trace kararı korunur.
Host standart OpenTelemetry yapılandırmasıyla sampler'ı değiştirebilir. Metrikler örneklenmez;
loglar ILogger filtrelerine tabidir. Trace kimliği yetki veya kullanıcı kimliği değildir.

## Gizlilik ve kapsam sınırı

Paket HTTP/HttpClient, SQL veya runtime otomatik enstrümantasyonu eklemez.
Başlık, query string, gövde, cookie, kullanıcı/organizasyon kimliği, baggage veya exception
metni toplamaz. OpenTelemetry loglarında scope ve formatted message toplama kapalıdır.
Hatalı isim reddedilirken girilen değer hata mesajına eklenmez.

Bu bir genel log temizleme filtresi değildir. Uygulamanın başka `ILogger` çağrıları, mevcut
console provider'ları, özel Activity tag'leri veya tüketicinin eklediği processor/exporter'lar
veri sızdırabilir. Paket bunları kaldırmaz ya da güvenli hale getirdiğini iddia etmez.
Host'un diğer log provider'ları ve ortamdan sağlanan OpenTelemetry resource ayarları ayrıca incelenmelidir.
Paketin kendi operasyon olaylarına ilişkin gizlilik garantisi bu belgede sayılan alanlarla sınırlıdır.

OTLP, dosya, console exporter veya merkezi collector otomatik etkinleştirilmez.
Dolayısıyla bu sürümde dış aktarım kuyruğu, retry veya telemetri saklama sistemi yoktur.
Örnek host mevcut logger provider'larını açıkça temizler; gerçek uygulamada bu seçim ayrıca yapılır.
Özel listener/provider'ların hata davranışı uygulamanın sorumluluğudur; bu paket her üçüncü taraf
provider hatasını yutma garantisi vermez. Activity, kayıt sırasında hata oluşsa da finally ile kapatılır.

Exporter eklemeden önce veri çıkışı, kuyruk sınırı, timeout, örnekleme, erişim ve saklama
politikası tasarlanmalıdır. Bu paket denetim kaydı veya güvenlik olay deposu değildir.

## Doğrulama

```sh
dotnet restore Huzstudio.BuildingBlocks.sln --locked-mode
dotnet build Huzstudio.BuildingBlocks.sln -c Release --no-restore
dotnet format Huzstudio.BuildingBlocks.sln --verify-no-changes --no-restore
dotnet test Huzstudio.BuildingBlocks.sln -c Release --no-build --no-restore
python3 scripts/verify-package.py
dotnet run --project samples/Observability.Sample -c Release --no-build --no-restore
```

MSTest testleri in-memory exporter ve MeterListener kullanır; gerçek telemetri backend'ine bağlanmaz.
Kimlik, trace/log ilişkisi, async parent bağlamı, güvenli alanlar, bounded metrik boyutları ve
scope yaşam döngüsü doğrulanır. Paket kontrolü gerçek `.nupkg` dosyasını bağımsız tüketicide kullanır.
