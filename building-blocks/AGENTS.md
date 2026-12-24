# Project instructions

Read `docs/codex.md` before any task. The workspace architecture and engineering
contract is linked in README.md; this repository must also build independently.
Keep changes small and explain why they exist. Do not add product business rules,
auth implementations or empty runtime packages during foundation work.
After changes, run the relevant checks, commit only task changes and push the
current branch. Never force-push or clean unrelated work with reset/revert/stash.

## C# dosya ve klasör düzeni

- Her `.cs` dosyasında tek bir adlandırılmış tip (class, record, enum, interface, struct veya delegate) bulunsun.
- İç içe yardımcı tipleri de ayrı dosyalara çıkar; dosya adı tip adıyla eşleşsin.
- `.cs` dosyalarını proje kökünde tutma; sorumluluğa göre Extensions, Middleware, Problems,
  Results, Validation, Tracing, Operations, Tests, Fixtures veya Models gibi alt klasörlere yerleştir.
- Program.cs src/Bootstrap/ altında, assembly attribute dosyaları src/Properties/ altında bulunsun.
- Test, örnek ve scriptlerin ürettiği C# fixture kaynakları da aynı yerleşim kuralını izlesin.

C# kaynak kökü her `.csproj` için kendi `src/` klasörüdür; kaynak dosyalarını
`bin/` ve `obj/` ile aynı düzeyde tutma. Örnek: `Proje/src/Problems/ProblemCatalog.cs`.
