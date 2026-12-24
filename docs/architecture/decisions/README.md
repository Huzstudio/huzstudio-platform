# Mimari karar kayıtları

Karar kayıtları (ADR), önemli bir tercihin nedenini ve sonuçlarını saklar.
Mimari sözleşme güncel kuralları, ADR ise kararın gerekçesini açıklar.

## Kayıtlı kararlar

| Kayıt                                                     | Durum        | Konu                                                             |
| --------------------------------------------------------- | ------------ | ---------------------------------------------------------------- |
| [ADR-0001](0001-workspace-and-repository-boundaries.md)   | Kabul edildi | Çalışma alanı deposu ve bağımsız ürün/platform depoları          |
| [ADR-0002](0002-shared-engineering-foundation.md)         | Kabul edildi | Ortak teknik paketler ve mühendislik sözleşmesi                  |
| [ADR-0003](0003-building-blocks-build-and-ci.md)          | Kabul edildi | Building Blocks derleme ve CI temeli                             |
| [ADR-0004](0004-observability-first-package.md)           | Kabul edildi | İlk gözlemlenebilirlik paketi ve Free plan çalışma düzeni        |
| [ADR-0005](0005-central-administration.md)                | Kabul edildi | Merkezi Huzstudio yönetim paneli                                 |
| [ADR-0006](0006-http-api-contract.md)                     | Kabul edildi | HTTP API sözleşmesi                                              |
| [ADR-0007](0007-aspnetcore-error-and-trace-package.md)    | Kabul edildi | İlk ortak HTTP hata ve trace paketi                              |
| [ADR-0008](0008-csharp-source-layout.md)                  | Kabul edildi | Tek tip/dosya ve proje içi src kaynak kökü                       |
| [ADR-0009](0009-api-host-protection.md)                   | Kabul edildi | API host güvenliği ve kaynak sınırları                           |
| [ADR-0010](0010-local-platform-api-foundation.md)         | Kabul edildi | Yerel platform API başlangıç tasarımı                            |
| [ADR-0011](0011-bootstrap-nuget-feed.md)                  | Kabul edildi | İlk tüketici için sınırlı NuGet kaynağı                          |
| [ADR-0012](0012-identity-realm-separation.md)             | Kabul edildi | Ayrı yönetici kimliği/veritabanı ve kullanıcı SSO gereksinimleri |
| [ADR-0013](0013-self-hosted-identity-and-verification.md) | Kabul edildi | Kendi yönetilen kimlik, giriş yöntemleri ve doğrulama sınırı     |
| [ADR-0014](0014-identity-stack-proposal.md)               | Kabul edildi | Kendi yönetilen kimlik bileşenlerinin seçimi                     |
| [ADR-0015](0015-identity-api-storage-foundation.md)       | Kabul edildi | Ayrı kimlik API host ve PostgreSQL veri temeli                   |

| [ADR-0016](0016-public-registration-confirmation-api.md) | Kabul edildi | Genel kullanıcı kayıt ve e-posta doğrulama API'si |

## Uygulama önceliği

Auth ve ürün geliştirmesinden önce [ortak mühendislik temeli](../engineering-foundation.md)
uygulanır. Aşağıdaki alan kararları bu altyapı çalışmasından ayrı açık kalır.

## Açık kararlar ve sıra

Aşağıdakiler seçilmiş teknoloji veya uygulama işi değildir. Her karar somut ihtiyaçlar,
alternatifler, gerekçe, sonuçlar ve doğrulama ölçütleriyle kayda alınır.

| Sıra | Karar                                | Netleştirilecek konular                                                          |
| ---- | ------------------------------------ | -------------------------------------------------------------------------------- |
| 1    | Organizasyon ve erişim modeli        | Müşteri sınırı, üyelik, roller, ürün hakkı, davet ve sahiplik devri              |
| 2    | Kimlik ve oturum yaklaşımı           | Sağlayıcı, SSO, uygulama oturumları, MFA, çıkış/iptal ve mevcut kullanıcı geçişi |
| 3    | Veri sahipliğinin fiziksel karşılığı | Veri motoru, şema/veritabanı ayrımı, migration ve erişim kimlikleri              |
| 4    | API ve güven sınırları               | Gateway seçimi, major destek süresi, servis erişimi ve yetki iptali gecikmesi    |
| 5    | Çalıştırma ve dağıtım                | Yerel ortam, servis sayısı, hosting, sır yönetimi, CI/CD ve operasyon hedefleri  |
| 6    | İlk uygulama kapsamı                 | İlk akış, kabul ölçütleri, gerekli projeler ve legacy geçişinden ayrılan kapsam  |

