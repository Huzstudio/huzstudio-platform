# Hetzner dört API dağıtımı ve HTTPS durumu

Tarih: 25 Ekim 2026. Frontend güncellemesi: [otomatik dağıtım kabulü](#frontend-otomatik-dağıtım-kabulü). Karar: [ADR-0035](decisions/0035-hetzner-backend-data-and-tls.md).
İşletim komutları ve yapılandırma kaynağı: [ops/hetzner](../../ops/hetzner/README.md).

## Tamamlanan gerçek kurulum

Ubuntu backend sunucusunda PostgreSQL 18 tek cluster'ı, dört ayrı veritabanı
(`huz_public`, `huz_admin`, `huz_platform`, `huz_dine`) ve sekiz owner/runtime rolü
oluşturuldu. Her API yalnız kendi DB credential'ını alır; migrator env dosyaları
runtime'dan ayrıdır. Dört uygulama veritabanının migration'ları uygulandı. Platform
veritabanına CC BY 4.0 lisanslı 5.619.949 GeoNames kaydı aktarıldı; ürün veritabanlarında
kullanıcı/müşteri verisi yoktur. Kalıcı PostgreSQL volume'ü vardır; host portu yayınlanmaz.

Private CA, dört API için ayrı HTTPS PFX, Public/Admin/Platform için ayrı Data
Protection koruma PFX ve Public OIDC için ayrı signing/encryption PFX üretildi.
Kalıcı keyring dizinleri servis başına ayrıdır. Runtime dosyaları Git dışında
0600/root; private mount'lar UID 1654/0700, PFX'ler UID 1654/0600 olarak hazırdır.
Private CA private key'i veya başka realm private dosyaları API'lere verilmez.

Public edge `https://api.huzstudio.com` üzerinde Let's Encrypt sertifikası alındı;
mevcut sertifika son tarihi **22 Ocak 2027**. ACME yenileme timer'ı ve nginx reload
hook'u etkin. Private PFX'ler bu ACME yenilemesinin parçası değildir; rotasyonları
ayrıca işletilmelidir. Kullanıcı mevcut Dine'ın `api` adresini kullanmadığını
bildirdi ve Cloudflare'da yalnız `api` için DNS-only A kaydını yeni IP'ye ekledi.
Kök/wildcard/Dine/MX/TXT kayıtlarına ve legacy uygulamaya bu görevde dokunulmadı.

Yeni Dine web ingress'i ayrı `huz-frontend` sunucusunda `dine-v2.huzstudio.com` ve
`*.preview-dine.huzstudio.com` için çalışır. Let's Encrypt sertifikası iki adı da kapsar
ve **23 Ocak 2027** tarihinde sona erer. Wildcard DNS-01 yenilemesi için Certbot
Cloudflare eklentisi ve `/etc/letsencrypt/cloudflare-dine-v2.ini` root-only (0600)
kimlik bilgisi kullanılır; `certbot.timer` etkindir. Sertifika yenileme provası deploy
hook'u çalıştırarak başarılı oldu. `ops/hetzner/frontends.conf` sunucuya eşitlendi,
Nginx test edilip yeniden yüklendi. Dışarıdan Dine paneli ve rastgele bir preview alt
alan adı HTTPS/TLS doğrulamasıyla HTTP 200 döndürdü. Legacy Dine alan adları ve kayıtları
değiştirilmedi.

## Gerçek doğrulama kanıtı

25 Ekim 2026 Polar güncellemesi: Dine v2 runtime'ı yeni, ayrı production organization
token ve webhook secret ile canlı Polar kataloğuna bağlandı. Aylık/yıllık canlı ürünler
eşlendi; fiyat endpoint'i 499 TL / 4.999 TL ile 200 döndürdü. Yeni webhook secret ile
veri değiştirmeyen imzalı kontrol 202, hatalı imza 403; private preflight ve Dine HTTPS
readiness başarılıdır. Canlı checkout anahtarı kullanıcının 25 Ekim 2026 açık talebiyle
açıldı; yeniden başlatma sonrası çalışan container ayarı ve readiness doğrulandı. Gerçek
ödeme ve Polar'dan abonelik teslimatı doğrulanmış sayılmaz. Legacy token/webhook korunur. Sırlar yalnız
sunucunun root-only runtime dosyasındadır. Ayrıntılar
[işletim güncellemesindedir](../../ops/hetzner/README.md#dine-polar-production-güncellemesi--25-ekim-2026).

- Dört runtime rolü kendi DB'sine `VerifyFull` ile bağlandı; TLS oturumu doğrulandı.
- Dört rolde cleartext, yanlış TLS hostname, CREATE TABLE, CREATE ROLE ve diğer
  üç DB'ye bağlantı reddedildi (toplam 12 çapraz DB denemesi).
- Her owner'ın oluşturduğu sentetik tablo/sequence üzerinde runtime DML başarılı;
  default grant'lar gerçek SQL ile doğrulandı. Sentetik tablolar kaldırıldı.
- DB container restart sonrasında dört DB ve aynı izin/TLS testleri tekrar geçti.
- Dört private env/PFX izinleri, zincir/hostname/ömrü ve bağımsız anahtarlar doğrulandı.
  Her realm'in private mount'ları UID 1654 ile okunabilir olarak ayrıca kontrol edildi.
- Compose servisleri `read_only`, yalnız gerekli private mount, `noexec,nosuid` tmpfs,
  capabilities kapalı ve kaynak limitleriyle çalışır. `tmpfs` Compose tanımı gerçek
  container'da da doğrulandı.
- Public, Admin, Platform ve Dine container'ları tam kaynak commit'lerine pinlendi;
  private CA doğrulamasıyla dört `/health/ready` kontrolü 200 döndürdü.
- Platform ve Dine GitHub Actions deploy job'ları başarılı tamamlandı. Nginx yapılandırması
  test edilip yeniden yüklendi; `https://api.huzstudio.com` rotaları açık.
- Dışarıdan OIDC issuer `https://api.huzstudio.com/` olarak doğrulandı. Public ve Admin
  Turnstile challenge uçları etkin yanıt verdi; lokasyon kaynağı 5.619.949 kayıt bildirdi.
  Yetkisiz Dine oturum isteği 401; `/internal` ve tanımsız yollar 404; HTTP 308 döndürdü.
- Public profil R2 private bucket'ında ve Dine'ın yeni private R2 bucket'ında sentetik
  görsel/nesne yükleme, okuma ve silme doğrulandı. Eski Dine bucket/CDN kullanılmadı.
- `certbot renew --dry-run --run-deploy-hooks --no-random-sleep-on-renew` başarılı;
  deploy hook `nginx -t` ve reload çalıştırdı.
- UFW'de IPv4/IPv6 TCP 22/80/443 açık. Public edge host nginx'tir; DB/özel API
  portları internet yayını değildir. DOCKER-USER dış container erişim kuralı korunur.

Bu kontroller backend'lerin çalıştığını ve dış HTTPS yönlendirmesini doğrular. Yedekleme/
geri yükleme, ilk Admin hesabı ve gerçek tarayıcı Turnstile akışı tamamlanmadan sistem
production kabulü olarak değerlendirilmemelidir.

## Kalan işler ve servis sınırları

Resend API anahtarı ve sender adresi Public/Admin runtime env dosyalarına eklendi; gerçek
e-posta gönderilmedi. Admin ilk hesap daveti, kullanılabilir aktivasyon ekranı gelene kadar
bekletildi: `admin.huzstudio.com` ve `/activate` şu anda 404 dönüyor. Turnstile site/secret
key çifti aynı widget'tan Public/Admin/Dine runtime dosyalarına eklendi. Dış challenge
uçlarında Turnstile etkinliği doğrulandı; kullanıcı tarayıcısından gerçek doğrulama token'ı
ile bir akış çalıştırılmadı. Cloudflare
widget Hostname Management listesi `auth.huzstudio.com`, `admin.huzstudio.com` ve
`dine-v2.huzstudio.com` adresini kapsamalıdır; listede kök `huzstudio.com` varsa
Cloudflare belgelerine göre alt alan adlarını da kapsar. Public için kullanıcı tarafından
oluşturulan `huzstudio-public-profile-private` private bucket'ı ve nesne erişimli S3 anahtar
çifti runtime env'e eklendi ve put/get/delete smoke testi geçti. Dine için kullanıcının verdiği Polar sandbox token,
webhook secret ve aylık/yıllık sandbox ürün kimlikleri Dine runtime env'e eklendi.
Canlı checkout kapalı; Data Protection için Dine'e özel PFX ve kalıcı keyring oluşturuldu.
Harici Polar checkout/webhook/ödeme isteği yapılmadı. Legacy Paddle ve Supabase bilgileri
yeni backend'e kopyalanmadı. Kullanıcı `cdn.huzstudio.com` custom domain'inin mevcut
`huzstudio-dine-bucket`'a bağlı olduğunu belirtti. Yeni Dine backend'inin bu bucket'a yazması
engellendi. Kullanıcının oluşturduğu `huzstudio-dine-next-assets` private bucket'ı için
S3 Access Key ID/Secret çifti Dine runtime env'e eklendi; R2 yönetim token'ı sunucuya
kopyalanmadı. R2 put/get/delete doğrulaması geçti. Yeni bucket'a
CDN/custom domain bağlanmadı; legacy bucket/domain değişmedi.
Dine API görselleri erişim kontrollü önizleme rotalarından sunar. Public profil medyası için
ayrı private bucket/credential gerekir.
Polar canlı ödeme kapalıdır; production credential'ları eklenmemiştir. Account OIDC istemcisi
ve Dine client/resource kaydı tamamlandı. Dört release imajı sunucuda çalışır. GitHub Actions
deploy anahtarları kısıtlı `deploy-user` kullanıcısını kullanır; Platform ve Dine depolarındaki
`HETZNER_DEPLOY_ENABLED` değişkenleri açıldı. `main` dalına push, kontroller başarılıysa
otomatik dağıtım yapar. Root operasyon düzeltmesi `0644213` ile commit/push edildi.

Henüz sunucu dışı şifreli yedek/restore tatbikatı yoktur; Hetzner backup özelliği de kapalıdır.
Admin web paneli/aktivasyon sayfası yayına alınmalı ve ilk davet bundan sonra gönderilmelidir.
Turnstile tarayıcı akışı, Resend gerçek teslimi, private sertifika/keyring rotasyonu ve
yük testi ayrıca kabul edilmelidir. Konuşmada paylaşılan credential'ları production öncesi
yenileyin. API'ler şu an backend geliştirme ve kabul ortamı olarak çalışır.

## Frontend otomatik dağıtım kabulü

25 Ekim 2026 tarihinde [ADR-0036](decisions/0036-frontend-continuous-deployment.md)
uygulandı. Ayrı frontend hostundaki Admin, Account ve Auth artık kendi `main`
push CI kontrolleri başarılı olduğunda otomatik dağıtılır. Backend'teki mevcut
Platform ve Dine deploy job'larının son çalışmaları da başarılı doğrulandı.
Legacy Dine ve yeni Dine web bu değişikliğe dahil değildir.

Gerçek frontend kabul çalışmaları:

| Uygulama | Kaynak commit                              | Başarılı Actions çalışması                                                             |
| -------- | ------------------------------------------ | -------------------------------------------------------------------------------------- |
| Account  | `16a291c4dc4d064e4eff8df58ca7a32a3d0e6b84` | [40179649234](https://github.com/berkayhuz/huzstudio-account/actions/runs/40179649234) |
| Admin    | `c57200b1535ef7e48183534849477ca0a8d650c8` | [40179650074](https://github.com/berkayhuz/huzstudio-admin/actions/runs/40179650074)   |
| Auth     | `60617e6ed81188baac3e9b00522a1800c928cc28` | [40179852317](https://github.com/berkayhuz/huzstudio-auth/actions/runs/40179852317)    |

Account/Admin push ile dağıtıldı. Auth'un ilk push çalışması, etkinleştirme
değişkeni aynı anda hazırlanırken başladığı için deploy adımını atladı;
değişken tamamlandıktan sonra aynı `main` commit'i `workflow_dispatch` ile
başarıyla dağıtıldı. Üç depoda da `HETZNER_DEPLOY_ENABLED=true` hazırdır.

Üç CI'da audit, tip/lint/format, birim ve browser sınır testleri, build ve Docker
kontrolleri geçti. Sadece izole gerçek mail/backend gerektiren testler mevcut CI
sözleşmesine göre atlanır. Sunucuda üç image SHA ve healthy container durumu
kontrol edildi. HTTPS root istekleri 307, `/activate` Admin ve `/signin` Auth
istekleri 200 döndü. Yukarıdaki daha eski Admin aktivasyon 404 notu bu kabul ile
aşılmıştır; ilk Admin daveti bu görevde oluşturulmadı veya gönderilmedi.

Root sahipli frontend helper için beş izole test başarılı: yanlış SSH komutu ve
uygulama reddi, boş/geçersiz arşiv isteği reddi, imaj revision/repo kontrolü,
başarılı rollout ve readiness hatasında önceki sürüme dönüş. Gerçek üç CI
anahtarıyla genel `id` komutu forced command tarafından reddedildi. `huzci`
Docker veya genel sudo grubunda değildir. `sshd -t`, sınırlı sudoers kontrolü ve
Compose config kontrolü geçti. Private anahtarların yerel geçici kopyaları silindi;
runtime sırları sunucuda kaldı. Kurulum ve geri dönüş prosedürü
[ops belgesindedir](../../ops/hetzner/README.md#otomatik-frontend-dağıtımı).

## Canlı operasyon izleme kabulü

25 Ekim 2026 tarihinde [ADR-0037](decisions/0037-hetzner-monitoring.md) kapsamında
backend hostunda ayrı Grafana 13.2.4, Prometheus 3.15.1, Loki 3.7.9 ve Collector
0.163.2 kuruldu. Dört imaj resmi manifest digest'lerine pinlendi. Kaynak ve
tekrar çalıştırılabilir kurulum/kabul prosedürü
[monitoring dizinindedir](../../ops/hetzner/monitoring/README.md).

- AdminApi'de üç private HTTPS sağlık hedefi, TLS Grafana origin'i ve yalnız
  Viewer service-account token'ı tanımlandı. Public/Platform/Admin API'lerde
  TLS OTLP gönderimi etkinleştirildi; root-only runtime dosyaları ve önceki
  konfigürasyon yedekleri sunucuda tutuldu. DB/keyring/oturum verisi değişmedi.
- Eski `Platform__ServiceName=huzstudio-public/platform/admin` isimleri panelin
  sorguladığı `huzstudio-identity-public`, `huzstudio-platform-api`,
  `huzstudio-identity-admin` adlarıyla eşleştirildi. İlk host provision kaynağı da
  düzeltildi; Dine runtime/legacy uygulama değiştirilmedi.
- Gerçek özel CA/hostname doğrulamasıyla üç readiness 200. Her servisten
  HTTP sayaç/histogramı, süreç CPU/bellek/readiness, kendi DB boyutu/bağlantı/
  available örnekleri ve gerçek Loki HTTP logları Viewer üzerinden okundu.
- 21 Prometheus kuralı config/promtool kontrolünden geçti ve değerlendiriliyor.
  Canlı Safari Operasyon → Uyarılar ekranında kurallar ve firing geçmişi görüldü.
  İlk kurulum/soğuk başlangıç sırasında oluşan telemetri/yavaş yanıt örnekleri
  silinmedi veya sağlıklıymış gibi değiştirilmedi; son kabulde firing sayısı 0'dı.
- Viewer token'ı sorgu çalıştırırken service-account yönetim okuması 403 döndürdü.
  Monitoring portları public bind edilmedi; yalnız Grafana operatör portu
  loopback 13030'dadır. CPU/bellek/pid/log sınırları, OOM ve otomatik restart
  kontrolleri geçti. Hostta yaklaşık 2,4 GB kullanılabilir RAM ve 23 GB boş disk vardı.
- Dört izleme container'ı kontrollü yeniden başlatıldı. Önceki timestamp'teki
  Prometheus ve Loki örnekleri aynen korundu; mevcut Viewer credential ve
  provisioned datasource'larla bütün veri kontrolleri yeniden geçti.
- API'lerin önceki MFA çalışmasının `c2da2db` image'ına otomatik rollout'u da
  monitoring env ayarlarını korudu. Kurulum gelecekteki GitHub image dağıtımlarını
  devre dışı bırakmaz.

Grafik geçmişi veri toplamaya başlandıktan sonra oluşur; eski günler geriye dönük
üretilmez. Uyarılar gerçek eşikleri gösterir; e-posta/SMS/Slack bildirimi eklenmedi.
Prometheus 7 gün/2 GB, Loki 72 saat retention kullanır. Monitoring tek host/kalıcı
volume üzerindedir; HA veya sunucu dışı yedek olarak sunulmaz. Uygulama verisi ve
private anahtarlar için önceki yedek/restore kabul işleri ayrıca geçerlidir.

## Ortak dil altyapısının elle dağıtımı — 28 Ekim 2026

Kullanıcı, Actions ödeme/harcama engelinden sonra sunucuya elle dağıtımı açıkça istedi.
Canlı Public/Account/Dine commit'leri yerel main'den ayrılmıştı. Yeni sürümlerde canlı
mail/iletişim tercihi ve duyuru özellikleri korundu; çalışma ağaçlarındaki ilgisiz
kullanıcı değişiklikleri alınmadı. Yalnız Public Identity API ve üç müşteri arayüzü güncellendi.
Admin/Platform/Dine API, DNS, runtime sırları ve müşteri verileri değiştirilmedi.

| Servis          | Dağıtılan kaynak commit                    |
| --------------- | ------------------------------------------ |
| Public Identity | `ea13fd10a45cff67ac27b47f82e7ffa957e16f73` |
| Auth            | `9da9e856d15cbef44210c9c8acf27abcec7f93aa` |
| Account         | `55262ec336e2ec657f1cd659c8f01a31164b9774` |
| Dine web        | `8bf364b8323feb061d620adb1e6b3e4843d55259` |

İmajlar temiz Git arşivinden Linux amd64 olarak derlendi, revision/source etiketleriyle
mevcut kilitli ve geri dönüşlü deploy araçlarından kuruldu. Account/Dine Dockerfile'ları
npm kurulumundan önce vendored ortak paketi kopyalayacak şekilde düzeltildi. Birleşmiş
backend'de locked restore, Release build/format, 56 normal test ve 65 gerçek PostgreSQL/
HTTP testi; Account'ta 17 ve Dine'da 287 unit testi, lint/typecheck/format ve build geçti.
Önceki üç uygulamalı dil browser kabulü ve bu yayın için Docker production build'leri başarılıdır.
Yeni dil tercihi migration gerektirmedi; canlı veritabanına migration uygulanmadı.

Dört yeni container sağlıklıdır; Public HTTPS readiness geçti. Dışarıdan yeni tercihler
endpoint'i anonim kullanıcıya 401, Account `/language` oturum açmayana 307, Auth ve Dine
sayfaları 200 verdi. Canlı kullanıcının dil tercihini değiştiren test veya gerçek mail/ödeme
isteği gönderilmedi.

DNS-only topoloji için ADR-0048 native Nginx ülke eşlemesi kuruldu: 1.013.129 IPv4/IPv6
CIDR kaydı, kaynak/hash/tarih manifesti ve önceki dosyaların root-only yedeği vardır.
`nginx -t` ve reload başarılı; izole native Nginx kontrolünde US/TR ve private/unknown
fallback doğrulandı. Dış Auth isteğinde farklı tarayıcı dilleri ve sahte ülke başlıkları
aynı gerçek IP ülkesini kullandı; ülke başlığı olmayan loopback isteklerinde tr/en
tarayıcı fallback'i ayrı ayrı geçti. Nginx ve derleyici/deploy araçlarının 20 testi başarılıdır.
Country verisi ziyaretçi IP'leri dışarı gönderilmeden yerelde kullanılır. Actions hesap
engeli devam eder; bu kabul elle yapılan dağıtıma aittir.

Son tam-yanıt kontrolünde izole Nginx test sürecinin varsayılan geçici dizin
sahipliğini `nobody` yapması nedeniyle büyük Dine yanıtı yarıda kesildi.
Yalnız `/var/lib/nginx/{body,proxy,fastcgi,uwsgi,scgi}` sahipliği ana servis
kullanıcısı `www-data` olarak geri alındı. `nginx -t` ve Dine'ın 329.239 byte
boyutundaki eksiksiz HTML yanıtı 200 ile yeniden doğrulandı; Auth'ın tam yanıtı
da 200'dür. Gelecek izole Nginx testleri kendi tüm temp-path direktiflerini
özel test dizinine bağlamalıdır.

## Rusça desteğinin elle dağıtımı — 28 Ekim 2026

Kullanıcının sağladığı Auth/Account/Dine sözlükleri anahtar ve tr/en/ru metinleri
korunarak ilgili uygulamalara alındı (94 / 141 / 2399 kayıt). Ortak i18n 0.2.0
hesap tercihi > IP ülkesi > tarayıcı > İngilizce sırasına Rusçayı ekler; RU Rusça
seçer. Account'ta Русский seçeneği merkezi tercihi kaydeder. Yeni migration yoktur.

| Servis  | Kaynak commit                              |
| ------- | ------------------------------------------ |
| auth    | `1d707c1ad178e941f94fd28ac93f23a8b7d701d0` |
| account | `b29a26fb07ee8c34498e299a4f129b1abeb12e62` |
| dine    | `1dd81f43438d229e8cec3137e490d40046b82a4a` |
| public  | `2b18cb9062f2276e7660fa15143709fa4bc219f2` |

Ortak paket 4, Auth 28, Account 18, Dine 291 unit testi; backend'de 56
normal ve 65 gerçek PostgreSQL/HTTP testi geçti. Lint, typecheck, format,
Dine stil kontrolleri, locked restore/Release build ve üç frontend production
derlemesi başarılıdır. İzole gerçek backend'li tarayıcı kabulü Account'ta Rusça
kaydetme/yenileme, Auth'ta hesap önceliği, RU ülke eşlemesi, tarayıcı fallback'i
ve Dine Rusça tanıtım sayfasını doğruladı. Yalnız sentetik Local mail kullanıldı.

Dört imaj temiz Git arşivinden Linux amd64 olarak derlendi; mevcut rollback ve
sağlık kontrolü yapan SSH dağıtıcılarıyla önce Public, sonra Auth/Account/Dine
yüklendi. Public HTTPS readiness ve üç frontend container health kontrolü geçti.
Canlı Dine Rusça ziyaretçi tercihiyle 200 ve 418.305 byte tam HTML verdi; Auth
origin kontrolünde RU ülke eşlemesi ve Rusça tarayıcı fallback'i doğrulandı. TR
ülke önceliği korundu. Account `/language` anonim isteğe 307, tercih API'si 401
verdi. Canlı kullanıcı tercihi değiştirilmedi, gerçek mail/ödeme gönderilmedi.
Kaynak commit'leri pushlandı; ilgisiz kullanıcı değişiklikleri sürüme alınmadı.
