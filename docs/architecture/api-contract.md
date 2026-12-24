# Huzstudio HTTP API sözleşmesi

Durum: Başlangıç sözleşmesi, sürüm 1. Tarih: 23 Ekim 2026.
Karar: [ADR-0006](decisions/0006-http-api-contract.md).

Bu belge yeni JSON/HTTP iş API'lerinin hedef davranışıdır. Endpoint, DNS veya gateway oluşturmaz.
Legacy Dine API'leri bu sözleşmeyle otomatik değişmez. Auth sağlayıcısının OAuth/OIDC uçları,
health kontrolleri, dosya indirme ve streaming kendi protokol sözleşmelerine tabidir.

## URL ve sürümleme

Dış adres düzeni `https://api.huzstudio.com/{alan}/v{major}/{kaynak}` biçimindedir.
Alan öneki korunur; sürüm alanın ardından gelir. Sürüm açık olmalıdır; sürümsüz çağrı sessizce
son sürüme yönlendirilmez. İlk major `v1` olur. Örnekler tasarım gösterimidir:

```text
/platform/v1/organizations
/dine/v1/organizations/{organizationId}/menus
/stay/v1/organizations/{organizationId}/properties
```

Kaynak adları İngilizce, küçük harf ve çoğuldur; birden fazla kelime tireyle ayrılır.
Kimlikler istemci için opak string'dir; UUID veya artan sayı seçimi veri tasarımına bırakılır.
Organizasyon kapsamlı iş kaynaklarında organizasyon URL'de açıkça belirtilir; bu kimlik erişim
kanıtı değildir. `/platform` altında olmak da platform admin yetkisi anlamına gelmez.
Merkezi admin işlemlerinin kaynak/route tasarımı izin matrisiyle birlikte ayrıca belirlenir;
ortak `/admin` öneki şu aşamada eklenmez.

Gateway dış önek/sürüm bilgisini doğru servise yönlendirir; her alan kendi API sürümünden sorumludur.
İç servis URL'si, proje namespace'i veya NuGet paket sürümü dış API sürümünü belirlemez.
Gateway tek başına iş API'lerinin yetkilendirme veya doğrulama katmanı değildir.

## Uyumluluk

- Alan silmek/yeniden adlandırmak, tip veya anlam değiştirmek, yeni zorunlu girdi eklemek ve
  başarılı davranışı uyumsuz değiştirmek yeni major gerektirir.
- Opsiyonel yanıt alanı veya yeni endpoint eklemek mevcut istemci davranışını bozmuyorsa aynı major'da yapılabilir.
- İstemciler bilinmeyen yanıt alanlarını yok saymalıdır. Enum genişlemesi otomatik uyumlu sayılmaz;
  sözleşme baştan açık enum/fallback tanımlamadıysa uyumsuzluk değerlendirilir.
- Her endpoint'in request/response, yetki, hata ve sınırları OpenAPI ile belgelenir.
- Yayındaki major sürüm sessizce kapatılmaz. Etkilenen tüketiciler, geçiş yolu ve sonlandırma tarihi
  belirlenmeden sürüm kaldırılmaz. Destek süresi ilk üretim yayını öncesi ayrı kararda kesinleştirilir.

## JSON ve başarılı yanıtlar

UTF-8 JSON ve `application/json` kullanılır. Alan adları camelCase'dir.
Tarih/saat bir anı ifade ediyorsa UTC, RFC 3339 biçiminde `Z` ile döner; yerel saat dilimi veya
salt tarih gerekiyorsa endpoint bunu ayrıca tanımlar. Kimlik ve enum dışındaki sayısal değerler
için tip, birim ve hassasiyet OpenAPI'de yazılır; para değerleri için belirsiz kayan nokta sözleşmesi kurulmaz.

Tek kaynak doğrudan kaynak nesnesi olarak döner. Bütün yanıtlara `success/data/message` zarfı eklenmez.
Boş koleksiyon `200` ve boş `items` ile, gövdesiz başarı `204` ile döner.
`HEAD` yanıtında gövde yoktur; `204` yanıtına da JSON eklenmez.

| Durum | Kullanım                                                                              |
| ----- | ------------------------------------------------------------------------------------- |
| 200   | Başarılı okuma veya gövdeli güncelleme                                                |
| 201   | Oluşturulan kaynak; `Location` dış API adresindeki kaynağı gösterir                   |
| 202   | Yalnızca gerçekten asenkron kabul edilen iş; işlem durumunu izleme sözleşmesi gerekir |
| 204   | Başarılı ve gövdesiz işlem                                                            |

