# Yalıbahçe menü kurulumu — 26 Ekim 2026

Kullanıcının açık talebiyle yeni merkezi kullanıcı, Owner organizasyonu ve Dine
işletmesi oluşturuldu. E-posta operatör işlemiyle doğrulandı; kullanıcı tarafından
verilen parola ASP.NET Identity PasswordHasher (210000 iterasyon) ile saklandı.
Kimlik en son açıldı; Dine ve Platform kayıtları önceden tamamlandı.

Kaynak: <https://yalibahcemudanya.com.tr/menu/> ve sayfanın
`assets/js/products.js` kataloğu. Kategori/ürün sırası, tam adlar, kaynak açıklamaları
ve fiyatlar korundu; TRY tutarları kuruş olarak aktarıldı. Kaynakta bulunmayan
alerjen, içerik veya ürün fotoğrafları uydurulmadı.

| Kategori         | Ürün |
| ---------------- | ---: |
| Sıcak Kahveler   |   17 |
| Türk Kahveleri   |    7 |
| Sıcak İçecekler  |   12 |
| Soğuk Kahveler   |   19 |
| Special Soğuklar |    8 |
| Atıştırmalıklar  |   11 |
| Yemekler         |    8 |
| Kahvaltı         |   10 |
| Tatlılar         |    6 |
| Aperatif         |    4 |
| Soğuk İçecekler  |   11 |
| Toplam           |  113 |

97 ürün görsel referansı, 84 ayrı fotoğrafa karşılık gelir. Fotoğraflar ve kaynak
logo Dine MediaService ile WebP'ye normalize edildi; 85 nesne yalnız yeni izole
Dine bucket'ına yazıldı ve SHA-256 ile geri okuma karşılaştırması yapıldı.

MMO'S menüsünün yalnız `experience` tasarım ayarları alındı: Bahçe, light/list,
sarı/pembe renkler, aynı görünürlük ve görselsiz liste tercihi. Yalıbahçe ürün
fotoğrafları bu görünümde gizli olsa da ürün kayıtlarında korunur. Diğer işletmenin
ürünleri, kimliği, logo referansları veya legacy hakları kopyalanmadı.

Üyelik `free/active` olarak kaldı. Tek seferlik operatör aktarımı 11 kategoriyi ve
113 ürünü Free sınırlarının üzerinde korur. Mevcut içerikler düzenlenebilir;
normal Free ekleme sınırları devam eder. Sahte ücretli abonelik veya legacy
provenance üretilmedi.

Menü panelde **taslak** olarak hazırdır. Alan adı etkinleştirme, yayın, DNS ve
müşterinin mevcut sitesi bu işlem kapsamına alınmadı. Özel taslak önizlemesi
hesapla giriş gerektirir. Menü kimliği: `cf9d1eaa-b745-4f16-8887-c1d6a96ef8ce`.

Kontroller: her üç veritabanında insert işlemleri önce ROLLBACK ile doğrulandı;
gerçek yazımdan sonra kapsam içindeki satırlar tam JSON-record karşılaştırmasıyla
ve medya hash'leriyle doğrulandı. Kaynak/hedef ad, sıra, açıklama, fiyat ve görsel
eşleşmeleri ayrıca karşılaştırıldı. Gerçek parola ile merkezi giriş ve Dine paneli
başarılı; panelde 11 kategorinin tümü ve kaynak ürün sayıları görüldü.
Gerçek tarayıcı önizlemesinde 113 ürün, fiyatlar, Bahçe tasarımı ve logo erişimi
doğrulandı. Görsel anahtarları frontend UUID sözleşmesiyle de kontrol edildi;
son düzeltmeden sonra Dine/Platform satırları yeniden tam karşılaştırıldı.

Özel kaynak, payload, operatör aracı ve receipt Git dışında tutulur. Sunucu kaydı:
`/var/lib/huzstudio/onboarding/yalibahce-20261026/final-receipt.json` (root erişimi).
Parola, hash veya erişim anahtarları bu belgeye eklenmez.

## Kaynak tüketici bilgisi — 26 Ekim devamı

Kullanıcının açık talebiyle aynı kaynak sitenin `assets/js/compliance.js` dosyası
incelendi. 113 ürünün kaynaktaki içerik metni ve 71 ürünün alerjen beyanı,
ürün adlarıyla bire bir eşleştirilerek mevcut `ingredients`/`allergens` alanlarına
aktarıldı. Uygulama tarif veya alerjen tahmini yapmaz. Kaynak enerji değerleri
standart porsiyon tahmini olduğundan yeni doğrulanmış besin alanı gibi sunulmadı.

Yazmadan önce mevcut menü ve yayın özel yedeğe alındı. Kaynak beyan alanlarının
boş olduğu doğrulandı. Kapsam yalnız Yalıbahçe; menü/yayın eşzamanlı değişmişse
operatör işlemi durur. Önce ROLLBACK kontrolü geçti, ardından tek transaction'da
taslak ve zaten yayınlanmış menü güncellendi; yeni yayın sürümü ve operasyon
kaydı oluşturuldu. Son taslak/yayın JSON'ları tam geri okuma ile doğrulandı.
Özel receipt: `compliance-receipt.json` (aynı root-only operasyon dizininde).

Bahçe şablonu `25cf989` sürümünde kayıtlı beyanları 1–14 koduna eşler; sol alttaki
bilgi düğmesi ve ürün kodları tüketici bilgisi/alerjen anahtarını açar. Ortak Dialog
kapatma/klavye/odak davranışı korunur. Adları tanınmayan alerjen beyanları metin
olarak kalır. Ürün detay ayarı kapalı olsa da alerjen kodları çalışır.

Canlı web dağıtımı tamamlandı: `25cf9893b439708c2944dbdad91b312356d826dd`.
İmaj yalnız temiz commit arşivinden linux/amd64 için derlendi; yereldeki ilgisiz
çalışmalar dahil edilmedi. Sağlık kontrollü deploy helper yeni sürümü healthy
olarak doğruladı. Yalıbahçe ve MMOS HTTPS sayfaları 200; tüketici kontrolü render
ediliyor. Yalıbahçe HTML'sinde kaynak içerik metni, 7 kodlu süt beyanı ve 14 kodun
anahtarı doğrulandı. 278 otomatik test, altı 320/1440px etkileşim testi, stil/lint,
tip, format ve production build kontrolleri geçti. Canlı tarayıcı son kontrolü
Work ayarlarında yerel browser kullanımı kapalı olduğu için yapılamadı; etkileşim
kanıtı izole gerçek komponent testlerinden, canlı kanıt HTTPS/HTML/health'tendir.

## Yalnız Türkçe içerik

26 Ekim sonraki kullanıcı talebiyle Yalıbahçe'nin kategori/ürün adları, açıklamaları
ve içerik alanlarındaki yan yana İngilizce karşılıklar kaldırıldı (216 alan).
11 kategori/113 ürün, fiyatlar, görseller ve alerjen kodları korundu. Taslak ve
mevcut yayın tek transaction'da güncellendi; tam geri okuma doğrulandı.
Özel yedek ve receipt aynı operasyon dizininde `turkish-before.json` ve
`turkish-receipt.json` altında tutulur. Uygulama kodu değişmedi.
