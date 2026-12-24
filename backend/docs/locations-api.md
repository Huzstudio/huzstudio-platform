# Küresel ortak lokasyon API'si

Kaynak: [GeoNames](https://www.geonames.org/), [dump sözleşmesi](https://download.geonames.org/export/dump/readme.txt),
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Veri Huzstudio tarafından filtrelenip
ilişkilendirilir. Kaynağın eksiksizlik/doğruluk garantisi yoktur. İlk tam dünya snapshot'ında
250 ülke/bölge, 446646 ADM1–ADM4 birim ve 5173053 güncel yerleşim vardır; toplam5619949.
188131 kayıtta en yakın mevcut ata kullanılmıştır (ParentIncomplete=true). Bu sayılar snapshot'a
aittir; runtime doğrusu source endpoint'indedir. Tam çeviri, ADM5, sınır poligonu veya posta/adres
veritabanı içermez. Yerleşim ve idari birim birbirinin yerine sunulmaz. ülke/bölge kodları kaynak
sınıflandırmasıdır; siyasi tanıma veya ISO3166-2 subdivision iddiası yoktur.

## API

- GET /locations/v1/source: kaynak/lisans, indirme/aktarım tarihi, checksum manifest'i ve kayıt sayıları.
  Katalog henüz yüklenmediyse503; boş sahte liste verilmez.
- GET /locations/v1/entries: pageSize1..100 (varsayılan50); kind=country/administrative/locality;
  country=TR; parentId=GeoNamesID; q=ad başlangıcı (en az2/en çok100 karakter; ülke türü dışında country gerekir);
  after=son ID ile keyset pagination. Filtre yoksa ülke listesi. nextCursor değeri bir sonraki
  istekte after'a gönderilir; filtre değiştiğinde cursor sıfırlanır. Sıralama ID'dir; alfabetik değildir.
- GET /locations/v1/entries/{id}: merkez koordinatı, tür/düzey, parent ve ancestors, kaynak tarihi.
  ID GeoNames integer kimliğidir; parent yoksa country'dir. Locality'nin level5 olması ülkenin
  resmi beşinci idari basamağı olduğu anlamına gelmez; tür ayrımı esastır.
- POST /locations/v1/selections/validate: `{countryId, administrativeAreaId?, administrativeDistrictId?}`
  biçimindeki en çok1 KiB seçimi doğrular. Ülke level0/country, ADM1 level1/administrative ve
  ADM2 level2/administrative olmalıdır; aynı ülke ve ata zinciri, kaynakta bulunma ve etkinlik denetlenir.
  Başarı204, geçersiz/uyuşmayan seçim400 validation_failed, yayımlanmış katalog yoksa503. Kişisel
  veri almaz/döndürmez; seçim gövdesi en çok üç sabit kaynak kimliği içerir.

Genel okuma anonimdir, ortak kota ve sorgu sınırlarına tabidir. Kullanıcı bilgisi içermez.
Kapalı veya kaynaktan çıkarılmış kayıtlar ve bunların torunları genel okumada görünmez.
Önbellek no-store tutulur; admin kapatma işlemi sonrası HTTP cache'ten eski seçim dönmez.
Detay ETag verir; yönetim yazmalarında aynen If-Match gerekir. Liste ülke/tür ve parent/ID
indeksleri, ad başlangıcı araması varchar_pattern_ops ile çalışır. OFFSET/tüm tabloyu API'ye
indirme veya kullanıcıdan SQL sorgusu alma yoktur. Büyük import HTTP request budget'ı dışında
çalışır. Kaynak güncellemesi sırasında eski committed snapshot okunmaya devam eder.

## Yönetim

/admin/v1/locations/entries, /entries/{id}, /source için platform.locations.read;
PUT /entries/{id}/status {disabled:boolean} için platform.locations.manage, CSRF ve If-Match.
AdminApi ayrı platform-locations.read/manage scope ve platform audience assertion kullanır;
PlatformApi kaynak sahibidir. Eksik If-Match428, eski sürüm412; genel cookie/makine çağrısı yetki
vermez. Mutation tek kullanımlık makbuz ve audit ile transaction'dadır. İçe aktarma/admin mutation
aynı advisory lock'u kullanır; yarışma sırasında zaman aşımı başarı diye gösterilmez. Bu nedenle
kaynak güncellemeleri kontrollü bakım zamanında yapılmalıdır. Hassas izinler Viewer/AccessManager'a
otomatik verilmez. Kök yönetici açık özel rol oluşturup atayabilir.

Panel /locations kaynak atfı/kapsam, sayfalı listeler, ülke/tür/ad filtreleri ve hiyerarşi gezintisi;
/locations/{id} kaynak ayrıntısı ve onaylı erişim yönetimi sağlar. Kaynak adı/koordinatı elle
mutasyona açılmadı; hatalar kaynakta düzeltilip yeni snapshot ile alınır. Profil kayıt/güncellemesi
ülke/ADM1/ADM2 GeoNames ID'lerini kullanır; eski serbest metin değerleri tahminle dönüştürülmez ve
`legacyLocationNeedsReview` ile raporlanır. Ayrıntı ana depo
[ADR-0027](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/decisions/0027-profile-location-references.md).

## İndirme ve güncelleme

```sh
python3 scripts/locations/prepare.py --directory "$HOME/.local/share/huzstudio/locations/geonames"
python3 scripts/dev.py import-locations --snapshot "$HOME/.local/share/huzstudio/locations/geonames"
```

prepare sabit HTTPS kaynağından countryInfo/allCountries/readme indirir. İndirme API isteklerine
ve startup'a bağlanmaz. Büyük dosyalar Git'te değildir. Tekrar kullanımda indirilmiş dosyalar
kullanılır; güncel kaynak için açıkça --refresh ekleyin. Source SHA256, UTC indirme/prepare tarihi,
filtre kapsamı, çıktı checksum'u ve sayılar manifest'te korunur. İndirme ve açılmış ZIP boyut bütçelidir;
ZIP içindeki sabit dosya stream edilir, arşiv rastgele path'lere çıkarılmaz. İdari kod çakışması
başarısız olur; veri uydurulmaz. Aynı code'un GeoNames ID'siyle ilişkisi ülke ve düzeye bağlıdır.
Kaynak admin kodları her ülkede ISO değildir.

Production'da hazırlanan snapshot'ı ayrı migrator credential ile PlatformApi
`--import-locations /absolute/snapshot` CLI'sına verin. Schema migration önce uygulanır.
İmport 20 dakika/10milyon kayıt/4GB TSV bütçelidir. Npgsql binary COPY temp staging, ID/parent
kontrolleri ve tek transaction kullanılır. Snapshot checksum'u aynıysa işlem atlanır. Kaynak
verisi güncellenir; Disabled tercihi korunur; çıkarılanlar SourcePresent=false olur, fiziksel
silinmez. Kullanıcı/ürün verisi veya runtime DB yetkileri genişletilmez. Import auditi ve manifest
aynı transaction'da yayımlanır. Checksum bütünlük kanıtıdır, dijital imza değildir; kaynak HTTPS
güven zinciri ve operatör snapshot erişimi ayrıca korunur.

Güncelleme üretim CPU/disk/WAL ve lock kapasitesine göre planlanır. İndirme+staging+index+WAL
çalışma alanına ek disk gerekir; otomatik scheduler/cron kurulmadı. RPO/backup kararıyla birlikte
operatör sıklığı belirler. Eski kaynak dosyaları ve manifest rollback incelemesi için saklanır;
eski snapshot'ı bilerek tekrar yüklemek kaynak rollback'idir, admin tercihlerini silmez.

## Testler

`python3 -m unittest discover -s tests/deployment -v`: parser/hiyerarşi/ambiguous code/checksum.
`python3 scripts/verify-location-import.py`: ayrı gerçek PostgreSQL'de idempotent import,
yeni kaynak, admin tercihi, çıkarılan kayıt ve bozuk checksum/rollback. Dünya verisi indirmez.
verify-identity.py izin/CSRF/assertion/ETag/torun gizleme testini ve panel browser post-check'ini
izole fixture üzerinde çalıştırır. Global snapshot günlük yerel veritabanına ayrıca yüklenmiştir;
API testleri bu DB'yi kullanmaz. Tam dünya gerçekliğini test fixture sayılarıyla karıştırmayın.