GET/HEAD iş verisini değiştirmez. PUT aynı istekte idempotent kaynak değiştirme davranışı taşır;
PATCH formatı ilk gerçek ihtiyaçta ayrıca seçilir. DELETE davranışı, tekrar çağrı ve kaynak bulunamadığı
durum dahil endpoint'te belgelenir. POST/PATCH için otomatik güvenli tekrar varsayılmaz.

## İçerik pazarlığı

İstemci `Accept: application/json, application/problem+json` gönderebilir. Accept yoksa veya
`*/*` ise desteklenen JSON biçimi kullanılır. Başarılı yanıt için hiçbir desteklenen biçim
kabul edilmiyorsa 406 döner. İstek Content-Type'ı ile yanıt Accept başlığı farklı sorumluluk taşır;
desteklenmeyen istek içerik türü 415'tir.

Bir hata yanıtında Problem Details kabul edilmiyorsa hata durumu ve `X-Trace-Id` korunur,
gövde boş bırakılır; HTML fallback veya exception metni üretilmez. `application/json` kabulü
ortak writer için Problem Details gösterimine de izin verir; hatanın Content-Type'ı yine
`application/problem+json` olur. Bu uyumluluk davranışı HTTP testleriyle sabitlenir.
HEAD ve 204 gövde kuralları her durumda korunur.

## Hata biçimi

Yeni iş API'lerinin gövdeli hataları RFC 9457 Problem Details kullanır:
`Content-Type: application/problem+json`. HTTP status gerçek sonucu taşır; hata `200` içine saklanmaz.
Bu Huzstudio sözleşmesi `type`, `title`, `status`, `code`, `traceId` alanlarını zorunlu tutar.
`detail` yalnızca güvenli açıklama gerektiğinde, `errors` yalnızca doğrulama hatasında bulunur.
`instance` opsiyoneldir; gerekiyorsa sunucunun ürettiği opak occurrence URI'si olur,
ham URL/query string veya hassas kaynak adresi kopyalanmaz. Instance bir yönetim endpoint'i vaadi değildir.

```json
{
  "type": "urn:huzstudio:problem:validation-failed",
  "title": "Request validation failed.",
  "status": 400,
  "code": "validation_failed",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736",
  "errors": [
    {
      "field": "name",
      "code": "required",
      "message": "This field is required."
    }
  ]
}
```

`type` kalıcı problem kimliğidir: ortak hatalarda `urn:huzstudio:problem:{kebab-case-ad}`.
`code` kararlı makine kodudur: ortak hatalarda snake_case, ürüne özgü hatalarda
`dine.menu_conflict` gibi sahip alan öneki kullanılır. Aynı code/type'ın anlamı sonradan değiştirilmez.
Ürün sahibi yeni problem türlerini OpenAPI'ye ekler; ortak paket ürün hata kataloğunu sahiplenmez.
İstemci kararları `code` ve HTTP durumuna dayanır; insan metni parse edilmez.
Başlangıçta title/message İngilizcedir; arayüz kendi çevirisini code üzerinden yapabilir.

## Ortak hata eşlemesi

| HTTP | Code                    | Type son bileşeni       | Anlam                                                                                     |
| ---- | ----------------------- | ----------------------- | ----------------------------------------------------------------------------------------- |
| 400  | invalid_request         | invalid-request         | Bozuk JSON, binding/tip hatası veya geçersiz query parametresi                            |
| 400  | validation_failed       | validation-failed       | Geçerli biçimde gelen isteğin belgelenmiş girdi kurallarına uymaması                      |
| 401  | authentication_required | authentication-required | Geçerli kimlik yok; uygun `WWW-Authenticate` başlığı korunur                              |
| 403  | access_denied           | access-denied           | Kimlik var, işlem izni yok                                                                |
| 404  | resource_not_found      | resource-not-found      | Kaynak veya route yok; görünmemesi gereken kaynak da bu davranışı kullanabilir            |
| 405  | method_not_allowed      | method-not-allowed      | Route için yöntem desteklenmiyor; `Allow` korunur                                         |
| 406  | not_acceptable          | not-acceptable          | Desteklenen yanıt biçimi kabul edilmiyor; kabul edilebilir hata biçimi yoksa gövde boştur |
| 409  | conflict                | conflict                | Mevcut kaynak/iş durumu ile çakışma                                                       |
| 412  | precondition_failed     | precondition-failed     | Tanımlanmış koşullu işlemde If-Match gibi önkoşul sağlanmadı                              |
| 413  | payload_too_large       | payload-too-large       | İstek gövde sınırı aşıldı                                                                 |
| 415  | unsupported_media_type  | unsupported-media-type  | İstek içerik türü desteklenmiyor                                                          |
| 429  | rate_limit_exceeded     | rate-limit-exceeded     | Trafik sınırı; politika hesaplayabiliyorsa `Retry-After` eklenir                          |
| 500  | internal_error          | internal-error          | Beklenmeyen sunucu hatası; ayrıntı dışarı çıkmaz                                          |
| 502  | bad_gateway             | bad-gateway             | Gateway geçersiz upstream yanıtı aldı                                                     |
| 503  | service_unavailable     | service-unavailable     | Servis geçici olarak isteği karşılayamıyor                                                |
| 504  | gateway_timeout         | gateway-timeout         | Gateway upstream yanıtını zamanında alamadı                                               |

