# ADR-0002: Ortak teknik paketler ve mühendislik sözleşmesi

- Durum: Kabul edildi — ortak mühendislik temeliyle aşamalı ilerleme.
- Tarih: 23 Ekim 2026.
- Kapsam: Yeni .NET backend'lerinde ortak teknik kodun sınırları ve kalite politikası.

## Bağlam

Birden fazla API ve mikroservis ortak loglama, yapılandırma ve HTTP davranışlarına ihtiyaç duyacak.
Ürünlere dağılmış kopyalar tutarsızlığa; sınırsız bir ortak kütüphane ise ürünler arası bağımlılığa yol açabilir.
Kullanıcı kodları okuyup kararları sorgulayacağı için küçük, açıklanabilir ve doğrulanmış adımlarla ilerlenir.

## Karar

Teknik ortak kod için `huzstudio-building-blocks` deposu ayrılır. Uygulamalar sürümlenmiş NuGet
paketlerini kullanır. Paketler ürün domain modellerini veya ürün veritabanlarını içermez.
İlk aday alanlar gözlemlenebilirlik ve ASP.NET Core ortak davranışlarıdır; boş paketler üretilmez.
Build politikası çalışma zamanı paketlerinden ayrı tutulur.

Önce [mühendislik sözleşmesi](../engineering-foundation.md), ardından depo ve CI temeli,
sonra test edilen tek bir ortak davranış uygulanır. Auth veya ürün geliştirmesine başlanmaz.
Paket kaynağı, CI araçlarının ayrıntıları ve telemetri sağlayıcıları bu kararla seçilmez.

## Alternatifler

- Her serviste kopyalama: İlk anda basittir; düzeltmelerin farklılaşmasına yol açar.
  Tek ürüne özgü veya ortaklığı kanıtlanmamış kod için hâlâ uygundur.
- Depolar arası kaynak/proje referansı: Yerel geliştirmeyi kolaylaştırır;
  bağımsız build ve sürümlemeyi bozar. Seçilmedi.
- Tek büyük ortak framework: Merkezi yönetimi kolaylaştırabilir;
  gereksiz bağımlılıklar ve toplu güncelleme zorunluluğu getirir. Seçilmedi.

## Sonuçlar

Paket geliştirmek public API, sürümleme, test ve uyumluluk sorumluluğu getirir.
Tüketiciler sürümleri kendi kontrolleriyle yükseltir; ortak düzeltme kendiliğinden bütün servislere yayılmaz.
Önce depo/CI maliyeti üstlenilir, ardından somut kullanım üzerinden paket sınırı doğrulanır.
Belge ana depoda tutulur; uygulama kodu ve paket pipeline'ı bağımsız depoda bulunur.

## Doğrulama ölçütleri

- Mühendislik sözleşmesi paylaşım koşullarını, bağımlılık yönünü ve sürüm politikasını tanımlar.
- Kalite kapıları ve hassas telemetri verilerinin sınırları açıkça belirtilir.
- Planlanan altyapı tamamlanmış gibi raporlanmaz; ilk uygulama adımı ayrı tanımlanır.
- Bu belge değişikliği mevcut ürün veya backend kaynak kodunu değiştirmez.
