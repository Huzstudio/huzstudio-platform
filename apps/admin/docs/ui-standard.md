# Huzstudio admin UI standardı

Durum: Zorunlu. Kapsam: huzstudio-admin deposundaki bütün ekranlar, ortak bileşenler ve UI testleri.
Her ajan UI değişikliğinden **önce bu belgenin tamamını okumalı**, mevcut ortak bileşenleri
incelemeli ve değişikliğini bu standarda göre doğrulamalıdır. Kullanıcının açık yeni tercihi
standardı değiştiriyorsa belge de aynı görevde güncellenir. Kendi başına yeni görsel dil üretme.

## 1. Görsel referans ve sahiplik

Referans **Cloudflare dashboard** ve resmi **Kumo** tasarım sistemidir. Sadece Kumo düğmeleri
kullanmak yeterli değildir; sayfa düzeni, yoğunluk, tipografi, yüzeyler ve etkileşimler de resmi
kalıpları izler. Uygulamanın adı Huzstudio'dur; Cloudflare logosu, ürün adları ve gerçekte olmayan
özellikler kopyalanmaz. Özel pazarlama/hero tasarımı, dekoratif ikon kutuları, yeni renk paleti,
gereksiz büyük özet kartları ve bölünmüş login ekranı oluşturma.

Görünümün sahibi ortak bileşenler/Kumo, iş akışının sahibi features/, HTTP doğrulamasının sahibi
lib/contracts/, BFF güven sınırının sahibi lib/server/ dizinidir. Aynı görünümü sayfalarda tekrar
üretmek yerine mevcut bileşeni kullan. Bileşen başına ayrı dosya ve src/ sorumluluk klasörleri korunur.

## 2. Kullanılacak bileşenler

| İhtiyaç            | Standart                                                                                   |
| ------------------ | ------------------------------------------------------------------------------------------ |
| Uygulama çerçevesi | PanelShell + PanelHeader; ince global üst çubuk, Huzstudio kimliği ve hesap menüsü         |
| Navigasyon         | Kumo Sidebar; izinli gruplar, aktif sayfa, daraltma ve mobil dialog davranışı              |
| Sayfa başlığı      | PageHeading → resmi Kumo PageHeader; breadcrumb, başlık, kısa açıklama ve birincil aksiyon |
| Sayfa içeriği      | Resmi ResourceListPage düzeni; sınırlı içerik genişliği ve responsive boşluklar            |
| Yüzey              | Kumo LayerCard; gerektiğinde Secondary/Primary katmanları; kartları birbirinin içine yığma |
| Liste              | DataTable → Kumo Table; CursorPager ve gerçek API cursor bilgisi                           |
| Eylem              | Kumo Button / LinkButton; gezinme Next.js LinkProvider ile                                 |
| Form               | Kumo Input, Checkbox ve uygun resmi form bileşeni; görünür etiket ve açıklama              |
| Seçenek menüsü     | Kumo DropdownMenu; klavye ve seçili durum desteği                                          |
| Kritik işlem       | ConfirmAction → Kumo Dialog; açık sonuç açıklaması, vazgeç ve onay                         |
| Durum              | Kumo Badge ve semantik Feedback/DataState; renk dışında anlaşılır metin                    |
| İkon               | @phosphor-icons/react; tutarlı boyut ve erişilebilir ad                                    |

Kumo'da karşılığı olan bir kontrolü ham HTML/CSS ile yeniden tasarlama. Blokların kökeni ve MIT
lisansı src/components/kumo/ altında korunur. Yeni CLI kurulumu mevcut blok uyarlamalarını
incelemeden üzerine yazmamalıdır. Kullanılmayan örnek/test dosyaları veya bileşen bağımlılığı ekleme.

## 3. Renk ve yüzeyler

- Yalnız Kumo semantik tokenları: bg-kumo-base/canvas/elevated/tint, text-kumo-default/subtle/link,
  border-kumo-line/hairline ve durum tokenları. Tokenı istediğin renge göre değil, göreve göre seç.
