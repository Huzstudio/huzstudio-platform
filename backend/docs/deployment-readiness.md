# İki sunuculu dağıtım hazırlığı

Bu dosya canlı dağıtım kanıtı değildir. Henüz Hetzner sunucuları/IP/DNS/sertifikalar ve kalıcı
veri işletimi sağlanmadı. Local Grafana all-in-one imajı production'a taşınmayacaktır.

## Yerleşim

Backend sunucusu: API gateway/reverse proxy, PublicApi, AdminApi, PlatformApi; ayrı PostgreSQL
veritabanı/runtime/migrator credential'ları. Frontend sunucusu: admin Next.js/BFF ve gelecekteki
diğer frontend uygulamaları. BFF HTTPS üzerinden api.huzstudio.com'a bağlanır; DB'ye bağlanmaz.

ops/deployment/backend.compose.yml üç backend'i ayrı non-root/read-only imaj olarak hazırlar.
Dockerfile.backend PROJECT build argümanı ile her host'u bağımsız publish eder. Runtime yalnız
explicit operator-owned dış env dosyaları ve ayrı private mount'lar kullanır; image'a sır yazılmaz.
Env dosyaları0600/private dizinler0700 ve uygulama UID'sine ait olmalıdır. Compose mount /private;
public/admin/platform farklı fiziksel dizin olmalıdır. Volume izinleri otomatik gevşetilmez.

Gerekli private env ayarları:

- Her host: Platform servis adı/sürümü; ApiProtection__AllowedHosts__0=api.huzstudio.com,
  ek internal hostname'ler velocalhost; RequireHttps=true. Kestrel certificate path/password ve
  doğru HTTPS listen portu. TrustedProxies boş; örnek gateway upstream'e HTTPS bağlanır.
- Public: Identity__RuntimeConnectionString (VerifyFull), PublicAuth__Issuer=https://api.huzstudio.com/,
  Locations__BaseAddress=https://api.huzstudio.com/ (or a private HTTPS PlatformApi origin),
  IdentityKeys__Directory=/private/identity, ayrı IdentityKeys__ProtectionCertificatePath/Password,
  PublicAuth__SigningCertificatePath/Password, PublicAuth__EncryptionCertificatePath/Password;
  Delivery__Mode=Resend, Resend__ApiKey/FromEmail/FromName; R2 ortam ayarları medya belgesindeki gibi.
- Admin: kendi Identity__RuntimeConnectionString, AdminIdentity__Directory=/private/identity,
  ayrı AdminIdentity__ProtectionCertificatePath/Password, AdminDelivery__Mode=Resend, kendi mail
  ayarları; Management__SigningKey, ayrı Management__PlatformSigningKey, Management__PublicBaseUrl ve Management__PlatformBaseUrl.
- Platform: Organizations__RuntimeConnectionString(VerifyFull), Organizations__KeyDirectory=/private/keys,
  Organizations__ProtectionCertificatePath/Password, Management__PlatformSigningKey.
- İki kimlik host'unda Management__SigningKey eşleşir. Admin ve PlatformApi arasında ayrı
  Management__PlatformSigningKey paylaşılır; public host bu anahtarı almaz. Audience de public/platform
  ayrıdır. Frontend bu anahtarların hiçbirine erişmez.
- PublicApi lokasyon alanı içeren kayıt/profil yazmalarında sabit `Locations__BaseAddress` hedefini
  çağırır. Production hedefi HTTPS olmalı ve yalnız PlatformApi'ye ağ çıkışı/firewall ile sınırlandırılmalıdır;
  redirect/retry yoktur. Hedefe ulaşılamazsa profil yazması503 döner. Local loopback ayarı geliştirme
  lifecycle'ı tarafından sağlanır.
- Üç host: Operations__TelemetryEnabled açık kullanılacaksa Operations__OtlpEndpoint HTTPS privatecollector.
  Admin Operations__GrafanaOrigin ve salt okunur Operations__GrafanaReadToken. Telemetry endpoint'lerini
  dışarı yayınlamayın; grafana auth/retention/backup ayrı işletim kararıdır.

DB owner/CREATE/role yönetimi runtime'a verilmez. Migration ayrı private migrator env ile imajın
--migrate komutudur; normalstartup migration yapmaz. Bootstrap yalnız AdminApi --bootstrap ve
AdminBootstrap__Email ile açık operatör işlemidir; MFA/kullanıcı parolası kodda/env'de seed edilmez.
Ayrı migrationenv'den sonra runtimeenv'ye dönülür; owner credential runtimecontainer'da kalmaz.

## Gateway ve frontend

