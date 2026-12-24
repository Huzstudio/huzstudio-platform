# ADR-0027 — Profil lokasyonlarını ortak kataloğa bağlama

Durum: Kabul edildi. Tarih: 2026-10-24. Dayanak: [ADR-0026](0026-global-location-catalog.md).

## Bağlam

Public kullanıcı profili ve PublicApi kimlik veritabanı, PlatformApi'nin sahibi olduğu ortak lokasyon
kataloğundan ayrıdır. Profilde ülke/il/ilçe adlarını serbest metin olarak saklamak yazım farklarına,
uyuşmayan hiyerarşilere ve aynı kaydın farklı hizmetlerde farklı temsil edilmesine yol açar. Katalog
satırlarını kimlik veritabanına kopyalamak ikinci bir kaynak yaratır ve milyonlarca satırı çoğaltır.

## Karar

- Profil lokasyonu kaynak tarafından verilen sayısal GeoNames ID'leriyle tutulur: `countryId`,
  `administrativeAreaId` (ADM1) ve `administrativeDistrictId` (ADM2). Tümü isteğe bağlıdır; daha
  alt alan seçilecekse üst alanları da göndermek gerekir. ADM1/ADM2 bütün ülkelerde aynı yerel
  anlama sahip olmayabileceğinden API bunları evrensel “il/ilçe” olarak yeniden adlandırmaz.
- Kayıt ve self-service/admin profil güncellemeleri yalnız ID kabul eder; kullanıcıdan lokasyon adı,
  ülke kodu veya serbest lokasyon metni kaynak kimliği olarak kabul edilmez. İstemciler seçim
  listelerini `/locations/v1/entries` üzerinden alır. Public profil yanıtı ID'leri verir; adlar ve
  gösterim dili katalog API'sinden alınır.
- PlatformApi, `POST /locations/v1/selections/validate` ile bir ülke/ADM1/ADM2 seçimini tek küçük
  doğrulama isteğinde doğrular. Ülke tür/düzeyi, aynı ülke ve ata ilişkileri, kaynakta bulunma ve yönetim
  tarafından kapatılmamış olma denetlenir. Geçerli seçim `204`; geçersiz seçim `400`; katalog henüz
  yayımlanmamışsa `503` döner. Endpoint kişisel veri almaz veya döndürmez.
- PublicApi, yalnızca lokasyon alanı gönderilmiş kayıt/profil yazmalarında PlatformApi'ye sabit ve
  operatör yapılandırmalı `Locations:BaseAddress` üzerinden bir HTTP çağrısı yapar. Kullanıcı adı,
  e-posta, parola veya diğer profil alanları bu çağrıya gönderilmez. Redirect, retry ve cookie yoktur;
  bağlantı 1 saniye, çağrı 3 saniye ile sınırlıdır. Production adresi HTTPS olmak zorundadır; local
  HTTP yalnız loopback'e izin verir. Bağlantı hatası veya beklenmeyen yanıt yazmayı `503` ile kapatır.
- Katalog tablosu PublicApi kimlik veritabanına kopyalanmaz ve veritabanları arası yabancı anahtar
  kurulmaz. Kaynak ilişki denetimi API yazma anında yapılır; sonraki katalog disable/tombstone
  değişimleri mevcut profili otomatik silmez. İstemci yeni lokasyon seçerken kapalı/kaynakta olmayan
  kayıtları kullanamaz.
- Önceki sürümde kaydedilmiş serbest metin sütunları veri kaybını önlemek için geçişte korunur,
  yeni API'lerden okunmaz/yazılmaz ve yeni ID'lere tahminle dönüştürülmez. Eski bir profilde bu
  alanlar varsa API `legacyLocationNeedsReview` işareti verir. Gelecekteki backfill, güvenilir ve
  tek anlamlı eşleşme politikasını ayrıca belirlemelidir.

## Sonuçlar

Public kayıt/profil güncellemesi seçilmiş lokasyonlarda PlatformApi erişilebilirliğine bağlıdır;
istek, dış servis çağrısından önce temel alan/ID hiyerarşisi doğrulamasını yapar ve yalnız tek küçük
body gönderir. Lokasyon alanı gönderilmeyen kayıtlar bu servis çağrısına ihtiyaç duymaz. İki servis
aynı organizasyon veritabanını paylaşmaz. Production ağ çıkışı hedefi, TLS güveni ve `Locations` URL'si
dağıtım konfigürasyonuyla sınırlandırılmalıdır.
