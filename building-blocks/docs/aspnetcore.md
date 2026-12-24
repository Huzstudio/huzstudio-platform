# Huzstudio.AspNetCore 0.3.0

.NET 10 JSON-only Minimal API host'ları için güvenli HTTP hata ve trace altyapısı.
Registry yayını yapılmamıştır. Dine, auth sağlayıcısı, PostgreSQL veya Observability paketine bağımlı değildir.
Çalışma zamanı bağımlılığı ASP.NET Core shared framework'tür; test paketleri nupkg'ye girmez.

## Kurulum

```csharp
builder.Services.AddHuzstudioApi();
var app = builder.Build();
app.UseHuzstudioApi();
app.UseRouting();
// Host auth kullanıyorsa UseAuthentication/UseAuthorization burada yer alır.
app.MapGet("/sample/v1/state", () => HuzstudioApiResults.Json(new { state = "ready" }));
```

Middleware routing ve endpoint'lerden önce açıkça eklenir. Başka exception/status page middleware'i
veya manuel developer exception page ile birleştirilmez. Middleware ve servis kaydı bir kez yapılır;
eksik/tekrarlı kayıt startup'ta hata verir. WebApplication Development ortamında kendi dış developer
middleware'ini ekleyebilir; paket henüz başlamamış yanıt hatalarını onun öncesinde karşılar.
Yanıt başlamışsa geri alınamaz; hata bağlantı katmanına bırakılır.

Bu paket uygulamanın tamamının JSON iş API'si olduğu host için tasarlanmıştır. MVC/controller,
Razor, OIDC redirect, streaming ve dosya endpoint'leri için genel host standardı değildir.
Birden çok protokol barındıran host'ta kapsam ayrıca tasarlanmalıdır; middleware'i her yere
uygulayıp protokol davranışını değiştirmek desteklenmez.

## Sağlanan davranış

- W3C Activity trace kimliği veya eksikse oluşturulan W3C bağlamıyla `X-Trace-Id` üretir.
  İstemcinin aynı isimli başlığını yansıtmaz. Hata gövdesindeki traceId başlıkla aynıdır.
- Başlamamış yanıtta beklenmeyen exception 500; BadHttpRequestException kendi HTTP status'uyla
  güvenli Problem Details üretir. İstek iptalinde OperationCanceledException 500'e dönüştürülmez.
- Boş 4xx/5xx yanıtları standart hata gövdesine dönüştürür; Allow, WWW-Authenticate ve Retry-After korunur.
- Native `Results.Problem` / `Results.ValidationProblem` ve .NET 10 Minimal API validation
  sonuçlarını IProblemDetailsService üzerinden güvenli writer'a yönlendirir.
- Sadece sabit type/title/code, status ve traceId yazar. Raw detail, instance, exception ve
  keyfi extensions kopyalanmaz. Tanınmayan 4xx/5xx durumunda `http_error` kullanır.
- Hata biçimi kabul edilmezse status/trace korunur ve gövde boş kalır. HEAD hata yanıtları gövdesizdir.

Beklenmeyen hatanın paket logu sabit Event 2001 `ApiRequestFailed` ile status ve trace kimliği
kaydeder. Exception nesnesi, path/query veya istek değerleri bu loga verilmez.
Bu kontrol diğer uygulama/framework logger'larının verilerini temizlemez. Hosting request logları,
binding teşhisleri ve developer diagnostics için host'un ayrı gizlilik/log politikası gerekir.

## Açık doğrulama sonuçları

```csharp
return HuzstudioApiResults.Validation(
    new ApiValidationFailure("name", ApiValidationRule.Required),
    new ApiValidationFailure("query.pageSize", ApiValidationRule.OutOfRange));
```

Alan yolları statik endpoint sözleşmesinden gelir. Kullanıcı sözlük anahtarı, girilen değer veya
exception mesajı olarak kullanılmaz. Factory bir snapshot alır; 1–100 hata ve en çok 128 karakterlik
ASCII alan yolu kabul eder. İsim doğrulaması kişisel veriyi otomatik tanımaz.

Built-in kurallar: Invalid → invalid, Required → required, OutOfRange → out_of_range.
Mesajlar paket içindeki güvenli sabit katalogdan gelir. Ürün hataları veya serbest mesaj API'si yoktur.