api.nginx.conf.example HTTPS server içine alınacak başlangıç şablonudur. Upstream sertifika
isimleri/CA yolu gerçek kurulumla eşleşmelidir; doğrulamayı kapatmayın. /internal dış dünyaya404;
sadece açık auth/admin/protokol yolları yayınlanır. OIDC discovery'nin döndürdüğü jwks_uri de
ayrıca whiteliste alınmalı ve code/PKCE/refresh akışı dışgateway üzerinden sınanmalıdır.
Şablon tek başına tam nginx/ACME/firewall kurmaz. HTTPS HSTS/TLS policy gerçek ortamda ayarlanır.

Frontend uygulaması standalone Next.js image ile ayrı sunucuda çalışır. Runtime:
ADMIN_APP_ORIGIN=https://admin.huzstudio.com; ADMIN_BACKEND_ORIGIN=https://api.huzstudio.com;
ADMIN_LOCAL_BACKEND=false. Reverse proxy admin HTML/RSC/API'lerini cache etmez, Host/Origin
korur ve kendi TLS/rate-limit/body/süre bütçelerini uygular. Domaincookie ve wildcardCORS açılmaz.
Admin BFF yeni backend yollarını izinli eşlemelerle desteklemelidir (admin-integration-v2.md).

## Canlıya geçmeden gerekli bilgiler ve doğrulama

Sunucu IP/SSH kullanıcı/anahtar erişimi, OS/kaynaklar ve private ağ; gerçek DNS yönetim yöntemi;
backend internalDNS/TLS güven zinciri; PostgreSQL/R2/keyring backup ve restore hedefleri; Resend
SPF/DKIM/DMARC; telemetry retention ve alert hedefleri belirlenmeli. Sırları sohbete/Git'e yazmayın.
Kontroller: TLS/host/proxy; dışgateway SSO/MFA/admin izolasyonu; özel yönetim yollarının kapalı olması;
DB/migrator ayrımı; backup+key restore tatbikatı; deploy/rollback imaj sürümleri; temsili yük testi.
Sunucu bilgisi olmadan bu işlemleri yapılmış saymayın veya production diye raporlamayın.

Private upstream TLS CA zinciri uygulama container'larının da güven deposunda bulunmalıdır;
.NET SSL_CERT_FILE=/private/trust/ca-bundle.pem gibi açık CA bundle yolu veya doğrulanmış
base-image trust kurulumu kullanılır. Sertifika doğrulamasını kapatan HttpClient ayarı eklenmez.

Operasyon sağlık paneli için AdminApi ortamında üç Operations__Services__{service-name}
HTTPS origin’i ayrıca verilmelidir. Eksik hedefler bilinmiyor gösterilir. Ayrıntılar
[operasyon sözleşmesinde](operations-dashboard.md). Eşikler/retention/uyarı alıcıları canlı
ortama geçmeden yük ve kapasite hedefleriyle değerlendirilmelidir.

## Operatör ön kontrolü ve kurtarma

[Canlı işletim prosedürü](production-runbook.md) sürüm/migration/rollback, DB+anahtar+R2
yedek kapsamı ve alıcı doğrulamasını tanımlar. `scripts/verify-deployment.py` ayrı private
production env dosyalarını sırları göstermeden denetler; CI negatif durumlarını test eder.
İki kimlik hostunda Turnstile__Enabled=true, SiteKey, SecretKey ve AllowedHostnames listesi gerekir.
Frontend hostname listesi ile Cloudflare widget hostname ayarı eşleşmelidir.

## Tireli ortam ayarlarının korunması

`Dockerfile.backend`, publish sırasında `UseAppHost=true` ile üretilen native .NET
başlatıcısını `/app/huzstudio-backend` olarak kopyalar ve exec-form ENTRYPOINT ile
doğrudan çalıştırır. Böylece `Operations__Services__huzstudio-platform-api` gibi
adlar bir POSIX kabuğunun ortam filtresinden geçmez. Projeyi seçen `PROJECT` build
argümanı korunur; DLL/runtimeconfig/deps dosyaları özgün adlarıyla aynı dizinde kalır.
Çalışma anında assembly seçen shell betiği veya `HUZSTUDIO_ASSEMBLY` kullanılmaz.

`python3 scripts/verify-backend-entrypoint.py`, production Dockerfile'dan izole
bir imaj oluşturur. Üç tireli ayarın yalnız container tanımında değil gerçek PID 1
ortamında da korunduğunu; non-root/read-only çalışmayı, readiness'i ve SIGTERM ile
başarılı kapanışı sınar. Linux CI foundation job'unda da zorunludur.