403/404 seçimi kaynak varlığını sızdırmayan, endpoint'e özgü tutarlı kuralla yapılır.
401/403 iş API'sinde HTML login redirect'i üretmez; kimlik sağlayıcısının protokol redirect'leri ayrıdır.
İstemci bağlantıyı kestiyse tamamlanmış bir HTTP yanıtı garanti edilmez; bu durum zorla 500 yapılmaz.
429/503/504, yazma işleminin kesinlikle gerçekleşmediğini veya güvenli tekrar edilebileceğini kanıtlamaz.

## Doğrulama ve güvenli hata üretimi

`errors` alanı nesne dizisidir. Her öğe kararlı `field`, `code` ve güvenli `message` içerir.
`field` JSON gövdesinde `name`, `address.city`, `items[0].name`; query'de `query.pageSize`,
route'ta `route.organizationId` biçimindedir. İsteğin geneli için `$` kullanılır.
Client-supplied sözlük anahtarları gibi sınırsız veya hassas alan yolları dışarı kopyalanmaz;
sabit üst alan veya `$` kullanılır. Bir alan için birden fazla hata bulunabilir.

Girdi biçimi ve alan kuralları 400; geçerli isteğin mevcut kaynak durumuyla çakışması 409'dur.
422 bu ilk sözleşmede kullanılmaz. İş kuralı ihlali otomatik olarak exception veya 500 değildir.

Hatalara exception mesajı/stack trace, SQL, bağlantı bilgisi, token, gönderilen hatalı değer veya
hassas müşteri bilgisi eklenmez. Özellikle framework binding/validation mesajları güvenli
kataloğa eşlenmeden dışarı aktarılmaz. Beklenmeyen hata sabit ve genel bir açıklamayla döner.
Hata gövdeleri ve girdi değerleri otomatik loglanmaz; iç log politikası da hassas veriyi korur.

## İstek izleme ve güven sınırı

İzleme W3C Trace Context üzerinden yürür. İstek için geçerli `Activity.TraceId` kullanılır;
yoksa sunucu yeni bir trace kimliği üretir. Problem Details `traceId` alanı ve gövdeli/gövdesiz
uygulama yanıtlarındaki `X-Trace-Id` başlığı aynı 32 karakterlik küçük hex kimliği taşır.
Gövdesiz HEAD/204 yanıtlarında Problem Details eklemek yerine yalnızca başlık kullanılır.

İstemciden gelen `X-Trace-Id` yanıt/log için körlemesine yansıtılmaz. Traceparent yalnızca geçerli
W3C biçimindeyse ele alınır; gelen baggage otomatik olarak log, metrik veya yetki bağlamına taşınmaz.
Dış trace kimliği güvenilir kullanıcı bilgisi veya eşsiz bir denetim kaydı anahtarı değildir.
Gateway/proxy, trace bağlamı ve forward edilen host/proto başlıkları için güvenilen kaynak politikasını
uygulamadan kullanılamaz. Dış istemcinin sample flag'i maliyet sınırlarını aşma yetkisi vermez;
gateway'de inbound trace kabulü ve örnekleme bütçesi ayrıca tasarlanır.

Yanıt başladıktan sonra durum/gövde yeniden yazılmaz. Gateway, ingress veya sunucu seviyesinde
uygulamaya ulaşmadan reddedilen isteklerin aynı JSON biçimini taşıdığı varsayılmaz; bu yanıtları
normalleştirme sınırı gateway kurulumunda test edilir. İstemciler JSON olmayan ağ/proxy hatalarını da ele alır.

## Koleksiyonlar ve sayfalama

Başlangıç standardı ileri yönlü cursor sayfalamasıdır. `pageSize` varsayılan 25, aralık 1–100'dür;
geçersiz değer 400 `invalid_request` üretir, sessizce kırpılmaz. İstek örneği:

