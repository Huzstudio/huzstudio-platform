# Ortak mühendislik temeli

Durum: Başlangıç sözleşmesi, sürüm 1. Tarih: 23 Ekim 2026.

Bu sözleşme yeni .NET backend ve ortak kütüphane çalışmalarını kapsar.
Mevcut legacy ve frontend depolarına toplu değişiklik zorunluluğu getirmez.
Kurallar hedef standarttır. Building Blocks derleme/CI temelinin uygulama durumu
[ADR-0003](decisions/0003-building-blocks-build-and-ci.md) kaydındadır. İlk runtime paketi ve Free plan çalışma düzeni
[ADR-0004](decisions/0004-observability-first-package.md) kaydındadır; merkezi telemetri backend
ve paket registry yayını henüz yoktur.
Gerekçe [ADR-0002](decisions/0002-shared-engineering-foundation.md) ile kaydedilmiştir.

## Ortak kodun yeri ve kabul koşulları

Teknik altyapının hedef deposu `huzstudio-building-blocks`, yerel yolu
`src/huzstudio-building-blocks/` olarak ayrılır. Bağımsız depo oluşturulmuştur; mevcut kapsam derleme/CI temeli ve ilk Observability paketidir.
Kaynak kodu ana çalışma alanı deposuna veya Dine backend'ine yerleştirilmez.

Bir davranışın ortak pakete alınması için şu koşullar birlikte sağlanmalıdır:

- Birden fazla backend için aynı teknik sorumluluğu taşıması ve ihtiyaçlarının gösterilebilmesi.
- Girdi, çıktı, hata ve yapılandırma davranışının belgelenmesi.
- Ürün adı, iş kuralı, domain entity'si ve ürün veritabanından bağımsız olması.
- Tüketicinin yalnızca ihtiyaç duyduğu parçayı seçebilmesi ve bağımlılık maliyetinin açıklanması.
- Anlamlı davranış testleri ve kullanım örneğinin bulunması.

İlk tüketiciyle başlayan bir ortak davranış, en az iki somut kullanım senaryosuyla gerekçelendirilir.
Tek bir ürüne özgü kod, benzerliği henüz kanıtlanmamış soyutlamalar ve genel bir `Helpers`,
`Common` veya `Utils` deposu oluşturulmaz. Kısa süreli tekrar, yanlış ortak bağımlılığa tercih edilebilir.

## Paket ve bağımlılık sınırları

İhtiyaçları doğrulandığında ilk adaylar `Huzstudio.Observability` ve `Huzstudio.AspNetCore` paketleridir.
Paket sayısı önceden sabit değildir; henüz boş paket veya sınıf oluşturulmaz.

| Alan                   | Sorumluluk                                              | Dışarıda kalanlar                                            |
| ---------------------- | ------------------------------------------------------- | ------------------------------------------------------------ |
| Observability          | Log, iz ve metrik kurulumunu tutarlı hale getirmek      | Ürün iş akışları, merkezi log sunucusu ve kod kalite analizi |
| AspNetCore             | HTTP hata eşleme ve istek bağlamı gibi API davranışları | Auth sağlayıcısı, ürün endpoint'leri ve iş yetkileri         |
| Ortak build politikası | Derleme, analiz ve paket üretim kuralları               | Uygulamada çalışma zamanı bağımlılığı                        |

- Uygulama başlangıç katmanı teknik paketleri birleştirir ve yapılandırır.
- Domain kodu HTTP, log sağlayıcısı, veri erişimi veya Huzstudio altyapı paketlerine bağımlı olmaz.
- Uygulama katmanı yalnızca ihtiyaç duyduğu dar sözleşmelere bağımlı olur; altyapı ayrıntılarını taşımaz.
- Ortak paketler ürün projelerine referans vermez; paketler arası döngü yasaktır.
- Depolar arası `ProjectReference` veya kaynak dosyası kopyalama kullanılmaz. Aynı repo içinde
  testler ve paketler için açık proje referansları kullanılabilir.
- İş verisi taşıyan API/olay sözleşmeleri teknik paketlere konulmaz; ilgili servis sahibi tarafından sürümlenir.
- Ortak entity, zorunlu base controller, genel repository veya bütün uygulamaları saran özel framework kurulmaz.

Katman sınırları her küçük sorumluluk için ayrı proje açmayı gerektirmez.
Soyutlama ve tasarım kalıpları somut ihtiyaca göre eklenir. Bağımlılık kuralları anlamlı mimari
kontrollerle doğrulanır; yalnızca klasör adına veya kod satırı sayısına bakılmaz.

## C# kaynak yerleşimi

