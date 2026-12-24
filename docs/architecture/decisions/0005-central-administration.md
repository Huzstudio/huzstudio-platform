# ADR-0005: Merkezi Huzstudio yönetim paneli

- Durum: Kabul edildi — kullanıcı tarafından belirtilen merkezi yönetim hedefi.
- Kimlik paylaşımı maddesinin yerine [ADR-0012](0012-identity-realm-separation.md) geçti; diğer hükümler geçerlidir.
- Tarih: 23 Ekim 2026.
- Kapsam: Alan adı, sorumluluk ve güven sınırları; uygulama geliştirmesi içermez.

## Bağlam

Huzstudio sahibi, platformun ve Dine/Stay gibi bütün alt uygulamaların durumunu tek noktadan
izlemek ve yönetmek istemektedir. Yönetim adresi `admin.huzstudio.com` olacaktır.
Mevcut öncelik backend ve ortak altyapıdır; bu karar frontend veya auth geliştirmesini başlatmaz.

## Karar

`admin.huzstudio.com`, Huzstudio işletmecisinin merkezi yönetim arayüzüdür.
Hedef repo/klasör adı `huzstudio-admin`, yerel yol `src/huzstudio-admin/` olarak ayrılır.
Henüz repo, klasör, DNS, endpoint veya arayüz oluşturulmaz.

Merkezi panelin hedef kapsamı aşağıdadır. Özellikler ilgili backend yeteneği hazır olduğunda,
ayrı kullanım senaryoları ve izinlerle aşamalı olarak eklenir.

| Alan            | Hedef görünürlük ve kontrol                                                             |
| --------------- | --------------------------------------------------------------------------------------- |
| Platform        | Kullanıcılar, organizasyonlar, üyelikler, ürün erişimleri ve platform ayarları          |
| Ürünler         | Dine, Stay ve sonraki ürünlerin durumu; ürünlere ait izinli yönetim işlemleri           |
| Operasyon       | Servis sağlığı, hata/süre metrikleri ve ilgili log/trace kayıtlarına kontrollü erişim   |
| Denetim         | Yönetim işlemlerinin kim tarafından, hangi kapsamda ve ne zaman yapıldığının takibi     |
| Ticari süreçler | İleride tanımlanırsa abonelik ve kullanım bilgilerinin ilgili sistem üzerinden yönetimi |

Bu kapsam, bütün verilerin kopyalandığı veya bütün iş kurallarının taşındığı tek backend gerektirmez.
Panel `api.huzstudio.com` üzerinden sahip servislerin yönetim sözleşmelerini kullanır.
Okuma birleştirme/BFF veya ayrı bir yönetim API katmanı gereksinimi ileride kararlaştırılır.
`/admin` gibi yeni bir API öneki bu kararla kesinleştirilmez.

## Yetki ve veri sınırları

- Platform yöneticisi, müşteri organizasyonundaki owner/admin rolünden ayrıdır.
  Dine'da restoran yöneticisi olmak merkezi Huzstudio yönetimine erişim vermez.
- Aynı merkezi kimlik kullanılabilir; admin erişimi ve hassas işlem izinleri backend'de ayrıca doğrulanır.
- Görüntüleme ve değiştirme yetkileri ayrılır. Panelde bir kontrolün gizlenmesi güvenlik kontrolü sayılmaz.
- Ürün verisinin ve değişikliğinin sahibi ilgili servistir. Panel diğer servislerin veritabanlarına
  doğrudan bağlanmaz; ortak süper-kullanıcı veritabanı hesabı üzerinden işlem yapmaz.
- Organizasyonlar arası yönetim işlemleri açık platform izni, hedef organizasyon ve denetim gerektirir;
  standart müşteri API'sindeki izolasyon kuralı sessizce devre dışı bırakılmaz.
- Yönetim işlemleri aktör, eylem, hedef/kapsam, zaman ve sonuç bilgisiyle denetlenebilir olmalıdır.
  Kayıtların saklama ve yazma hatası davranışı, ilgili yazma işlemi uygulanmadan önce tasarlanır.
- Parolalar, token'lar ve sırlar görüntüleme kapsamı değildir. Hassas müşteri verileri için
  gereklilik ve erişim izni ayrıca belirlenir; merkezi panel olmak sınırsız ham veri erişimi anlamına gelmez.
- Log/trace görüntüleme yetkisi telemetri sisteminin erişim sınırlarını da korur.
  Observability paketi denetim kaydı sistemi veya panel veri kaynağı olarak tek başına yeterli değildir.

Admin oturumu, MFA, rol atama/iptal, kritik işlemlerin yeniden doğrulanması ve onay akışları
kimlik/güvenlik tasarımında netleştirilir. Kullanıcı adına oturum açma (impersonation), keyfi SQL,
keyfi komut çalıştırma ve altyapı sağlayıcısının tüm kontrolünü panele taşıma bu kararla yetkilendirilmez.

## Alternatifler ve sonuçlar

- Yönetimi yalnızca ürün panellerinde tutmak merkezi görünürlüğü karşılamaz. Ürün panelleri kendi
  kullanıcılarına hizmet etmeye devam eder; merkezi Huzstudio panelinin ayrı sorumluluğu vardır.
- Panelden tüm veritabanlarına erişmek veri sahipliğini ve kontrol noktalarını bozar; seçilmedi.
- Tek merkezden yönetim operatör deneyimini sadeleştirir, ancak geniş etki alanı yaratır.
  Bu yüzden izinler ve denetim, yönetim endpoint'leriyle birlikte tasarlanmalıdır.

## Açık kararlar ve doğrulama

İlk admin kullanım senaryoları, izin matrisi, servis yönetim API'leri, birleşik raporlama ihtiyacı,
telemetri okuma katmanı ve denetim altyapısı henüz tasarlanmamıştır.
Sonraki backend tasarımları normal müşteri işlemleriyle platform yönetimini açıkça ayırmalıdır.
Ürün bazlı iş kuralları ve kullanıcı veri izolasyonu korunmalıdır.

Bu değişikliğin doğrulaması belge bağlantıları, format ve mimari tutarlılık kontrolüdür.
Çalışan admin paneli veya yönetim API'si teslim edilmiş değildir.
