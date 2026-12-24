# ADR-0007: İlk ortak HTTP hata ve trace paketi

- Durum: Kabul edildi — ADR-0006 sözleşmesinin ilk uygulaması.
- Tarih: 23 Ekim 2026.
- Kapsam: .NET 10 JSON-only Minimal API host'larında hata/trace davranışı.

## Bağlam

API sözleşmesinin hata ve izleme kurallarını her uygulamada tekrar yazmak tutarsızlık yaratır.
Framework binding/validation mesajları ve exception ayrıntıları kontrolsüz biçimde dışarı aktarılmamalıdır.
Ortak paket, gerçek uygulama/veritabanı veya auth sistemi kurulmadan HTTP seviyesinde sınanabilir.

## Karar

`huzstudio-building-blocks` deposunda `Huzstudio.AspNetCore` 0.1.0 eklendi.
Çalışma zamanı yalnızca ASP.NET Core shared framework'üne bağımlıdır; Observability ve ürün
paketlerine bağımlı değildir. TestHost ve validation NuGet paketleri yalnızca test projesindedir.

- `AddHuzstudioApi`: Native Problem Details servisi, ilk sırada güvenli writer ve catch edilebilir binding hataları.
- `UseHuzstudioApi`: Routing/auth/endpoint'lerden önce trace ve hata sınırı.
- `HuzstudioApiResults.Problem`: Güvenli ortak HTTP hata katalogu.
- `HuzstudioApiResults.Validation`: Statik alan adları ve sabit kural/mesajlar.
- `HuzstudioApiResults.Json`: Zarf eklemeyen, Accept pazarlığı yapan 200 JSON ve gövdesiz HEAD.

Writer, native Problem Details ve framework validation nesnelerini yeni güvenli bir problem
nesnesine dönüştürür. Raw detail, instance, extensions ve framework mesajları kopyalanmaz.
Native validation ayrıntıları bu ilk sürümde `$` alanında genel invalid hatasına indirgenir;
alan bazlı güvenli hata için açık Validation sonucu kullanılır. Bu kısıt belgelenmiştir.

Boş 4xx/5xx durumları standardize edilir; Allow, WWW-Authenticate ve Retry-After korunur.
Tanınmayan 4xx/5xx kodunda HTTP durumu korunur ve ortak `http_error` problem türü kullanılır.
HEAD/204 gövdesiz kalır; uygun Accept bulunmadığında hata status/trace ile boş döner.
Yanıt başladıktan sonra yeniden yazılmaz. İptal, sentetik 500 olarak dönüştürülmez.
Beklenmeyen hatanın paket logu yalnızca sabit mesaj, status ve trace kimliği içerir.

## Sınırlar ve alternatifler

- Genel response buffering: Keyfi gövdeleri yeniden yazmak bellek ve protokol riskleri yaratır;
  seçilmedi. Manuel yazılmış ve başlamış gövdeler endpoint/host sorumluluğundadır.
- Framework mesajlarını olduğu gibi aktarmak: Hatalı değerler ve dinamik alan yolları sızabilir;
  güvenli katalog tercih edildi. Bunun bedeli native validation ayrıntılarının azalmasıdır.
- İlk sürümde MVC/controller desteği: Ayrı formatter/model-binding yolları gerektirir;
  Minimal API kapsamı seçildi. Bu karar bütün gelecekteki host'ların controller kullanmasını yasaklamaz.
- Kendi hata framework'ünü kurmak: Native IProblemDetailsService/IProblemDetailsWriter kullanıldı;
  işletim ve auth davranışları ortak pakete taşınmadı.

Keyfi Results.Ok/Json başarılarının Accept davranışı değiştirilmez; helper veya sözleşmeyle
HTTP testinden geçirilmiş eşdeğeri gerekir. OpenAPI response metadata'sı endpoint'te açıkça tanımlanır.
Paket bir genel log temizleyici değildir; framework/host loglarının gizliliği ayrıca yönetilir.
Cookie redirect veya auth sağlayıcısı kurulmaz. Test auth handler yalnızca fixture'dır.

Detaylı kullanım ve sınırlamalar:
[aspnetcore.md](https://github.com/berkayhuz/huzstudio-building-blocks/blob/main/docs/aspnetcore.md).

## Kabul kanıtları

- 38 in-process HTTP/registration testi; bozuk JSON/binding, açık ve native/otomatik validation,
  status eşlemeleri, auth challenge/forbid, traceparent ve X-Trace-Id, Accept/q=0,
  HEAD/204, started response, iptal ve paket log gizliliği.
- Önceki 12 Observability davranış testi ve yedi altyapı kontrolü.
- Locked restore, uyarısız Release build, format ve sır kontrolü.
- Her iki gerçek nupkg'nin bağımsız tüketicilerde çalıştırılması; HTTP paketi için TestServer isteği.

[GitHub CI çalışması](https://github.com/berkayhuz/huzstudio-building-blocks/actions/runs/39984516337)
Ubuntu ve macOS foundation kontrolleri ile Secrets kontrolünü başarıyla tamamladı.
Paket registry'ye yayımlanmaz.
GitHub Free ve zorunlu branch protection istisnası ADR-0004'teki haliyle devam eder.

## Sonraki adım

Platform API host iskeleti: kendi repo/talimat/CI düzeni, doğrulanan yapılandırma, sağlık kontrolleri
ve iki ortak paketin açık entegrasyonu. İlk gerçek endpoint için OpenAPI ve host seviyesinde
HTTP kabul testleri gerekir. Auth, PostgreSQL şeması, gateway, cursor/idempotency ve frontend
bu paketin kapsamına dahil edilmez.