```text
GET /dine/v1/organizations/{organizationId}/menus?pageSize=25&cursor={opaqueCursor}
```

```json
{
  "items": [],
  "nextCursor": null
}
```

`nextCursor` devam varsa opak string, son sayfada null'dır. Sabit sıralama ve benzersiz tie-breaker
endpoint'te belgelenir. Cursor istemci tarafından parse edilmez; sunucu format, boyut, bütünlük ve
sorgu/organizasyon bağlamını doğrular. Geçersiz, süresi dolmuş veya başka bağlama ait cursor
400 `invalid_request` üretir; hassas içeriği yanıta/loga kopyalanmaz. Cursor yetki kanıtı değildir.

Cursor codec'i, imzalama/koruma yöntemi ve süre politikası ilk koleksiyon endpoint'inden önce seçilir;
ortak paket bu aşamada oluşturulmaz. Snapshot tutarlılığı garanti edilmez; eşzamanlı değişikliklerde
liste değişebilir. Kesin snapshot veya sayfa numarası ihtiyacı ayrı kullanım senaryosuyla kararlaştırılır.
Toplam sayı varsayılan olarak hesaplanmaz. Filtre ve sıralama alanları endpoint bazında allowlist edilir;
query parametreleri doğrudan SQL alanlarına dönüşmez.

## Retry, idempotency ve eşzamanlılık

İstemciler sınırsız retry yapmaz. Ağ hatası veya `Retry-After` tek başına POST/PATCH'i güvenli
tekrarlanabilir yapmaz. Ödeme, davet veya birden fazla etki üreten işlemlerde idempotency politikası,
anahtar kapsamı, saklama süresi, gövde eşleşmesi ve replay yanıtı ilgili endpoint öncesi tasarlanır.
Bu sözleşme henüz `Idempotency-Key` desteği sağlamaz. Çakışma riski olan güncellemelerde
ETag/If-Match gereksinimi endpoint tasarımında belirlenir; altyapı kendiliğinden 412 üretmez.

## Sorumluluklar ve sonraki uygulama adımı

- Ortak HTTP paketi güvenli Problem Details, trace başlığı ve ortak framework hata davranışını kapsar.
- Host, middleware sırası, üretim ayarları, gövde/zaman sınırları, CORS, güvenilen proxy ve rate limit politikasını belirler.
- Servis, iş doğrulaması, yetki, ürün hata kodları ve veri sahipliğini korur.
- Gateway, yönlendirme, edge hataları ve güvenilen trace/proxy sınırından sorumludur.

CORS, cache politikaları, sayısal timeout/gövde sınırları, gateway ürünü ve auth middleware seçimi
bu belgeyle belirlenmez. Ortak HTTP paketi otomatik auth, retry, veri erişimi veya API sürümleme
kütüphanesi seçimini içermez. Çalışan endpoint'ler için OpenAPI ve in-process HTTP testleri gerekir.

İlk uygulama adımında hatalı JSON/validation, beklenmeyen exception, 404/405, 401/403,
trace kimliği, Accept içerik pazarlığı, HEAD/204, yanıt başladıktan sonraki hata ve
hassas veri sızmaması test edilir. Cursor, idempotency ve sürüm yönlendirmesi somut endpoint/gateway
çalışmalarında ayrıca uygulanır. Bu belge bu yeteneklerin hazır olduğunu iddia etmez.

## İlk uygulama durumu

[Huzstudio.AspNetCore 0.1.0](decisions/0007-aspnetcore-error-and-trace-package.md), JSON-only
Minimal API host'ları için hata/trace temelini uygular. Native validation mesajları güvenli
kataloğa eşlenemediğinde tek genel `$`/invalid hatası döner; statik alan bazlı ayrıntı açık
Validation factory'siyle üretilir. Listelenmeyen 4xx/5xx durumları korunur ve `http_error` koduyla
`urn:huzstudio:problem:http-error` türüne eşlenir.
Sürüm routing'i, cursor, idempotency, auth ve gateway bu paketle uygulanmış sayılmaz.

## Kaynaklar

- [RFC 9457 — Problem Details](https://www.rfc-editor.org/rfc/rfc9457.html)
- [W3C Trace Context](https://www.w3.org/TR/trace-context/)
- [Microsoft API tasarım rehberi](https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design)

Host güvenliği ve kaynak sınırlarının güncel kapsamı [host sözleşmesinde](host-security-performance.md)
ve [ADR-0009](decisions/0009-api-host-protection.md) kaydındadır.