Native/framework validation alanları ve mesajları güvenilen katalog olmadığı için bu ilk sürümde
`field: "$", code: "invalid"` şeklinde tek genel hataya indirgenir. Bu bilinçli bir hassas veri
sınırıdır; otomatik alan bazlı hata ayrıntısı sağlandığı iddia edilmez. Alan bazlı hata için yukarıdaki
açık sonuç kullanılır. DTO veya veri doğrulaması paket tarafından otomatik uygulanmaz.

.NET 10 otomatik validation isteyen host, Microsoft.Extensions.Validation paketini ve `AddValidation()`
çağrısını kendi endpoint/DTO assembly'sinde ekler; source generator metadata'sının varlığı HTTP
testleriyle doğrulanmalıdır. Ortak paket bunu kendi assembly'sinden gizlice etkinleştirmez.

## Başarı ve içerik pazarlığı

`HuzstudioApiResults.Json(value)`, zarf eklemeden 200 JSON üretir; HEAD'de gövde yazmaz.
Accept desteklenmiyorsa 406 olur. `application/json`, application/* ve */* desteklenir.
Hatalarda application/problem+json veya JSON uyumluluk alias'ı kabul edilir; q=0 ve daha spesifik
retler dikkate alınır. Açık problem+json reddi, JSON alias'ından önceliklidir.

Başarılı yanıtlarda keyfi `Results.Ok/Json` kullanımının Accept davranışını middleware değiştirmez.
Bu nedenle JSON başarı sonuçlarında bu helper veya endpoint'in sözleşmeyle test edilmiş eşdeğeri
kullanılmalıdır. 201/202/204, Location ve özel başarı metadata'sı endpoint'in sorumluluğudur.
Endpoint'ler OpenAPI için `Produces<T>`, `ProducesProblem` gibi response metadata'sını açıkça tanımlar;
IResult döndüren helper'lar kendiliğinden bütün şemaları üretmez.

## Kapsam dışında

Auth kurulumu, cookie redirect politikası, API sürümleme/routing kütüphanesi,
idempotency, cursor codec'i ve ürün hata kataloğu temel hata kaydıyla kurulmaz.
CORS, proxy ve kaynak sınırları için ayrı opt-in [koruma profili](api-protection.md) vardır.
Writer, framework Problem Details kaydı için ilk sıraya yerleşir; native CustomizeProblemDetails
üzerinden keyfi eklenen alanları korumaz. Hata biçimi sadece güvenli katalogdan üretilir.

Manuel yazılan hata gövdeleri ve önceden başlamış yanıtlar buffer edilip yeniden yazılmaz.
Bunları da kapsayan genel veri temizleme veya bütün uygulamayı sarıp yanıtı bellekte toplama yoktur.
Gateway/server katmanında uygulamaya ulaşmadan oluşan hatalar ayrıca test edilmelidir.
Raw HTTP request tracing/instrumentation veya exporter eklenmez. Mevcut Observability paketiyle
birlikte kullanılabilir; HTTP activity bağlamını host oluşturur, bu paket yalnızca trace ilişkisini korur.

## Kontroller

MSTest ve in-process TestServer kullanılır; auth servisi veya veritabanı yoktur.
Koruma profili ayrıca yalnızca loopback gerçek Kestrel örneğiyle sınanır.
Test auth handler yalnızca 401/403 davranışını sınayan fixture'dır, yayınlanan pakete girmez.

```sh
dotnet restore Huzstudio.BuildingBlocks.sln --locked-mode
dotnet build Huzstudio.BuildingBlocks.sln -c Release --no-restore
dotnet format Huzstudio.BuildingBlocks.sln --verify-no-changes --no-restore
dotnet test Huzstudio.BuildingBlocks.sln -c Release --no-build --no-restore
python3 scripts/verify-package.py
```

Hata durumları, bozuk JSON/binding, native ve açık validation, içerik pazarlığı, korunan başlıklar,
trace ilişkisi, HEAD/204, iptal, started response ve paket loglarında hassas veri yokluğu test edilir.
Gerçek nupkg bağımsız tüketicide in-process HTTP isteğiyle doğrulanır; registry'ye gönderilmez.

## Ortak bot koruması

0.3.0, ürün bağımsız [Turnstile](turnstile.md) doğrulamasını ekler. Endpoint açıkça seçer; mevcut HTTP koruma davranışları korunur.