URL, hata ve koleksiyon davranışları [ADR-0006](0006-http-api-contract.md) ile kararlaştırıldı;
ilk hata/trace uygulaması [ADR-0007](0007-aspnetcore-error-and-trace-package.md) ile tamamlandı.
Gateway seçimi, sürüm routing'i, cursor/idempotency ve kaynaklara özgü API ayrıntıları açık kalır.

Merkezi yönetimin izin matrisi, denetim gereksinimleri ve yönetim API sınırları
[ADR-0005](0005-central-administration.md) doğrultusunda bu kararlarla birlikte ele alınır.

İlk iki karar birlikte değerlendirilir; sağlayıcı seçimi organizasyon modelini gizlice belirlememelidir.
Mesaj kuyruğu, cache, orchestrator ve genel amaçlı ortak kütüphaneler ihtiyaç oluşunca değerlendirilir.

## Değişiklik süreci

1. Yeni karar için artan numarayla `NNNN-kisa-karar-adi.md` oluşturun.
2. Durumu `Öneri` olarak başlatın; bağlam, karar, alternatifler, sonuçlar ve açık noktaları yazın.
3. Mimariyi belirleyen proje sahibi incelemesiyle durumu `Kabul edildi` yapın.
4. İlgili sözleşmeyi ve bu dizini aynı değişiklikte güncelleyin.
5. Değişen kabul edilmiş kararın geçmiş gerekçesini silmeyin; yeni ADR ile önceki kaydı
   `Yerine ADR-NNNN geçti` olarak işaretleyin.

Açık kararlar varsayımla kalıcı teknoloji seçimine dönüştürülmez. Küçük belge düzeltmeleri
ayrı ADR gerektirmez. Birden fazla depoyu etkileyen uygulama işleri ilgili karar kaydına referans verir.

İlk iki alanın kesinleşen gereksinimleri [kimlik sözleşmesinde](../identity-access-contract.md)
kayıtlıdır; sağlayıcı/oturum uygulaması ve ayrıntılı izin matrisi açık kalır.

[ADR-0017](0017-public-auth-sessions-and-profile.md): Genel kullanıcı oturumu, merkezi profil ve Resend teslimi.

[ADR-0018](0018-r2-webp-media.md): R2 depolama, merkezi WebP işleme ve CDN erişim sınırı.

[ADR-0019](0019-admin-auth-and-permissions.md): Bağımsız yönetici girişi, korunan root ve izin yönetimi.

[ADR-0020](0020-nextjs-admin-and-bff.md): Next.js/Kumo yönetim arayüzü, ayrı sunucular ve BFF sınırı.

[ADR-0021](0021-user-management-and-optional-mfa.md): Kullanıcı erişim yönetimi, isteğe bağlı TOTP/kurtarma ve aşama sınırları.

[ADR-0022](0022-central-operations-dashboard.md): Merkezi operasyon ekranları, sınırlı telemetri sorguları ve sürekli uyarı kuralları.

[ADR-0023](0023-public-user-support.md): İzinlerle ayrılmış kullanıcı güvenlik görünümü ve görsel moderasyonu.

[ADR-0024](0024-shared-turnstile.md): Ortak Turnstile doğrulaması ve yeniden kullanılabilir form koruması.

[ADR-0025](0025-persistent-local-development.md): Kalıcı yerel veriler, anahtarlar ve tek komutla geliştirme lifecycle yönetimi.

[ADR-0026](0026-global-location-catalog.md): GeoNames kaynaklı küresel ortak lokasyon kataloğu ve admin yönetimi.