Her dosyada tek adlandırılmış tip (class, record, enum, interface, struct veya delegate) bulunur;
dosya adı tip adıyla eşleşir. İç içe yardımcı tipler de ayrı dosyalara çıkarılır.
Her `.csproj` için C# kaynak kökü kendi `src/` klasörüdür. `.cs` dosyaları bu kökün
altında sorumluluklarına göre klasörlere yerleştirilir; `bin/` ve `obj/` ile aynı düzeyde bulunmaz.
Testler ve örnekler de bu kurala tabidir. Program.cs src/Bootstrap/, assembly attribute dosyaları
src/Properties/ gibi uygun alt klasörlerde bulunur.

Gerekçe ve örnek yerleşim [ADR-0008](decisions/0008-csharp-source-layout.md) kaydındadır.

## Paket sürümleme ve dağıtım

Ortak çalışma zamanı kodu NuGet paketleri olarak dağıtılır. Paket kaynağı ve yayın yetkileri,
ilk yayın öncesi ayrı kararda seçilir. Henüz registry veya otomatik yayın yoktur.

- İlk kararlı API öncesinde `0.x` ve gerektiğinde prerelease sürümleri kullanılır.
  `0.x` değişikliklerinde de uyumsuzluklar açıkça belgelenir; uyumluluk varsayılmaz.
- Kararlı paketlerde SemVer uygulanır: uyumsuz API veya davranış değişikliği major,
  geriye uyumlu ekleme minor, uyumlu düzeltme patch gerektirir.
- Paket içeriği aynı sürümle yeniden yayımlanmaz. Her yayın kaynak commit/tag ile ilişkilendirilir.
- Her tüketici açık sürüm kullanır; floating sürüm kullanılmaz. Sürümler repo içindeki
  `Directory.Packages.props` dosyasında yönetilir.
- Güncelleme tüketici deposunda ayrı değişiklik olarak restore, build ve ilgili testlerden geçer.
- Yayın notlarında davranış değişiklikleri, desteklenen hedef framework'ler ve geçiş adımları bulunur.
- Önceki sürüme dönüşün uygunluğu değerlendirilir; güvenlik açığı olan sürüme körlemesine dönülmez.

Sürüm politikası, bütün servislerin aynı paket sürümünde çalışmasını zorunlu kılmaz.
Desteklenecek major sürüm sayısı ve kullanım dışı bırakma süresi ilk kararlı yayın öncesi belirlenir.

## Derleme ve kalite sözleşmesi

Her yeni .NET deposu kendi SDK seçimini `global.json` ile, ortak derleme ayarlarını
`Directory.Build.props/targets` ile ve kod stilini `.editorconfig` ile açıkça tanımlar.
Hedef kararlı ve desteklenen .NET sürümüdür; preview bağımlılık gerekçesiz eklenmez.

İlk çalışan CI aşağıdaki kapıları içermelidir:

| Kapı                       | Beklenen kanıt                                                                         |
| -------------------------- | -------------------------------------------------------------------------------------- |
| Restore                    | Seçilmiş SDK ve sabitlenmiş bağımlılık grafiğiyle temiz ortamda başarılı restore       |
| Release build              | Nullable ve analiz kontrolleri açık; derleyici/analiz uyarıları hata kabul edilir      |
| Format                     | Dosyaları değiştirmeden çalışan format doğrulaması                                     |
| Test                       | Ortak davranışları, hata yollarını ve önemli bağımlılık sınırlarını doğrulayan testler |
| Bağımlılık ve sır kontrolü | Doğrudan/geçişli paket açıkları ve repoya eklenen sırlar için kontrol                  |
| Paket kontrolü             | Kütüphane deposunda pack ve üretilen paketi kullanan derleme doğrulaması               |

Test bulunmaması veya atlanan kontroller tam doğrulama olarak raporlanmaz.
NuGet lock dosyası ve SDK sabitleme politikası ilk CI uygulamasında birlikte belirlenir;
CI bağımlılık grafiğini sessizce yeniden yazmamalıdır.
Sır kontrolü gerçek kimlik bilgilerini loglara basmamalıdır. Açık taramasının eşik ve istisna
politikası ilk CI'da tanımlanır; tarama çalışmazsa başarılı sayılmaz.
CI tamamlanmadan paket yayınlanmaz. Yayın izinleri PR kontrolünden ayrılır ve en az yetkiyle verilir.
Branch protection durumu ayrıca doğrulanır; workflow dosyası tek başına koruma değildir.
Kullanıcının GitHub Free kararı nedeniyle özel depoda zorunlu merge/push koruması yoktur.
İstisnanın kapsamı ve inceleme koşulu [ADR-0004](decisions/0004-observability-first-package.md) içindedir.

