# ADR-0026 — Küresel ortak lokasyon kataloğu

Durum: Kabul edildi. Tarih: 2026-10-24.

Kaynak GeoNames günlük gazetteer indirmesidir (CC BY 4.0). CountryStateCity alternatifi şehir/
idari birim türlerini karıştırabildiği ve farklı lisans koşulları bulunduğu için seçilmedi.
Veri kaynak ve lisans atfıyla korunur: https://www.geonames.org/ ve
https://download.geonames.org/export/dump/readme.txt. Kaynak tamlık/doğruluk garantisi vermez.

PlatformApi, ortak lokasyon kataloğunun tek sahibidir. İlk sürüm ayrı modül ve tablolarla aynı
platform PostgreSQL veritabanında çalışır; diğer servisler bu tabloları doğrudan okumaz.
Ülke/bölge/ilçe hiyerarşisi bütün ülkelere aynı isimlerle dayatılmaz: country, administrative
(ADM1–ADM4) ve locality türleri; idari düzey, kaynak kodları, parent, ülke, kıta, WGS84 merkez
koordinatı ve kaynak değişiklik tarihi tutulur. Noktalar sınır poligonu veya adres doğrulaması değildir.
ADM5 kodları ana dump'ta bulunmaz; ilk sürümde ayrı ADM5/hiyerarşi verisi içe alınmaz.

GeoNames ID sabit dış referanstır. Kaynak kodları GeoNames kodudur; ISO3166-2 diye sunulmaz.
Ülke listesi countryInfo ile belirlenir; tarihi kaldırılmış ülke satırları dışlanır. İdari kayıtlar ve
kaynakta mevcut güncel yerleşimler allCountries'ten alınır. Eksik ara düzeyde en yakın mevcut
ata seçilir; bu ilişki ve ara düzey kaybı açıkça işaretlenir. Ülke/territory ayrımı siyasi tanıma
iddiası değildir; kaynak sınıflandırması korunur.

İçe aktarım HTTP endpoint'i değildir: sabit HTTPS indirme, checksum/tarih/lisans manifest'i,
sürümlü snapshot ve açık operatör CLI'sı kullanılır. Uygulama startup'ında internetten veri indirilmez.
Staging ve transaction ile yayınlanır; başarısız aktarım çalışan kataloğu bozmaz. Kaynak verisi ile
admin erişim kapatma tercihi ayrı tutulur; güncelleme admin tercihini ezmez. Fiziksel silme yoktur.

Genel okuma /locations/v1 altında; sınırlandırılmış filtre/arama ve keyset sayfalama. Hassas
kullanıcı verisi içermez. AdminApi ayrı platform assertion üzerinden read/manage izinleriyle erişir;
yazmalarda CSRF, If-Match, tek kullanım makbuzu ve audit zorunludur. Panel yalnız izinli aksiyonları
gösterir. Kaynak güncelleme/dil verisi kapsamı ve eksikleri envanterde doğru raporlanır.
İlk sürüm ad ve ASCII karşılığını sağlar; çeviriler üretilmez, dil garantisi verilmez.
