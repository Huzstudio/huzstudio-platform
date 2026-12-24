# Dine yönetim abonelik/ödeme kabul kaydı — 26 Ekim 2026

ADR-0043 kapsamında abonelik/sahip tablosu, işletme detayı, ödemeler/faturalar,
ödeme altyapısı ve kontrollü iptal/yenileme/plan değişimi/iade akışları eklendi.
Free/Pro erişimi işletme bazındadır; sağlayıcıdan okunan ödeme geçmişi ayrı kaynaktır.

## Dağıtım

- Dine backend: `4b46f657b2b31bee189ae6eda002bd37adbe079f`.
- Public Identity, Platform ve Admin API: `REDACTED`.
- Admin frontend: `8a04a2d8652e6bc2326adef87f8a7bb05cd50351`.
- İmajlar commit arşivlerinden Linux amd64 olarak üretildi; çalışma ağacındaki
  ilgisiz gezinme değişikliği frontend imajına/commite alınmadı.
- Dine'ın özel snapshot'ı ayrı, ağsız PostgreSQL'e geri yüklendi: 12 tablo/40 kayıt
  sayımı eşleşti. Migration öncesi ayrı root-only dump sunucuda saklandı.
- `20261025211644_AdminBillingCommands` ayrı migrator env/owner ile açıkça
  uygulandı. Migration kaydı ve runtime SELECT/INSERT/UPDATE/DELETE yetkileri doğrulandı.
- Backend HTTPS readiness ve frontend container health dağıtım yardımcılarıyla geçti.

## Doğrulama

- Dine: Release build/format, 82 domain/HTTP testi ve izole PostgreSQL'de 38 test;
  model ile migration eşleşiyor. Kayıp yanıt/tekrar, eski sürüm/aktör, yabancı sipariş,
  fiyat değişimi, hedef uygulanmamış başarılı HTTP yanıtı, güvenli mutabakat,
  webhook geçmişi ve eksik sağlayıcı kapsamı senaryoları kapsanıyor.
- Platform: Release build/format, yerel/feed/secret kontrolleri ve gerçek PostgreSQL
  kimlik entegrasyonu; billing okuma/yazma/iade izinleri ve CSRF ayrımı doğrulandı.
- Admin: lint, TypeScript, 26 test, format, bağımlılık audit ve production/Docker build.
- Gerçek AdminApi/BFF/Dine zincirinde sentetik Free/Pro kayıtlarıyla Playwright:
  liste, filtreler, detay, hata durumu, koyu/açık tema ve 390px taşma kontrolü geçti.
- Canlı Polar anahtarındaki `orders:read`/`refunds:read` eksikliği tespit edildi.
  Kullanıcı mevcut `dine-v2-production` token'ının kapsamlarını Polar'da güncelledi;
  yeni token oluşturulmadı ve sır sohbet/loga çıkarılmadı. Salt okunur orders,
  subscriptions ve refunds erişimleri 200 ile tekrar doğrulandı.
- Canlı imzalı özel HTTPS settings/catalog/subscriptions/orders/webhooks okumaları
  200; üç sağlayıcı okuma yetkisi `available`.
- Safari oturumunda işletme sahiplerinin ad/e-posta ilişkileri, ödeme tablosu ve
  Platform/Public Identity/Admin Identity servislerinin liveness/readiness durumları
  doğrulandı. Üç servis de Sağlıklı.

Canlı müşteri üzerinde tahsilat, iade, iptal veya plan değişimi test edilmedi.
Yazma akışları izole veri ve sentetik sağlayıcı yanıtlarıyla doğrulandı. Yeni webhook
geçmişi yalnız bu sürümden sonra doğrulanmış teslimleri kapsar; eski olaylar uydurulmaz.
