# Huzstudio Platform

Yerelde çalışan ortak .NET 10 API host temeli. Mevcut Huzstudio.AspNetCore 0.3.1 koruma profili
ve Huzstudio.Observability 0.1.1 paketlerini kullanır.

- Başlangıç yapılandırması ve güvenli HTTP hata/trace davranışları.
- GET /health/live ve /health/ready; lifecycle tabanlı readiness.
- Ayrı sağlık bütçesi, iş trafiği sınırları ve yapılandırılmış lifecycle logları.
- Loopback Docker Compose, root olmayan runtime ve Linux/macOS CI.

Kullanıcı ve yönetici için ayrı Identity/OpenIddict PostgreSQL veri temelleri eklendi.
Genel kullanıcı kayıt ve e-posta doğrulama API'si private yerel taşıyıcıyla çalışır:
[kayıt API sözleşmesi](docs/public-registration-api.md).
Genel kullanıcı giriş/SSO, oturum yönetimi, kurtarma ve merkezi profil API'leri eklendi.
[Kullanım ve sınırlar](docs/public-auth-api.md), [R2/WebP](docs/media-storage.md).
Yönetici girişi, davet, kurtarma ve izin bazlı rol yönetimi ayrı host'ta vardır: [admin API](docs/admin-access-api.md).
Frontend ayrı huzstudio-admin deposundadır; burada ürün endpoint'i ve canlı dağıtım yoktur.
Kimlik kurulum/test komutları: [kimlik API geliştirme](docs/identity-development.md). Dine'a bağımlı değildir.
Kurulum, komutlar ve doğrulama sınırları: [yerel geliştirme](docs/local-development.md).
Mimari: [platform host tasarımı](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/platform-api-foundation.md).
Paket kaynağı istisnası: [ADR-0011](https://github.com/Huzstudio/huzstudio-platform/tree/main/docs/architecture/decisions/0011-bootstrap-nuget-feed.md).

Kullanıcı yönetimi, isteğe bağlı MFA, organizasyon/ürün kataloğu ve güvenli operasyon API'leri:
[backend entegrasyon sözleşmesi](docs/admin-integration-v2.md). The independent huzstudio-admin repository integrates these screens and BFF routes,
verified against real backend APIs. [Dağıtım hazırlığı](docs/deployment-readiness.md).

Merkezi izleme ekranları ve gerçek süreç/PostgreSQL ölçümleri: [operasyon paneli](docs/operations-dashboard.md).

Günlük geliştirme: `python3 scripts/dev.py up`; [kalıcı yerel ortam](docs/persistent-local-development.md).

[Ortak küresel lokasyon kataloğu](docs/locations-api.md): GeoNames kaynaklı ülkeler, ADM1–ADM4 ve yerleşimler; sayfalı public API ve izinli admin yönetimi.

[Genel kullanıcı mail merkezi](docs/mail-center.md): izinli tekil/toplu ve zamanlanmış
operasyonel gönderim, korumalı kuyruk, otomatik güvenlik maili metadata geçmişi ve hata yönetimi.

Dine ayrı ürün istemcisi, canlı oturum introspection kontrolü ve merkezi organizasyon erişim sınırı:
[Dine entegrasyon sözleşmesi](docs/dine-product-access.md). Ürün verisi bu depoya taşınmaz.

[Dine merkezi yönetimi](docs/dine-management.md): işletme listesi, detay, sorunlar ve ayrı okuma izni.

[Menü ziyaretleri](docs/menu-visits.md): 30 günlük anonim ziyaret ayrıntıları ve kalıcı menü görüntülenme toplamları.

[Merkezi abonelik ve ödeme yönetimi](docs/admin-billing.md): ayrıntılı Free/Pro listesi, ödemeler, altyapı ve kontrollü komutlar.

[Yönetici çalışma alanı API’si](docs/admin-workspace-api.md): platform özeti, arama, ikili onay ve step-up, destek talepleri, bildirimler, mail şablonları/izinler, duyurular, özellik bayrakları, dağıtım geçmişi ve Dine/ödeme raporları (ADR-0047).

[Uygulama ziyaretleri ve IP kayıtları](docs/site-visits.md): Auth, Account ve ana Dine sitesi için ayrı izinli admin görünümü.
