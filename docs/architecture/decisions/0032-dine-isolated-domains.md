# ADR-0032: Dine için izole yayın adresleri ve yerel domain akışı

Durum: Kabul edildi; yayın adresi 25 Ekim 2026'da güncellendi.

## Bağlam ve yetki

Kullanıcı yeni Dine'ın local ve production ortamlarında çalışmasını, mevcut aktif
production'a dokunulmadan gereken hazırlıkların yapılmasını istedi. Sunucu henüz yok.
Panel için `dine-v2.huzstudio.com`, restoranlar için
`<subdomain>.preview-dine.huzstudio.com` adreslerini açıkça onayladı.

## Karar

- Mevcut `huzstudio.com`, `*.huzstudio.com`, eski müşteri kayıtları ve Vercel
  bağlantıları değiştirilmez. Yeni namespace'in müsaitliği zone envanteri ve mevcut
  müşteri adresleriyle ayrıca doğrulanır; sadece DNS sorgusu bunu kanıtlamaz.
- Yeni restoran namespace'i yapılandırılabilir olur. Backend ve frontend aynı kesin
  platform domainini kullanır; kayıt ve QR bağlantıları sabit eski hosta dönmez.
- Açıkça etkinleştirilen yerel yayın akışı Development/Testing ile sınırlıdır.
  `<subdomain>.localhost:3003` kullanır, gerçek yerel uygulama yanıtını kontrol eder.
  Bu kontrol production TLS/DNS doğrulaması olarak sunulmaz. Production yerel modu
  reddeder; üretim yayınları gerçek DNS, TLS ve uygulama yanıtı gerektirir.
- Cloudflare zone genelindeki SSL modu, nameserver veya kök wildcard üretim kaydı
  değiştirilemez. Yalnızca Dine v2 paneli ve yeni menü namespace'i için ayrı kayıtlar
  kullanılabilir.
- Yeni restoranlar için ikinci seviye wildcard sertifikası gerekir. Cloudflare
  Universal SSL'nin ilk seviye kapsamı yeterli varsayılmaz. İlk doğrudan-origin
  yolunda yalnızca yeni kayıtlar DNS-only olur ve sunucu public CA sertifikasını
  sunar. Cloudflare proxy/ek sertifika hizmeti seçilecekse ayrıca doğrulanır.
- Müşteriye ait özel domain hiçbir ortamda platform namespace'i sayılmaz. Gerçek
  production özel domaini için sahiplik, routing, sertifika ve uygulama doğrulaması
  sürer; yeni sunucuya geçişte eski müşterinin domaini kendiliğinden taşınmaz.

## Kabul

Yerel onboarding aktivasyonu, restoran hostu ve QR aynı yayına ulaşmalı; unknown host
başka organizasyona erişmemeli. Production ortamında Local konfigürasyon başlatılamamalı.
Hazır olmayan production altyapısı anlaşılır hata vermeli. Dağıtım sonrası gerçek
DNS/TLS doğrulaması yapılmadan production tamamlandı denmez.

[İşletim planı](../dine/domain-rollout.md) eksik erişimleri ve uygulanacak adımları izler.
