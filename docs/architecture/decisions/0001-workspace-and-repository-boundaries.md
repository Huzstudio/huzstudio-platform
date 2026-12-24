# ADR-0001: Çalışma alanı deposu ve bağımsız repo sınırları

- Durum: Kabul edildi — mevcut bağımsız repo düzeninin korunması.
- Tarih: 23 Ekim 2026.
- Kapsam: Ana çalışma alanı ve ürün/platform sorumlulukları.

## Bağlam

Huzstudio birden fazla uygulamayı barındıracaktır. Ortak kimlik ve organizasyon yetenekleri
ürünlerden bağımsız olmalıdır. Mevcut `src/` içeriği bağımsız Git depolarından oluşur ve
ana deponun sürüm kontrolü dışındadır. Dine legacy ve yeni backend iskeleti korunacaktır.

## Karar

`huzstudio` deposu mimari sözleşmelerin, repo envanterinin ve ürünler arası kararların kaynağıdır.
Uygulama kaynak kodu bağımsız depolarda kalır. `src/`, bu depoların yerel checkout alanıdır.
Ortak backend için hedef repo adı `huzstudio-platform` olarak ayrılır; henüz oluşturulmaz.
Kimlik ve organizasyon alanları platformun, ürün iş kuralları ilgili ürünün sorumluluğundadır.

Repo sınırı ayrı çalıştırılacak servis sayısını belirlemez. Servis ayrıştırması ve teknoloji
seçimleri sonraki kararlarla yapılır. Ana depoda ürünler arası tek solution veya build zinciri kurulmaz.

## Değerlendirilen alternatifler

- **Tüm kaynakları ana depoya almak:** Tek checkout ve birlikte değişiklik avantajı sağlar;
  mevcut repo düzenini, CI sahipliğini ve sürüm yönetimini değiştirmeyi gerektirir. Şimdi seçilmedi.
- **Ortak platformu Dine backend'inde tutmak:** Başlangıçta daha az repo gerektirir;
  diğer ürünlerin ortak yetenekler için Dine'a bağımlı olmasına yol açar. Seçilmedi.
- **Her mantıksal alan için hemen ayrı repo açmak:** Bağımsızlık sağlar; henüz doğrulanmamış
  sınırlar için erken repo, sürüm ve işletim yükü yaratır. Şimdi seçilmedi.

## Sonuçlar

Ana deponun klonlanması uygulamaları getirmez; gerekli depolar ayrıca klonlanır.
Ortak değişiklikler birden fazla commit/PR gerektirebilir; sözleşmeler ve uyumluluk açık yönetilir.
Ana deponun CI/kontrolleri alt depoların geçtiği anlamına gelmez. Her depo kendi kontrollerinden sorumludur.
Yeni platform deposunun açılması, kimlik sağlayıcısının seçilmesi veya Dine geçişi bu kayıtla yapılmış sayılmaz.

## Doğrulama ölçütleri

- Ana depoda ürün kaynak kodu veya embedded Git deposu izlenmez; `src/` Git dışında kalır.
- Mevcut ürün depolarının dosyaları ve uzak depo ayarları bu düzenlemeyle değişmez.
- README, mevcut checkout'ları planlanan klasörlerden ayırır.
- Ortak platform ile ürünlerin veri ve erişim sorumlulukları mimari sözleşmede tanımlıdır.