- Sabit hex/RGB, ham Tailwind renkleri (blue/slate/white/black vb.), `dark:` varyantları ve her
  sayfaya ayrı koyu tema paleti yasaktır. Kumo'nun kendi paket kaynakları bu uygulama kuralının dışındadır.
- Kumo varsayılan radius/ring/shadow davranışını koru. Çift çerçeve, gölgeyle kalın border,
  dekoratif gradient veya hover renk geçişi ekleme. Hover durumları hızlı ve belirgin olmalıdır.
- Portal menü/dialog renkleri de html üzerindeki ortak temadan gelir; body/app için bağımsız tema koyma.

## 4. Tipografi ve yerleşim

İçerik, veri, buton ve açıklamalar14px;16px ve üzeri başlıklar/alt başlıklar içindir. Kumo font
ailesi/tokenları kullanılır; harici font gereksiz yere indirilmez. Başlıklar cümle düzeninde,
font-semibold; satır içi vurgu font-medium. `font-bold`, tümü büyük başlık ve tracking değişikliği yoktur.
Kimlik/izin gibi teknik kısa değerler gerektiğinde küçük monospace olabilir.

Bağlantılı metinleri birbirine yakın tut; boşluğu resmi blokların ölçeğinden seç. İç içe köşe
yarıçapları uyumlu olmalıdır. Metin ve ikon ilk satıra optik olarak hizalanır. Büyük boş alanları
uydurma metrik, tanıtım kartı veya çalışmayan düğmeyle doldurma.

## 5. Tema sözleşmesi

Üç tercih vardır: **Açık / Koyu / Sistem**. Varsayılan Sistem'dir. Panelde Hesabım → Görünüm,
giriş/kurtarma ekranlarında Görünüm menüsü kullanılır. Seçenekler Kumo radio menu item ile
sunulur; seçili seçenek hem görsel hem aria-checked ile anlaşılır.

- Tek tercih kaynağı: host-only `huzstudio-admin-theme` cookie; Path=/, SameSite=Strict,
  Max-Age bir yıl ve HTTPS'te Secure. Bu hassas olmayan tarayıcı tercihidir, hesap profili değildir.
  Aynı tarayıcının yeni sayfa/sekmesinde ve yeniden açılmasında korunur; cihazlar arasında eşitlenmez.
- Cookie yalnız light/dark/system değerlerini kabul eder; eksik/bozuk değer Sistem'e döner.
  Bu cookie backend API'lerine aktarılmaz; token veya kullanıcı bilgisi içermez.
- ThemeProvider ve lib/theme/preference merkezi sahibidir. Sayfalar kendi tema state'ini,
  localStorage anahtarını veya CSS override'ını oluşturamaz.
- Kumo html `data-mode=light|dark` ile çalışır. `data-theme-preference` kullanıcı seçimini,
  `data-mode` o an çözülen görünümü tutar. Sistem, prefers-color-scheme değişimini açık sayfada izler.
  Açık/Koyu OS değişiminden etkilenmez. Kumo renkleri otomatik uyarlanır.
- SSR cookie'den tercihi okur. Sistem çözümlemesi sabit, CSP nonce taşıyan küçük head script'iyle
  ilk boyamadan önce yapılır; kullanıcı verisi JavaScript'e interpolasyonla eklenmez.
  Açılışta tema parlamasını çözmek için tüm sayfayı saklama, CSP'yi gevşetme veya hydration hatalarını
  genel olarak susturma. Yalnız html tema attribute'ları için bilinçli hydration istisnası vardır.
- Tema bütün ekranlar, hata/boş/yükleniyor durumları, menüler ve dialoglarda birlikte geçerlidir.

## 6. Etkileşim, erişilebilirlik ve mobil

Her form kontrolünün etiketi vardır; placeholder etiket yerine geçmez. İkon-only düğmelerde
anlamlı aria-label bulunur. Klavye odağı görünür kalır; gereksiz tabIndex ve outline kaldırma yoktur.
Başlık hiyerarşisi, tablo başlıkları, status/alert duyuruları ve seçili menü durumları korunur.