İstisnalar gerekçe, kapsam, sorumlu ve yeniden değerlendirme tarihiyle kaydedilir.
Kontrolü susturmak için genel warning suppression, test silme veya güvenlik kontrolünü atlama yapılmaz.
Ortak build kuralları ileride paketlenebilir; ilk aşamada küçük açık ayarlar tercih edilir,
otomatik depo senkronizasyonu kurulmaz.

## Yapılandırma ve sırlar

- Ayarlar isimlendirilmiş ve doğrulanan seçenekler üzerinden okunur; üretimde zorunlu ayar eksikse
  uygulama anlaşılır bir hatayla başlangıcı durdurur. Hata mesajına sır değeri konulmaz.
- Kaynak kodu ortam adresi, parola, token veya üretim bağlantı dizesi içermez.
- Depoda yalnızca sır içermeyen örnek yapılandırma bulunur; gerçek değerler ortam veya sır deposundan alınır.
- Ortak paket üretim adresi, exporter veya log hedefini gizlice etkinleştirmez.
  Uygulama bağımlılıkları ve dış veri aktarımını açıkça seçer.

## Gözlemlenebilirlik ve veri gizliliği

Loglar olay ayrıntılarını, trace'ler servisler arasındaki işlem akışını, metrikler toplu davranışı açıklar.
Kod kalitesi ise analiz, test ve incelemeyle değerlendirilir.
Log/trace/metrik depolama ürünü ve exporter seçimi henüz yapılmamıştır.

İlk uygulamada şu davranışlar doğrulanmalıdır:

- Yapılandırılmış alanlar ve sabit mesaj şablonları kullanılır; sır içeren serbest metin yazılmaz.
- Servis adı, sürüm ve ortam; işlem akışında trace/span kimlikleri ilişkilendirilebilir olur.
- Dış trace bağlamı yetki kanıtı sayılmaz; başlık değerleri kontrolsüz loglanmaz.
- Parola, token, cookie, Authorization başlığı, sırlar ve bağlantı dizeleri loglanmaz.
- İstek/yanıt gövdeleri, query string, e-posta ve kişisel veriler varsayılan olarak kaydedilmez.
- Kullanıcı/organizasyon referansı ancak belgelenmiş ihtiyaç, veri azaltımı ve erişim politikasıyla eklenir.
- Metrik etiketlerinde kullanıcı, organizasyon, trace kimliği veya ham URL gibi sınırsız çeşitlenen değerler kullanılmaz.
- Ham exception metni kişisel veri veya sır taşıyabilir; dış yanıta aktarılmaz ve loglara yazımı filtrelenir.
- Telemetri hedefi erişilemediğinde normal istekler kontrolsüz biçimde bloklanmaz;
  kuyruk, bellek, zaman aşımı ve örnekleme sınırları belirlenir.

Operasyon logları ile denetim kayıtları farklı sorumluluklardır. Yetki değişikliği gibi denetim
olaylarının saklama ve hata davranışı ayrıca tasarlanır; normal log örneklemesine bırakılmaz.
Üretim öncesinde saklama süresi, erişim, maskeleme, silme ve maliyet sınırları tanımlanır.
İlk paket testleri hassas örnek değerlerin çıktıda bulunmadığını da doğrular.

## Birlikte çalışma ve uygulama sırası

Her değişiklik küçük ve okunabilir tutulur. Açıklamada problem, seçilen çözüm, önemli alternatif,
kontrol sonuçları ve sınırlamalar belirtilir. Belirsiz bir soyutlama kullanıcı sorusundan önce
gerekçelendirilir; teknik terimler ve public API'ler belgelenir.

1. Bu sözleşme ve repo sınırlarını kaydet: bu değişikliğin kapsamı.
2. Building Blocks deposunu oluştur; kendi talimatları, README, SDK/derleme/analiz ayarları ve
   CI'ını ekle. Uzak repo adresi, paket kaynağı ve test aracı bu aşamada doğrulanır.
3. İlk ortak davranış olarak gözlemlenebilirlik sözleşmesini küçük bir örnek host ve testlerle uygula.
   Örnek host bir ürün veya yayınlanmış API değildir.
4. Üretilen paketi örnek tüketicide doğrula; paket yayınını ve ilk gerçek tüketici entegrasyonunu ayrı adımda yap.
5. Sonra HTTP hata sözleşmesini ve yalnızca ihtiyaç duyulan diğer ortak davranışları ekle.

Auth, frontend, Dine iş mantığı, PostgreSQL şemaları ve üretim dağıtımı bu aşamanın kapsamı dışındadır.
Bu aşamalar henüz tamamlanmış veya otomatik olarak devreye alınmış sayılmaz.

Host güvenliği ve kaynak sınırlarının güncel kapsamı [host sözleşmesinde](host-security-performance.md)
ve [ADR-0009](decisions/0009-api-host-protection.md) kaydındadır.
