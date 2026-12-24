# Çalışma sözleşmesi

- Önce README.md ve docs/foundation.md dosyalarını oku.
- Ürün domain modelleri, parola sistemi veya genel amaçlı Common/Helpers katmanı ekleme.
- Public API ve yeni bağımlılıklar gerekçe ve test gerektirir; depolar arası ProjectReference kullanma.
- Derleme politikasını gevşeterek bir hatayı kapatma. İstisnaları kapsam, sorumlu ve süreyle belgele.
- `python3 scripts/verify.py` altyapı davranışlarını, `python3 scripts/scan-secrets.py`
  sır kontrolünü çalıştırır. Sır taraması gerçek değerleri çıktıya basmamalıdır.
- Her görev sonunda ilgili kontrolleri çalıştır, görevin değişikliklerini commit et ve mevcut
  dalın uzak deposuna pushla. Başarısızlıkları ve doğrulanmayan kontrolleri açıkça bildir.

- Runtime paket değişikliklerinde README içindeki locked restore/build/format/test ve gerçek
  paket tüketim kontrollerini çalıştır. Gizlilik sınırları için docs/observability.md dosyasını oku.

- Ortak HTTP paketinde docs/aspnetcore.md kapsamını koru. Middleware genel bir response
  buffer veya veri temizleyici değildir; framework validation mesajlarını dışarı kopyalama.

## C# dosya ve klasör düzeni

- Her `.cs` dosyasında tek bir adlandırılmış tip (class, record, enum, interface, struct veya delegate) bulunsun.
- İç içe yardımcı tipleri de ayrı dosyalara çıkar; dosya adı tip adıyla eşleşsin.
- `.cs` dosyalarını proje kökünde tutma; sorumluluğa göre Extensions, Middleware, Problems,
  Results, Validation, Tracing, Operations, Tests, Fixtures veya Models gibi alt klasörlere yerleştir.
- Program.cs src/Bootstrap/ altında, assembly attribute dosyaları src/Properties/ altında bulunsun.
- Test, örnek ve scriptlerin ürettiği C# fixture kaynakları da aynı yerleşim kuralını izlesin.

C# kaynak kökü her `.csproj` için kendi `src/` klasörüdür; kaynak dosyalarını
`bin/` ve `obj/` ile aynı düzeyde tutma. Örnek: `Proje/src/Problems/ProblemCatalog.cs`.

- Host güvenliği/kaynak sınırı değişikliğinde docs/api-protection.md dosyasını oku;
  gerçek Kestrel smoke kontrolünü çalıştır. Timeout işbirlikçidir, kota instance düzeyindedir.