[ADR-0027](0027-profile-location-references.md): Genel kullanıcı profillerinin lokasyon kataloğuna GeoNames ID'leriyle bağlanması.

[ADR-0028](0028-auth-and-account-frontends.md): `auth.huzstudio.com` ve `account.huzstudio.com` için ayrı frontend ve depo sınırları.

[ADR-0029](0029-account-oidc-session.md): Auth sonrası ayrı account origin'ine OIDC/PKCE geçişi ve sunucuda doğrulanan account erişimi.

- [ADR-0030: Hesap dondurma ve 14 günlük silme](0030-account-lifecycle.md)

[ADR-0031](0031-dine-legacy-replacement.md): Dine legacy görünüm/davranış eşitliği, boş veriyle .NET/PostgreSQL/EF Core kurulumu ve merkezi auth/account/platform sınırları.

[ADR-0032](0032-dine-isolated-domains.md): Mevcut production'ı koruyan yeni Dine namespace'i ve sadece yerel ortama açık yayın akışı.

[ADR-0033](0033-dine-deleted-owner-retention.md): Kalıcı silinen hesabın Dine sahipliği, yayının kapanması ve 30 günlük işletme veri kurtarma süresi.

[ADR-0034](0034-hetzner-host-bootstrap.md): Hetzner Ubuntu host güvenliği, ayrı SSH operatörü ve Docker kurulum temeli.

[ADR-0035](0035-hetzner-backend-data-and-tls.md): Dört API için Hetzner PostgreSQL rol/DB izolasyonu, private TLS, ortam dosyaları ve public HTTPS hazırlığı.

[ADR-0036](0036-frontend-continuous-deployment.md): Admin, Account ve Auth için main push sonrası doğrulanan, kısıtlı SSH ile otomatik frontend dağıtımı.

[ADR-0037](0037-hetzner-monitoring.md): Backend sunucusunda özel TLS ve sınırlı kaynaklarla ayrı Grafana/Prometheus/Loki/Collector kurulumu.

[ADR-0038](0038-scoped-legacy-dine-import.md): Kullanıcının açık yetkisiyle tek legacy hesabının salt okunur kaynaktan ayrı kimlik/platform/Dine hedeflerine aktarımı.

[ADR-0039](0039-dine-primary-domain-cutover.md): Kullanıcının açık talebiyle v2 panelini ana Dine adresine alma; kesin DNS, OIDC/TLS ve legacy webhook koruması.

[ADR-0040](0040-mmos-primary-platform-host.md): MMOS'un kesin alt alan adını ana platform domaine taşıma; diğer preview adreslerini ve verileri koruma.

[ADR-0041](0041-dine-admin-read-management.md): Merkezi admin için Dine işletme listesi, detay ve sorunlar; ayrı okuma izni ve imzalı servis sınırı.

[ADR-0042](0042-dine-menu-visits.md): İlk menü ziyaret kaydı kararı; IP toplama bölümü ADR-0046 ile geçersiz kılındı.

[ADR-0043](0043-dine-admin-billing.md): Dine abonelik tablosu, kullanıcı/sahip ilişkisi, ödeme görünürlüğü ve kalıcı komut kaydıyla kontrollü iptal/yenileme, plan değişikliği ve iade.

[ADR-0044](0044-dine-remote-support.md): Dine işletme/içerik, yayın, domain,
medya, yedek ve iç destek notlarının ayrı yetkiler ve yönetici aktörüyle merkezi yönetimi.

- [ADR-0045: Yalıbahçe ana platform alt alan adı](0045-yalibahce-primary-platform-host.md)

[ADR-0046](0046-dine-menu-visits-no-ip.md): Menü ziyaretlerinde IP toplamama ve geçmiş IP sütununu migration ile kaldırma.

- [ADR-0047: Ortak uygulama dili](0047-shared-application-language.md)

- [ADR-0048: Origin IP ülke bilgisi](0048-origin-ip-country-hint.md)

- [ADR-0049: Auth, Account ve Dine uygulama ziyaretleri](0049-application-site-visits.md)

- [ADR-0050: Dine fiyat ve kupon yönetimi](0050-dine-commercial-catalog-management.md).
