# ADR-0003: Building Blocks derleme ve CI temeli

- Durum: Kabul edildi — ADR-0002 uygulamasının ilk adımı.
- Tarih: 23 Ekim 2026.
- Kapsam: Ortak teknik deponun kurulumu; runtime paketi veya auth geliştirmesi içermez.

## Bağlam

Ortak paketlerden önce, derleme ve güvenlik kurallarının gerçekten çalıştığı doğrulanmalıdır.
Henüz runtime davranışı bulunmadığından boş kütüphaneler ve anlamsız birim testleri eklenmez.

## Karar

Özel [huzstudio-building-blocks](https://github.com/berkayhuz/huzstudio-building-blocks) deposu
`src/huzstudio-building-blocks/` altında oluşturuldu. .NET SDK tam olarak 10.0.402'ye sabitlendi;
roll-forward kapalıdır. Kalıcı projeler eklendiğinde NuGet lock dosyaları commit edilir ve CI
locked restore kullanır. Nullable, deterministik derleme, .NET 10 analizleri ve warnings-as-errors açıktır.
NuGet Audit tüm doğrudan/geçişli bağımlılıkları low dahil tarar; NU1900–NU1905 hatadır.

GitHub Actions, Ubuntu 24.04 ve macOS 15 üzerinde derleme politikası entegrasyon testlerini çalıştırır.
Bu aşamanın test aracı Python 3.11+ standart unittest kütüphanesidir; .NET CLI üzerinden gerçek
geçici projeler derlenir. C# davranış testleri için framework ilk runtime paketiyle seçilecektir.

CI PR, main push, haftalık ve elle tetiklenir. Action'lar commit SHA ile sabittir,
yetki contents:read ile sınırlıdır. Gitleaks 8.30.1 resmi binary'si sabit SHA-256 ile doğrulanır;
Git geçmişi ve çalışma ağacı redaction açık taranır. Hata veya bulgu kontrolü durdurur.

NuGet.org şu anda dış bağımlılık ve audit kaynağıdır. Huzstudio paketlerinin registry/yayın
kararı ilk gerçek paket yayınından önce verilecektir; boş paket veya yayın kimliği oluşturulmadı.

## Alternatifler

- Boş solution build'ini doğrulama saymak: Politikanın hatalı kodu durdurduğunu kanıtlamaz.
- Şimdiden xUnit/MSTest eklemek: Ortada C# davranışı yokken gereksiz paket bağımlılığı yaratır.
  İlk runtime paketi için yeniden değerlendirilecektir.
- SDK yama geçişini otomatik bırakmak: NuGet graph'ı değişebilir; SDK ve lock değişiklikleri
  aynı incelemede yönetilebilsin diye tam sürüm seçildi.
- Hemen registry ve publish pipeline kurmak: Henüz yayınlanacak paket veya lisans politikası yoktur;
  ilk paket aşamasına bırakıldı.

## Kanıt ve sınırlamalar

Yerelde Python 3.11 ile yedi altyapı entegrasyon testi geçti. Pozitif derleme/format, nullable ve
derleyici uyarısı hataları, locked restore reddi, bilinen açık nedeniyle restore reddi, gerçek MSBuild
property değerlendirmesi ve geçici paketin bağımsız tüketicide çalışması doğrulandı.
Gitleaks algılama/redaction self-check'i, Git geçmişi ve çalışma ağacı taraması geçti.
GitHub üzerinde [ilk CI çalışması](https://github.com/berkayhuz/huzstudio-building-blocks/actions/runs/39979051886)
Ubuntu ve macOS foundation kontrolleri ile Secrets kontrolünü başarıyla tamamladı.
Bunlar runtime paket testlerinin veya üretim güvenliği doğrulamasının yerine geçmez.

Branch protection kurulumu GitHub API tarafından 403 ile reddedildi: özel depoda bu özellik için
GitHub Pro planı veya uygun bir organizasyon planı gerekiyor. Depo özel tutuldu.
CI çalışsa da merge/push için zorunlu koruma henüz etkin değildir; plan değiştiğinde üç kontrol
zorunlu yapılmalıdır: `Foundation (ubuntu-24.04)`, `Foundation (macos-15)`, `Secrets`.

## Sonraki adım

Gözlemlenebilirlik paketinin somut kullanım senaryolarını, public API'sini ve gizlilik testlerini
tasarlamak. İlk gerçek projeyle solution restore/build/test/pack kontrolleri pipeline'a eklenir.
NuGet yayın kaynağı, paket lisansı, bağımlılık güncelleme düzeni ve koruma kısıtı ilk yayın öncesi çözülür.
