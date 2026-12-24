# Ortak lokasyon kataloğu

/locations ve /locations/{GeoNamesID} backend'in ortak lokasyon modülünü kullanır. Veri doğrudan
GeoNames'e veya veritabanına browser'dan sorgulanmaz; yalnız AdminApi/BFF sınırı kullanılır.
platform.locations.read gezinme/liste/ayrıntı/kaynak, platform.locations.manage erişim değişikliği
izinleridir. Hassas yeni izinler mevcut yerleşik rollere otomatik verilmez.

Kaynak panelinde GeoNames, CC BY4.0 atfı, import zamanı, snapshot sayıları ve eksik ara düzeyler
gösterilir. Tam çeviri/sınır/adres/ADM5 kapsamı varmış gibi sunulmaz. Gerçek veri henüz import
edilmediyse kaynak/list servis hatası ve retry gösterir; fixture/fake ülke eklenmez.
Filtreler ülke kodu, tür ve ad başlangıcıdır. Arama ülkeye bağlı en az2karakter gerektirir.
Liste50kayıtlık keyset sayfalama kullanır; alt kayıt gezintisi parentId üzerinden ilerler.
ID sıralaması alfabetik değildir. Tür ile düzey ayrı gösterilir: locality resmi ADM5 değildir.

Kapatma/açma ConfirmAction üzerinden If-Match/CSRF ile yapılır. Güncel sürüm alınmadan işlem
tekrarlanmaz; backend412 kayıt değişikliğini bildirir. Kaynağı düzenleme/silme veya browser'dan
bulk import yoktur. Kapalı üst kayıt altındaki kayıtları da public API'de gizler; kaynak güncellemesi
admin tercihini silmez. Panelde kapalı kayıtlar operatörün yeniden açabilmesi için görünür.

BFF yalnız izinli GET entries/source/detail ve PUT status yollarını geçirir. İçe aktarma/internal
ve keyfi proxy yolları açılmaz. Public/admin kimlik alanları değişmez. Backend kaynak protokolü ve
operatör import/update komutları huzstudio-platform/docs/locations-api.md içinde belgelenmiştir.
