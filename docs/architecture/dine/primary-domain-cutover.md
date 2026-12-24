# Dine ana panel adresine geçiş

Yetki: [ADR-0039](../decisions/0039-dine-primary-domain-cutover.md), 25 Ekim 2026
açık kullanıcı talebi. Bu işlem müşteri domainlerini veya verisini taşımaz.

## Gerçek geçiş sonucu — 25 Ekim 2026

Panel adresi geçişi tamamlandı. Cloudflare'da yalnız kesin
`dine.huzstudio.com A 192.0.2.10`, DNS-only, TTL 300 kaydı oluşturuldu.
İki authoritative nameserver ve yerel çözümleme yeni IP'yi döndürdü; public
HTTPS ana sayfa Nginx üzerinden 200. Zone wildcard envanteri değişmeden doğrulandı.
Private DNS önce/sonra kaydı `.assets/dine-primary-20261025/` altında Git dışındadır.

- Web `76590d27c49af823de6f4b58bd44a6c96ea45392`:
  [kalite ve tarayıcı kontrolleri](https://github.com/berkayhuz/huzstudio-dine-web/actions/runs/40221361334),
  [gerçek dağıtım](https://github.com/berkayhuz/huzstudio-dine-web/actions/runs/40221799390)
  başarılı. 272 test, lint/typecheck/style/format ve production build geçti.
- Platform `b315ccd`:
  [Linux/macOS, Docker, PostgreSQL ve dağıtım](https://github.com/berkayhuz/huzstudio-platform/actions/runs/40221431822)
  başarılı. Yerel 52 non-PostgreSQL ve 58 gerçek PostgreSQL/HTTP testi de geçti.
  Yeni Public API readiness sonrası kesin ana callback, mevcut Dine client'ına
  additive CLI ile eklendi; PKCE/scope/audience ve diğer callback'ler korundu.
- Dine backend public origin ve Turnstile izin listesi; Auth hedefi; web app/QR/site
  origin'leri ana adrese alındı. Cookie/Polar/R2/introspection anahtarları değişmedi.
  Dine HTTPS readiness, frontend healthy container ve Nginx kontrolleri geçti.
- Yeni domainin ana sayfa/robots/sitemap yanıtları 200, giriş 307 ve merkezi giriş
  ekranı 200; callback kesin ana domaini ve S256'yı kullanıyor. Transaction cookie
  Secure/HttpOnly/host-only. Doğrudan iç route 404, yetkisiz API session 401.
- Eski v2 adresi path/query koruyarak 307 ile ana adrese gider. Eski auth callback'i
  302 ile yeni giriş başlatır; tek kullanımlık code/query yeni hosta aktarılmaz.
- Legacy webhook yolu gerçek upstream'den GET 405 döndürdü. İlk denemede Nginx'in
  varsayılan upstream certificate depth'i tam zinciri doğrulayamadığı için 502
  oluştu; `proxy_ssl_verify_depth 4` ile düzeltildi. TLS/hostname/CA doğrulaması
  açık kaldı. Gerçek webhook olayı veya ödeme gönderilmedi.
- Safari'deki mevcut gerçek oturumla yeni ana domainin korunan paneli açıldı.
  İlk giriş sonrası legacy ve yeni oturum çerezleri Nginx'in varsayılan request
  header sınırında 400 üretti. Yalnız ana Dine hostunda
  `large_client_header_buffers 4 16k` uygulandı; çerez silmeden gerçek panel açıldı.
  Sentetik 10.000 byte cookie 200, 20.000 byte cookie 400 kontrolü geçti.
  Bu gözlem MMOS'un bütün ürün işlemleri veya yeniden parola girişi kabulü değildir.

Robots/sitemap yeni origin'i kullanıyor; dinamik ana sayfa mevcut kaynak davranışı
gereği canonical etiketi üretmiyor. Statik marketing metadata yapılandırması ana
domaini kullanır; bu görev genel bir SEO düzenlemesi yapmadı.

13 ops testi geçti. Kaynak, runtime ve DNS geri dönüş kayıtları korundu. Legacy
kaynak/deployment/veri/bucket ve MMOS özel domaini değiştirilmedi. Restoran
preview namespace'i aynı kaldı. Tam ödeme/özel domain/MMOS ürün akışları ve tam
felaket kurtarma kabulü hâlâ ayrı işlerdir.

## Hazırlık ve sıra

1. Yeni web build/deploy kaynağı, canonical origin ve deployment verifier
   `https://dine.huzstudio.com` kullanır. PublicApi'nin additive callback komutu
   yalnız kesin ana/v2 HTTPS callback'lerini kabul eder. Mevcut client, audience,
   scope ve zorunlu PKCE değişmez.
2. Frontend hostunda `dine.huzstudio.com` için ayrı DNS-01 Let's Encrypt sertifikası
   hazırlanır. Mevcut v2/preview sertifikası ve wildcard namespace'i korunur.
3. Private geri dönüş kopyaları:
   frontend `/var/lib/huzstudio/frontend-deploy/dine-primary-20261025/`,
   backend `/var/lib/huzstudio/deploy/dine-primary-20261025/` altında root-only.
   Kaynak env değerleri veya credential'lar belgeye/Git'e çıkarılmaz.
4. PublicApi'nin kendi runtime konfigürasyonuyla
   `--add-dine-redirect https://dine.huzstudio.com/auth/callback` çalıştırılır.
   Auth runtime `AUTH_DINE_ORIGIN`, Dine web `DINE_APP_ORIGIN`, `QR_PUBLIC_ORIGIN`,
   `NEXT_PUBLIC_SITE_URL`; Dine backend `Dine__PublicOrigin` ve kesin Turnstile
   hostname ayarı ana adrese alınır. Cookie/token anahtarları korunur.
5. Doğrulanmış yeni web imajı ve Nginx konfigürasyonu etkinleştirilir. Canonical
   build arg runtime ile aynı olmalıdır. Frontend deploy kilidiyle çakışma önlenir.
6. DNS değişmeden `curl --resolve dine.huzstudio.com:443:192.0.2.10` ile TLS,
   ana sayfa, canonical, login redirect ve legacy webhook rotası sınanır. Eski
   v2 callback'inin query/code'u yeni hosta aktarılmadan yeni giriş başlatılır.
7. DNS API'de eski kesin kayıt ve wildcard snapshot'ı özel operatör alanında
   saklanır. İlk envanterde kesin `dine` kaydı yoktur; wildcard CNAME üzerinden
   Vercel'e gider. Yalnız `dine.huzstudio.com A 192.0.2.10` DNS-only kaydı eklenir.
   İşlemden hemen önce bu durum yeniden karşılaştırılır; bilinmeyen kayıt ezilmez.
8. Authoritative DNS, public HTTPS, v2 yönlendirmesi, OIDC ve webhook kontrolü
   tekrar edilir. MMOS/diğer özel domainlere ve zone wildcard'ına dokunulmaz.

## Eski Polar webhook'u

Ana panel hostundaki yalnız `/api/polar/webhook` eski Vercel DNS hedefine proxy
edilir. TLS SNI/Host `dine.huzstudio.com`, CA doğrulaması açık; method/body/signature
korunur. Upstream yeni ana DNS adıyla çözülmediğinden yönlendirme döngüsü oluşmaz.
Eski deployment/domain Vercel'den kaldırılmamalıdır; bu compatibility yolu ona
bağımlıdır. Yeni Polar webhook'u API hostunda kalır. Başarılı GET 405 kontrolü
rotayı kanıtlar, gerçek ödeme/webhook teslimatı kabulü değildir.

## Geri dönüş

DNS sonrası sorunda önce yalnız yeni kesin A kaydı kaldırılarak eski wildcard
çözümlemesine dönülür; başka kayıt silinmez. Yeni sistemde yazılan veriler korunur.
DNS önbelleği nedeniyle geri dönüş anlık değildir. Root-only frontend/backend
env ve Nginx kopyaları geri yüklenir; Nginx testten sonra reload edilir. İmaj
geri dönüşü kayıtlı önceki pin'le ve standart deploy prosedürüyle yapılır.
Yeni callback'in additive kaydı tek başına eski çalışma biçimini bozmaz.

Gerçek kullanıcı girişi/ürün işlemleri, Polar ödeme ve tam felaket kurtarma kabulü
bu adres geçişinden bağımsız açık kapılar olarak izlenir.
