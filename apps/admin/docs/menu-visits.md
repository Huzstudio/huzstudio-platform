# Menü ziyaretleri

`/dine/visits` yalnız `products.dine.visits.read` izniyle açılır. Menü ziyaretleri
ayrıntıları son 30 günlük zaman, işletme/domain, menü, anonim ziyaretçi kodu, aynı
ziyaretçinin 30 günlük tekrar sayısı ve cihaz/tarayıcı/sistemi gösterir. IP adresi
ziyaret olayına eklenmez, saklanmaz veya listelenmez.
Zamanlar açıkça İstanbul saatindedir. Tarayıcıdan gelen cihaz sınıfı tahmindir.
Anonim kod kişi kimliği değildir; çerez silme veya farklı cihaz yeni kod oluşturur.

Ana görünümde yalnız menüler listelenir: son ziyaret tarihi (İstanbul), menü adı ve
son 30 gündeki farklı anonim ziyaretçi sayısı. Son ziyaret tarihi de 30 günlük
saklama penceresinden hesaplanır; kayıt kalmadığında “Son 30 günde ziyaret yok”
gösterilir. Menü adına tıklayınca restaurantId ve menuId ile sınırlanan mevcut
ziyaret ayrıntıları açılır. “Menülere dön” özetin filtre ve sayfasını korur.
Kalıcı görüntülenme sayacı API'de saklanmaya devam eder; ziyaretçi sayısı olarak gösterilmez.
İşletme domaini/menü adı, ayrıntılarda tarih ve anonim kod ile filtrelenir.
Kod düğmesi seçili menüde aynı ziyaretçinin kayıtlarını açar.
API cursor'ıyla sayfalama, boş/hata/yeniden deneme ortak Kumo bileşenlerini kullanır.
Anonim kod yalnız yetkili API yanıtındadır; frontend log, localStorage veya audit
metnine kopyalanmaz.

BFF yalnız GET `/admin/v1/dine/visits` ve `/visit-totals` yollarını açar.
Sırlar frontend build'ine veya tarayıcıya verilmez. Backend yönetim origin/key
ayarları mevcut Dine yönetim entegrasyonudur; ziyaret toplama anahtarı ayrı olarak
Dine web/API tarafında hazırlanır. Ayrıntılar Dine backend `docs/menu-visits.md`.
