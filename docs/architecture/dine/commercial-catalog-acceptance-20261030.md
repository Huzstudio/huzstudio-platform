# Dine fiyat ve kupon yönetimi — 30 Ekim 2026

ADR-0050 kapsamında fiyat/ürün ve kupon yönetimi yeniden merkezi panele eklendi.
Git geçmişinde `2bddd9a` commit'indeki eski discounts ekranı bulundu; mevcut frontend
ve Dine backend checkout'larında yoktu, platformda karşılıksız doğrudan yazma uçları kalmıştı.
Yeni uygulama doğrudan eski formu kopyalamaz: ayrı hassas izin, aktöre bağlı önizleme,
kalıcı komut rezervasyonu, kesin/şüpheli sonuç ayrımı ve GET-only mutabakat kullanır.

## Uygulanan kapsam

- `/billing/products`: aylık/yıllık ürün adı, açıklaması, mevcut para biriminde yeni satış fiyatı.
- `/billing/discounts`: yalnız Dine ürünlerine ait kuponları listeleme, oluşturma, düzenleme,
  yeni kullanımlara kapatma ve silme. Yüzde/sabit tutar, aylık/yıllık/iki ürün kapsamı,
  ilk/her/belirli ay süresi, başlangıç/bitiş, toplam/müşteri başına kullanım sınırları ve sayaçlar.
- `/billing/catalog-history`: actor/reason/status/provider hedefi, sayfalama ve mutabakat geçmişi.
- Ayrı `products.dine.billing.catalog.manage`; mevcut billing.manage tek başına yazamaz.
- Checkout oturumlarında kupon girişinin açık olması oluşturma ve yeniden kullanımda açıkça belirtilir.
- Fiyat değişikliği mevcut abonelik tutarlarını topluca değiştirmez; kupon kapatma/silme mevcut
  aboneliğe uygulanmış indirimlerin kaldırıldığı anlamına gelmez.

## Kontroller

- Dine: locked restore/audit, Release build, format, sır/feed kontrolü;
  82 domain/HTTP testi ve izole PostgreSQL'de 49 test (10 katalog testi dahil) geçti.
  Yeni migration'ın ilk/tekrarlı uygulaması ve runtime DML erişimi doğrulandı.
- Platform: Release build/format, local/feed/secret kontrolleri; izole PostgreSQL'de
  67 kimlik testi geçti. Okuma/abonelik yönetimi izinlerinin yeni katalog yazmasına
  yetmediği ve CSRF ayrımı test edildi.
- Admin: npm ci/audit (açık yok), lint/typecheck/format, 35 test, production build geçti.
  Gerçek Dine/AdminApi/BFF ile boş komut geçmişi ve eksik sağlayıcı hata durumu doğrulandı.
  İzole admin oturumu + sentetik katalog yanıtlarıyla form/önizleme, Escape/iptal,
  kayıp yanıt sonrası aynı commandId ile tekrar sorgulama ve mobil/açık/koyu görünüm
  Playwright'ta geçti (2 browser testi). PNG'ler görsel olarak incelendi.
- Üç runtime Docker imajı temiz commit arşivlerinden Linux amd64 üretildi.
  Önceden var olan, ilgisiz panel-navigation.tsx değişikliği commite/imaja dahil edilmedi.

## Canlı dağıtım ve sınırlar

- Dine: `64ab7b33cbe5aebd27d92f1ecd8148ac7e4ac580`.
- AdminApi: `REDACTED`.
- Admin panel: `976d76c55ce15eaf8030c944a1e5b28951bfe09a`.
- GitHub Actions hesap ödeme/harcama sınırı nedeniyle job başlamadan başarısız oldu;
  otomatik CI/deploy geçmedi. Yerelde doğrulanmış commit arşivlerinden imajlar oluşturulup
  mevcut revision/source etiketi ve health kontrolü yapan dağıtım yardımcılarıyla devreye alındı.
- Dine private dump'ı `/var/lib/huzstudio/deploy/catalog-backups/` altında root-only saklandı;
  `CommercialCatalogCommands` ayrı owner/migrator credential ile açıkça uygulandı.
- Dine ve AdminApi HTTPS readiness, frontend container health geçti.
- Canlı imzalı private TLS okumaları: catalog/products 200 (2 ürün), discounts 200
  (1 mevcut kupon), catalog/commands 200 (0 işlem). Mevcut kupon okunur; test kuponu yaratılmadı.
- Gerçek fiyat/kupon/abonelik değişikliği, tahsilat veya iade test amacıyla gönderilmedi.
  Sağlayıcı yazmaları sentetik yanıtlarda doğrulandı; canlı yazma kapsamları gerçek mutasyonla test edilmedi.
