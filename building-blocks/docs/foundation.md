# Derleme ve CI temeli

## Seçimler ve nedenleri

SDK tam olarak 10.0.405'ye sabitlenir; NuGet graph'ını etkileyebilen SDK değişikliği
kontrollü yapılır. Paketler eklendiğinde `packages.lock.json` dosyaları commit edilir.
CI `--locked-mode` kullanır; lock güncellemesi yalnızca yerelde, açıklanmış bir bağımlılık
veya SDK değişikliğiyle yapılır. Merkezi sürümler ve lock dosyaları farklı sorumluluk taşır.

.NET 10 nullable ve analiz kuralları açıktır; derleyici ve analiz uyarıları hatadır.
NuGet audit doğrudan ve geçişli paketlerde low dahil tüm önem derecelerini engeller.
NU1900/NU1905 de hatadır; audit verisi alınamıyorsa başarılı güvenlik kontrolü raporlanmaz.
Genel suppression yoktur. İstisna gerekirse kapsam, neden, sorumlu ve bitiş tarihiyle incelenir.

Derleme politikası entegrasyon testleri Python standart `unittest` kütüphanesini kullanır.
İlk C# paketiyle davranış testleri için MSTest 4.5.1 ve VSTest tabanlı .NET Test SDK 18.11.0 seçilmiştir.
MSTest, .NET test araçlarıyla doğrudan uyumlu ve bu dar test kapsamı için yeterlidir. Testler gerçek .NET alt süreçleriyle pozitif ve negatif
entegrasyon senaryoları çalıştırır. Paket sürümleri merkezi yönetilir; fixture araçlarıyla uygulama testleri farklı sorumluluk taşır.

## Neler doğrulanır?

`verify.py`, `artifacts/` altında izole geçici projeler oluşturur ve sonunda temizler:

- Merkezi ayarların gerçek MSBuild değerlendirmesinde etkin olduğunu kontrol eder.
- Geçerli C# kodunu Release olarak derler ve formatını doğrular.
- Nullability ihlalinin ve kullanılmayan değişken uyarısının build'i durdurduğunu doğrular.
- Paket referansı değiştiğinde locked restore'un NU1004 ile durduğunu doğrular.
- Bilinen güvenlik açığı bulunan Newtonsoft.Json 9.0.1 sürümünün restore işleminin NU1903
  ile durduğunu doğrular. Bu paket yalnızca geçici fixture içinde indirilir, çalıştırılmaz
  veya üretilen pakete eklenmez. Denetim kaynağına ağ erişimi gerekir.
- NU1900–NU1905 hata politikasını gerçek MSBuild property değerlendirmesinde kontrol eder.
- Geçici bir probe paketi üretip ayrı tüketicide restore/derleme yapar; tüketici kendi build
  ayarlarıyla çalışır. Bu probe Huzstudio paketi değildir ve yayınlanmaz.

Test fixture'larında ilk lock dosyası geçici olarak üretilir, ardından locked restore çalıştırılır.
Bu istisna yalnızca geçici fixture'lar içindir; kalıcı paketlerde lock dosyaları repoda bulunacaktır.
Boş solution build'i başarı kanıtı sayılmaz. Solution artık Observability, AspNetCore, MSTest ve örnek host
projelerini içerir. CI locked restore, Release build, format ve davranış testlerini çalıştırır.
`verify-package.py` her iki gerçek nupkg dosyasını bağımsız tüketicilerde restore edip çalıştırır;
HTTP paketi TestServer isteğiyle de doğrulanır.
Public API için sürümler arası binary compatibility kontrolü henüz yoktur; ilk kararlı yayın öncesi değerlendirilir.

## Sır kontrolü

`scan-secrets.py` sabit sürüm ve checksum ile Gitleaks kurar; tam Git geçmişini ve çalışma
ağacını redaction açık şekilde tarar. İndirme/checksum/tarama hatası pipeline'ı durdurur.
CI tüm geçmişi checkout eder. Pattern tabanlı tarama her sırrı bulma garantisi değildir;
gerçek sırlar repoya veya CI çıktısına hiçbir zaman yazılmamalıdır.
Bulgu için otomatik allowlist eklenmez. Gerçek sır sızmışsa önce iptal/rotasyon yapılır.
Tarayıcının hassas veriyi maskelemesi ayrıca sentetik bir fixture ile sınanır.

## Pipeline ve izinler

CI: `ubuntu-24.04` ve `macos-15` üzerinde foundation kontrolleri, Linux üzerinde secrets kontrolü.
Tetikleyiciler PR, main push, haftalık ve elle çalıştırmadır. GitHub Actions salt okuma izniyle
çalışır, kullanılan action'lar commit SHA ile sabitlenir; PR kodu sır veya yayın yetkisi almaz.
Paket yalnızca yerel smoke kontrolü için üretilir; NuGet yayını yapılmaz. Lisans/yayın politikası registry seçimiyle belirlenecektir.

Branch protection ve zorunlu kontroller workflow'dan ayrı GitHub ayarlarıdır.
Kullanıcı GitHub Free planında kalmayı seçmiştir. Özel depoda branch protection
etkin değildir; ücretli plana geçiş veya depoyu public yapma bu çalışmanın kapsamı dışındadır.
CI'ın yeşil olması tek başına merge/push koruması değildir. İnceleme ve başarılı CI sonuçları
çalışma kuralıdır, GitHub tarafından zorunlu kılınmış kontrol değildir.

## İnceleme sırası

Önce `global.json`, ardından `Directory.Build.props`, `Directory.Build.targets`, `NuGet.Config`,
sonra `scripts/verify.py` ve CI workflow'unu okuyun. Her dosya tek bir sorumluluk taşır.

## C# kaynak düzeni

Her adlandırılmış tip kendi adıyla ayrı `.cs` dosyasında tutulur; iç içe yardımcı tipler de
ayrı dosyaya çıkarılır. Proje kökünde `.cs` bulunmaz. Üretim kaynakları sorumluluğa göre
Extensions, Middleware, Problems, Results, Validation, Tracing ve Operations altında;
testler Tests, yardımcıları Fixtures, veri modelleri Models altında düzenlenir.
Program.cs src/Bootstrap/, assembly attribute dosyaları src/Properties/ altındadır.

Bu düzen runtime public namespace ve API'leri değiştirmeden uygulanır.

C# kaynak kökü her `.csproj` için kendi `src/` klasörüdür; kaynak dosyalarını
`bin/` ve `obj/` ile aynı düzeyde tutma. Örnek: `Proje/src/Problems/ProblemCatalog.cs`.

## HTTP kaynak kontrolü

[Koruma profili](api-protection.md) için `python3 scripts/verify-http-load.py` gerçek loopback Kestrel
üzerinde sınırlı trafik ve başlık sınırı kontrolüdür; benchmark veya üretim SLO kanıtı değildir.
CI bunu Linux ve macOS üzerinde çalıştırır.