Mobilde Kumo sidebar/dialog'un odak kilidi, Escape ve tetikleyiciye odak iadesi kullanılır.
Özel backdrop/odak yönetimi yazma. Menüler ekran dışına taşmamalı; sayfa yatay taşmamalı,
geniş tablolar kendi kapsayıcısında kaymalıdır. Dialogları koşullu mount etmek yerine open ile yönet.
Kritik işlemlerde `window.confirm/alert` yerine Kumo onayı kullan; iptal API çağırmamalıdır.
Kumo'nun reduced-motion davranışını bozma ve gereksiz animasyon ekleme.

## 7. Veri, akış ve güvenlik

UI yetki kontrolünün yerine geçmez; gerçek izin, sürüm koşulu ve işlem sahibi backend'dir.
Sadece izinli navigasyon/aksiyonlar gösterilir. Çalışmayan destek/ürün düğmesi, fake kullanıcı,
metrik veya toplam kayıt sayısı ekleme. Hazır olmayan özellik açıkça planlandı olarak belirtilir.
Kullanıcı, yönetici ve ürün kimlik alanları görünümde de birbirine karıştırılmaz.

Her asenkron ekranda yükleniyor, boş, hata ve tekrar deneme durumu düşünülür. Başarısız işlem
başarılı gösterilmez;412 güncel veriyle tekrar deneme ister,401 yeniden girişe yönlendirir,
403 yetkisizliği bildirir. Mutasyon sürerken tekrarlı gönderim engellenir. API hatası/body, cookie,
parola ve doğrulama kodu logda veya kullanıcı mesajında gösterilmez.

Metinler Türkçedir; API izin kodları gibi teknik tanımlayıcılar gerektiğinde özgün kalır.
İlgisiz backend iş kuralı veya yeni yetki bir tasarım düzeltmesine gizlice eklenmez.

## 8. Her UI görevinin kabul ölçütleri

1. Bu standardı, docs/codex.md ve ilgili mevcut ortak bileşenleri oku; resmi Kumo örneğini incele.
2. En küçük doğru ortak bileşen değişikliğini yap; yeni görsel varyant icat etme.
3. Lint, tür, format, ilgili test ve production build kontrollerini çalıştır. Yeni bağımlılıkta audit yap.
4. Değişen görünümü açık/koyu ve Sistem seçeneklerinde; masaüstü/mobilde görsel olarak incele.
   Form/menü/dialog değiştiyse klavye odağı/Escape ve hata/disabled durumunu da doğrula.
5. Tema değişikliğinde yenileme/yeniden ziyaret, OS değişimi, bozuk tercih ve ilk boyama/CSP
   testlerini çalıştır. Auth/yönetim akışı değiştiyse gerçek backend browser testini de çalıştır.
6. Görsel sonucu screenshot ile kontrol et; uygulanmayan/test edilmeyen kapsamı açıkça belirt.
7. İlgili belgeleri güncelle, görevin değişikliklerini commit ve push et; ilgisiz işleri dahil etme.

Kaynaklar: [Kumo renk/tema](https://kumo-ui.com/colors/),
[Sidebar](https://kumo-ui.com/components/sidebar/),
[PageHeader](https://kumo-ui.com/blocks/page-header/),
[Kumo tasarım rehberi](https://kumo-ui.com/skill/).

## 9. Global gezinme hizası

Navbar 56px yüksekliğindedir. Huzstudio işareti ve oturumdaki yönetici hesabı sidebar
genişliğindeki sol hücrede, hesap menüsü sağda yer alır. Sidebar navbarın altında başlar;
ikinci bir hesap başlığı eklenmez. Menü bağlantıları normal ağırlıktadır; aktif sayfa Kumo
yüzeyiyle belirtilir. Mobil menü navbar tetikleyicisinden açılır.
