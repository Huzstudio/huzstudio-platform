# ADR-0010: Yerel platform API başlangıcı

Durum: Kabul edildi. Tarih: 23 Ekim 2026.
Kapsam ve proje yerleşimi kullanıcı tarafından onaylandı.

## Bağlam

Ortak hata/trace, gözlemlenebilirlik ve host koruma paketleri mevcut.
İlk gerçek ortak backend tüketicisi gerekiyor. Proje sahibi Dine çalışmasını dışarıda bıraktı;
yalnızca yerel çalışma, başlangıç yapılandırması, koruma, telemetri, sağlık ve Docker istedi.
Gelecekte Hetzner kullanılacak; bugün canlı sunucu yok.

## Karar

[Tasarım](../platform-api-foundation.md) doğrultusunda bağımsız huzstudio-platform deposu,
Huzstudio.Platform.sln, tek Huzstudio.Platform.Api host'u ve davranış test projesiyle başlanacak.
Ortak paketler NuGet üzerinden tüketilecek; ayrı gateway, auth, veri katmanı veya boş mikroservis açılmayacak.
Sağlık kontrolleri yaşam döngüsünü gösterecek; mevcut olmayan bağımlılıklar sağlıklıymış gibi gösterilmeyecek.
Docker yerel loopback erişimiyle ve sağlayıcıdan bağımsız hazırlanacak.

## Alternatifler ve sonuçlar

Başlangıçta ayrı gateway ve servis filosu çalıştırmak henüz olmayan iş akışları için operasyon yükü getirir.
Bütün ürünleri tek host'a koymak sahiplik sınırlarını bulanıklaştırır; bu host yalnızca ortak platform içindir.
Boş Clean Architecture projeleri yerine gerçek sorumluluklar ayrılır; iş akışı oluştuğunda katmanlar eklenir.

## Açık noktalar ve kabul

Ortak paketlerin yerel/CI/Docker tüketim yolu [ADR-0011](0011-bootstrap-nuget-feed.md) ile çözüldü.
Kalıcı registry, kimlik sağlayıcısı, PostgreSQL tasarımı ve Hetzner dağıtımı ayrı kararlardır.
Yerel host, yedi davranış testi ve container build/run/health/shutdown doğrulaması tamamlandı.
Canlı dağıtım yapılmadı.
