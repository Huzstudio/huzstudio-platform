# ADR-0006: HTTP API sözleşmesi

- Durum: Kabul edildi — yeni backend API'leri için başlangıç sözleşmesi.
- Tarih: 23 Ekim 2026.
- Kapsam: Dış JSON/HTTP iş API davranışları; kod veya yayınlanmış endpoint içermez.

## Bağlam

Platform, Dine, Stay ve merkezi admin aynı API ailesini kullanacak. İstemciler oluşmadan önce
URL, hata ve koleksiyon davranışlarının belirlenmesi uyumsuzluğu azaltır.
OIDC/OAuth uçlarının protokol davranışları ve legacy API'ler kendi sözleşmelerini korur.

## Karar

[API sözleşmesi](../api-contract.md) yeni API'lerin temelidir:

- Alan öneki korunur, path üzerinden major sürüm seçilir: `/{alan}/v1/{kaynak}`.
- Başarıda gereksiz genel zarf yoktur; hatalar RFC 9457 Problem Details kullanır.
- Makine tarafından HTTP status/code okunur; insan metnine bağımlılık kurulmaz.
- Binding ve girdi doğrulama 400, mevcut durum çakışması 409 olarak ayrılır.
- W3C trace bağlamı esas alınır; yanıttaki `X-Trace-Id` ve hata `traceId` alanı ilişkilidir.
- Koleksiyonlarda ileri cursor; varsayılan 25, en çok 100 öğe ve opak `nextCursor` kullanılır.
- Ürün, yetki ve yönetim davranışları ilgili servislerin sorumluluğunda kalır.

## Alternatifler

- Header/query üzerinden sürümleme: URL daha kısa kalır; route ve istemci teşhisi için
  açık path sürümlemesi tercih edildi. Alanların birbirinden bağımsız major sürümleri olabilir.
- Özel success/error zarfı: Tek biçim sunar, ancak HTTP semantiği ve standart araçlarla ek eşleme gerektirir.
- Her iş doğrulamasında 422: Geçerli bir alternatiftir; ilk sürümde binding/girdi hataları 400'de,
  kaynak durumu çakışmaları 409'da tutuldu.
- Varsayılan offset/sayfa numarası: Kolay rastgele erişim sağlar; büyük ve değişen listelerde
  maliyet/tutarlılık sorunları nedeniyle cursor seçildi. Snapshot garantisi ayrıca tasarlanır.

## Sonuçlar ve açık noktalar

API yolu, NuGet sürümü veya deploy birimiyle aynı şey değildir. Kurallar OpenAPI ve HTTP testleriyle
uygulanmalıdır; belge tek başına framework davranışlarını değiştirmez.
Ortak `Huzstudio.AspNetCore` paketi ilk etapta güvenli hata ve trace davranışına odaklanır.
Sürümleme kütüphanesi, gateway ürünü, auth, cursor koruması ve idempotency bu kayıtla uygulanmaz.
İlk üretim öncesi major destek/sonlandırma süresi kararlaştırılır.
Merkezi admin endpoint'lerinin yerleşimi ve izinleri ADR-0005 doğrultusunda açık kalır.

## Doğrulama

Belge formatı, yerel bağlantılar, JSON örneklerinin geçerliliği ve mevcut mimariyle tutarlılık
kontrol edilir. Bir sonraki uygulama adımı in-process HTTP davranış ve gizlilik testlerini gerektirir.
