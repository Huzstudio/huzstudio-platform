# ADR-0008: C# kaynak dosyalarının yerleşimi

- Durum: Kabul edildi — kullanıcının dosya ve klasör düzeni talimatı.
- Tarih: 23 Ekim 2026.

## Karar

Her `.csproj` kendi `src/` kaynak köküne sahiptir. Kaynak dosyaları bu kökün altında
sorumluluk klasörlerinde tutulur; `bin/`, `obj/` veya proje dosyasıyla aynı düzeyde bulunmaz.
Her adlandırılmış tip kendi adıyla ayrı `.cs` dosyasına yerleştirilir. Class, record, enum,
interface, struct ve delegate kapsam dahilindedir; iç içe yardımcı tipler de ayrı dosyaya çıkarılır.

```text
Huzstudio.AspNetCore/
├── Huzstudio.AspNetCore.csproj
├── packages.lock.json
├── src/
│   ├── Extensions/
│   ├── Middleware/
│   ├── Negotiation/
│   ├── Problems/
│   │   ├── ProblemCatalog.cs
│   │   ├── SafeProblemDetailsWriter.cs
│   │   └── SafeValidationProblem.cs
│   ├── Results/
│   ├── Tracing/
│   └── Validation/
│       └── ApiValidationError.cs
├── bin/
└── obj/
```

Testler, yardımcıları ve veri modelleri de proje içindeki `src/Tests`, `src/Fixtures`,
`src/Models` altında tutulur. Program.cs `src/Bootstrap/`, assembly attribute dosyaları
`src/Properties/` altındadır. Scriptlerin oluşturduğu geçici C# fixture kaynakları da bu yerleşimi izler.
SDK tarafından üretilen `bin/obj` çıktıları elle düzenlenen kaynak değildir.

## Gerekçe ve sonuçlar

Tipleri ayrı dosyalarda tutmak bulmayı ve incelemeyi kolaylaştırır. Proje bazında kaynak kökü,
üretilen build çıktıları ile kaynak kodunu ayırır. Paket public namespace/API'leri korunur;
sorumluluk klasörleri public API yeniden adlandırma gerekçesi oluşturmaz.
SDK'nın varsayılan recursive compile glob'u kullanılır; özel Compile listesi oluşturulmaz.

Building Blocks üretim, test ve örnek kaynakları bu düzene taşınmıştır. Kalıcı çalışma kuralları
ana `docs/codex.md` ve Building Blocks `AGENTS.md`/`docs/codex.md` dosyalarına eklenmiştir.
Roslyn ile 31 kaynak dosyası tek tip, dosya adı ve proje içi src yerleşimi açısından doğrulanmıştır.
Mevcut 50 C# testi, yedi altyapı kontrolü ve bağımsız paket tüketimi taşımadan sonra geçti.
[GitHub CI](https://github.com/berkayhuz/huzstudio-building-blocks/actions/runs/39985971583)
Ubuntu, macOS ve Secrets kontrollerini başarıyla tamamladı.
