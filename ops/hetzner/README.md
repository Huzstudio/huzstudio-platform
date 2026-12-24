# Hetzner backend hazırlığı

> Historical workspace reference. See the [migration notes](../../docs/archive/README.md) for current ownership and rollout guidance.

Dine ana panel geçişi: [ADR-0039 ve operatör sırası](../../docs/architecture/dine/primary-domain-cutover.md).
Sürümlenen ingress artık ana `dine.huzstudio.com`, eski v2 adresinden yönlendirme
ve yalnız eski Polar webhook'u için TLS doğrulamalı Vercel proxy'si içerir.
Bu konfigürasyonu yüklemeden önce ayrı ana domain sertifikası ve ilgili runtime/
OIDC ayarları hazırlanmalıdır. Aşağıdaki v2 notları önceki kurulumun tarihsel kaydıdır.

Karar: [ADR-0035](../../docs/architecture/decisions/0035-hetzner-backend-data-and-tls.md).
Bu dizin ana deponun sunucu işletim tanımıdır; uygulama kaynakları bağımsız depolarda kalır.
Dört .NET API, ayrı veritabanı ve private TLS ile Hetzner'de çalışır; dış erişim
`https://api.huzstudio.com` Nginx ingress'i üzerinden yapılır.

## Gerçek sunucu yerleşimi

- `/opt/huzstudio/backend`: bu dizindeki dosyalar, root sahipliğinde.
- `/etc/huzstudio/runtime/{public,admin,platform,dine}.env`: 0600/root runtime ayarları.
- `/etc/huzstudio/migration/{public,admin,platform,dine}.env`: yalnız ayrı migrator credential.
- `/etc/huzstudio/provision-state.json`: root-only üretilmiş credential envanteri; kopyalama/yedekleme
  yalnız şifreli operatör kanalıyla yapılır, terminal/CI/Git'e yazılmaz.
- `/etc/huzstudio/ca`: private CA; private key container'a mount edilmez.
- `/var/lib/huzstudio/private/<realm>`: UID 1654, 0700; ayrı PFX/keyring/trust dizinleri.
- Docker `huzstudio-backend_postgres-data`: PostgreSQL 18 kalıcı veri volume'ü.
- `/etc/letsencrypt`: public edge sertifikası, ACME hesabı ve yenileme yapılandırması.
- `/etc/nginx/sites-available/huzstudio-api`: etkin ingress.

`provision.py` yalnız boş hostta sudo ile bir kez çalıştırılır; mevcut private dizin/env
üzerine yazmayı reddeder. Kısmi hata durumunda dosyaları silip yeniden başlatmayın;
operatör hangi anahtar/DB'nin oluştuğunu incelemelidir. Script secret üretir, stdout'a yazmaz.

```sh
sudo python3 /opt/huzstudio/backend/provision.py
sudo docker compose -f /opt/huzstudio/backend/compose.yaml config -q
sudo docker compose -f /opt/huzstudio/backend/compose.yaml up -d --wait postgres
sudo python3 /opt/huzstudio/backend/database.py provision
sudo python3 /opt/huzstudio/backend/database.py verify
sudo python3 /opt/huzstudio/backend/preflight.py --allow-missing-external
```

`database.py provision` rol/DB'leri oluşturur, uygulama tablolarını oluşturmaz.
`verify` gerçek TLS/rol izolasyonunu ve owner default grant'larını geçici sentetik tabloyla
sınar, tabloyu kaldırır. Var olan uygulama tablolarına/verilerine yazmaz. Aynı komutu eşzamanlı
çalıştırmayın. Runtime sadece kendi DB'sinde DML yapabilir, owner/migrator DDL yapabilir.

| API      | DB             | Runtime rolü           | HTTPS loopback upstream |
| -------- | -------------- | ---------------------- | ----------------------- |
| Public   | `huz_public`   | `huz_public_runtime`   | `127.0.0.1:8441`        |
| Admin    | `huz_admin`    | `huz_admin_runtime`    | `127.0.0.1:8442`        |
| Platform | `huz_platform` | `huz_platform_runtime` | `127.0.0.1:8440`        |
| Dine     | `huz_dine`     | `huz_dine_runtime`     | `127.0.0.1:8445`        |

DB internal Docker ağında `postgres:5432` olarak çözülür, host portu yoktur.
`VerifyFull` private CA ve hostname'i doğrular. Cluster 768 MB/70 bağlantıyla sınırlıdır;
her runtime rolünün DB bağlantı limiti 12, uygulama pool limiti 10'dur.

Public issuer `https://api.huzstudio.com/` olarak sabittir. API'ler arası services ağında
bu DNS adı Public container'a gider; public Kestrel 443 ve 8443 dinler. Container namespace'inde
`net.ipv4.ip_unprivileged_port_start=0` non-root 443 bind'ına izin verir. Host 443 nginx'e aittir.
Bu internal alias internet DNS/Cloudflare kaydını değiştirmez. Private Public TLS sertifikası
`api.huzstudio.com` SAN'ını taşır; .NET `SSL_CERT_FILE` sistem kökleri + private CA bundle'ını
kullanır. Admin/Platform çağrıları ayrı private DNS adlarına 8443 üzerinden gider.

## Üretim sırları ve uygulama yayını

Env dosyalarındaki dış hizmet ayarları:

- Public/Admin: Resend key/sender server'daki root:0600 dosyalara eklendi; gerçek mail teslimi
  sınanmadı. İlk Admin daveti, `admin.huzstudio.com/activate` şu anda 404 olduğu için henüz
  oluşturulmadı/gönderilmedi. Tek Turnstile widget'ın site/secret çifti Public/Admin/Dine
  dosyalarında etkin; challenge uçları dışarıdan doğrulandı. Cloudflare
  widget Hostname Management listesi `auth.huzstudio.com`, `admin.huzstudio.com` ve
  `dine-v2.huzstudio.com` adresini kapsamalı. Tarayıcıdan gerçek Turnstile token akışı
  henüz yapılmadı.
- Public: `huzstudio-public-profile-private` private bucket'ı ve yalnızca nesne erişimli S3
  anahtar çifti Public runtime env dosyasına eklendi; sentetik nesne put/get/delete smoke
  testi geçti. Bucket'a custom domain/CDN bağlanmadı.
- Dine: kullanıcı tarafından oluşturulan `huzstudio-dine-next-assets` private bucket'ı için
  S3 anahtar çifti root-only runtime env'e eklendi. Yeni bucket için CDN/custom-domain ayarı
  bu görevde yapılmadı; legacy `huzstudio-dine-bucket` ve `cdn.huzstudio.com` değiştirilmedi.
  Dine API görselleri yetkili API önizleme rotalarıyla sunar; CDN URL'si üretmez. Private R2
  put/get/delete smoke testi geçti.
- Dine: Polar sandbox token/webhook ve aylık/yıllık sandbox ürünleri runtime env'e eklendi.
  Canlı checkout kapalıdır; ayrı Data Protection PFX ve kalıcı keyring hazırlandı. Checkout,
  webhook veya ödeme isteği gönderilmedi. Legacy Paddle/Supabase ayarları kullanılmadı.

Gerekli runtime değerleri sunucudaki root-only env dosyalarında hazırdır; secrets Git'e
aktarılmadı. Gerçek mail/Polar isteği gönderilmedi. Resend anahtarını ve konuşmada paylaşılan
diğer credential'ları production'a geçmeden önce yenileyin.
Dosyalar literal KEY=value formatındadır; shell `source`/`export` kullanmayın. Compose `format: raw`
ile okur; resolved `docker compose config` çıktısını yazdırmayın, yalnız `config -q` kullanın.

Platform deposunun eski `scripts/verify-deployment.py` kontrolü `Resend__ApiKey` adını bekler;
çalışan kod `RESEND_API_KEY` okur. Bu kurulum gerçek kod adlarını kullanır ve kendi `preflight.py`
kontrolüne sahiptir; eski kontrolün geçmesi runtime mail yapılandırmasını kanıtlamaz.

`preflight.py` eksikleri yalnız değişken adıyla listeler. `--allow-missing-external` altyapı
hazırlığını sınar; canlıya hazır sonucu değildir. Flagsiz kontrol eksiklerde nonzero döner.
Platform ve Dine kaynak depolarında main push kontrollerinin ardından dört imajı sunucuya aktaran
CI/CD akışı etkindir. GitHub `HETZNER_DEPLOY_ENABLED=true` iki depoda da ayarlıdır; `main` dalına
push, gerekli CI kontrolleri geçince deploy başlatır. Kısıtlı deploy key `deploy-user` hesabına
aittir. Server helper yalnız izinli API/commit imajlarını kabul eder; API deploylarını tek kilitle
sıraya koyar ve health başarısızlığında önceki imaja geri döner.
Workflow imajları `gzip -1` ile sıkıştırır; root helper stdin'i belleğe toplamadan en çok 500 MB
sıkıştırılmış arşivi kabul eder ve Docker'ın gzip desteğiyle yükler. Deploy imajları Hetzner için
`linux/amd64` hazırlanır; Dockerfile diğer platformlarda da hedef Linux runtime dosyalarını korur.
Linux dışı native runtime dosyaları ve PDB sembolleri publish çıktısından temizlenir.
İmajlar `PUBLIC_IMAGE`, `ADMIN_IMAGE`, `PLATFORM_IMAGE`, `DINE_IMAGE` değerleriyle root-only
release dosyasına pinlenir. Dört güncel imaj Hetzner'de çalışır; `applications` profili aktiftir.

API rollout öncesi ayrı migrator env ile dört `--migrate` komutu uygulandı; migrator env normal
servislere verilmez. Dine scope/client/resource ve Account istemci kaydı tamamlandı. Admin ilk
hesap kurulumu ayrıca yapılır; startup seed yapmaz. Bağımsız API kaynak depolarındaki mevcut
ilgisiz çalışma ağacı değişiklikleri image'a dahil edilmedi.

## HTTPS ve DNS

25 Ekim 2026 checkout embed kabulü: Polar organization ayarındaki Embed hosts listesine
kesin `dine-v2.huzstudio.com` eklendi; mevcut `dine.huzstudio.com` izni korundu.
Eksik izin, checkout iframe'inin yüklenemeyip 20 saniye sonra hata göstermesine neden
oluyordu. Kullanıcının mevcut checkout penceresinde Tekrar dene sonrasında gerçek Polar
aylık/yıllık seçenekleri, kart ve fatura alanları Safari içinde açıldı. Kart bilgisi
girilmedi ve ödeme gerçekleştirilmedi. Bu ayar yeni ortam kurulumunda kontrol edilmelidir.

### Dine Polar production güncellemesi — 25 Ekim 2026

Dine v2 için ayrı `dine-v2-production` organization token ve `Dine v2 Production`
webhook oluşturuldu. Önceki sandbox kurulumunun yerine Dine runtime ortamı
`Polar__Environment=production` olarak güncellendi; yeni token, yeni webhook secret ve
canlı aylık/yıllık ürün kimlikleri yalnız `/etc/huzstudio/runtime/dine.env` içinde
root:0600 olarak tutulur. Frontend'e veya Git'e sır eklenmedi. Önceki runtime dosyasının
root-only geri dönüş kopyası `/var/lib/huzstudio/deploy/` altında saklanır.

Webhook adresi `https://api.huzstudio.com/dine/v1/billing/webhook`, Raw format ve
`2026-10` API sürümünü kullanır; abonelik olayları seçilidir. Legacy token ve
`https://dine.huzstudio.com/api/polar/webhook` endpoint'i değiştirilmedi.

Özel preflight, Compose yapılandırması ve yeniden oluşturulan Dine servisinin HTTPS
readiness kontrolü geçti. Canlı fiyat endpoint'i aylık 499 TL, yıllık 4.999 TL döndürdü.
Yeni secret ile imzalanmış, veri değiştirmeyen bilinmeyen olay kontrolü 202; hatalı imza
403 döndürdü. Bu kontrol Polar tarafından gönderilmiş gerçek abonelik teslimatı değildir.
İlk rollout denemesinde servis hazır olmadan yapılan tek readiness isteği başarısız oldu;
önceki ortam geri yüklendi. Başlangıç için sınırlı bekleme ile ikinci rollout başarılı oldu.

`Polar__LiveCheckoutEnabled=true`, kullanıcının 25 Ekim 2026 açık talebiyle etkinleştirildi.
Dine yeniden oluşturuldu; preflight, HTTPS readiness ve çalışan container içindeki satış
anahtarı doğrulandı. Gerçek checkout, ödeme, abonelik webhook teslimatı, portal ve fatura
kabulü henüz yapılmadı. Önceki
sandbox-only preflight kısıtı production ortamını da kabul edecek şekilde güncellendi;
eksiksiz koruma ayarları ve açık boolean satış anahtarı hâlâ zorunludur.

Public adres `api.huzstudio.com`; kullanıcı Cloudflare'a yalnız bu isim için DNS-only
`A → 192.0.2.20` ekledi. Kullanıcı legacy Dine'ın bu ismi kullanmadığını doğruladı.
`dine`, zone wildcard, MX/TXT ve mevcut production dağıtımı bu görevde değiştirilmedi.
UFW IPv4/IPv6 TCP 22/80/443'e izin verir; API/DB portları internete açılmaz.

`api-http.conf` ACME öncesi hazırlık, `api-https.conf` sertifika sonrası etkin yapılandırmadır.
Bilinmeyen host/yollar reddedilir, `/internal` 404, HTTP 308 ile HTTPS'e gider.
Upstream HTTPS doğrulaması açıktır, gelen forwarded header'ları temizlenir. CORS wildcard
ve proxy trust eklenmez. Nginx request access/error logları auth kodlarını kaydetmez.

`/etc/nginx/snippets/huzstudio-api-state.conf` içindeki hazırlık `503` satırı kaldırıldı;
`nginx -t` ve reload başarılı. OIDC issuer, Public/Admin Turnstile challenge, lokasyon kataloğu,
yetkisiz Dine isteği, `/internal` 404, catch-all 404 ve HTTP→HTTPS 308 dışarıdan doğrulandı.

```sh
sudo certbot certonly --webroot -w /var/www/huzstudio-acme -d api.huzstudio.com \
  --non-interactive --agree-tos --register-unsafely-without-email
sudo certbot renew --dry-run --run-deploy-hooks --no-random-sleep-on-renew
sudo systemctl status certbot.timer --no-pager
```

ACME hesabı iletişim e-postası olmadan kuruldu; operatör daha sonra `certbot update_account --email`
ile adres ekleyebilir. `renew-hook.sh` deploy hook olarak kurulur; başarılı yenileme nginx'i
kontrol edip reload eder. Port 80 ve challenge yolu yenileme için açık kalır. Cloudflare proxy
modunu sonraki bir kararda değiştirmeden DNS-only tutun.

Public ACME yenilemesi private CA/realm PFX'lerini yenilemez. Private leaf sertifikaları 397 gün,
CA 10 yıl geçerlidir; private leaf yenilemesi ve eski DP/OIDC anahtarlarını koruyan rotasyon ayrıca
planlanmalıdır. `preflight.py` otuz günden az ömür kalan private sertifikayı reddeder.

## Kabul ve kalan işler

25 Ekim Dine geçiş hazırlığı: `verify-dine-restore.py`, backend hostunda sudo ile
çalıştırılan, yalnız v2 `huz_dine` snapshot'ını ağ erişimi olmayan geçici PostgreSQL'e
geri yükleyen operatör aracıdır. Kaynak PostgreSQL container'ındaki `postgres` OS
kullanıcısı üzerinden peer auth kullanır; credential kopyalamaz. Geçici snapshot
root-only tutulur; restore hedefi tmpfs ve 512 MB bellek/1 CPU ile sınırlıdır.
Başarısızlıkta production'a yazmaz; geçici hedefi temizler. Gerçek prova 10 tablo/
25 satırla geçti; snapshot'taki tüm tablo sayımları eşleşti. Bu araç kalıcı yedek
oluşturmaz ve rol/grant veya R2/kimlik/anahtar kurtarmasını doğrulamaz.
Tam kapsam ve açık kapılar [kabul kaydındadır](../../docs/architecture/dine/cutover-acceptance-20261025.md).

```sh
sudo python3 /opt/huzstudio/backend/verify-dine-restore.py
```

Script sürümlenen kaynaktan bu konuma kurulmalıdır; bu ilk provada aynı kaynak
SSH üzerinden `sudo python3 -` ile çalıştırıldı. Her çalıştırma yeni izole hedef
oluşturur ve sonuçta yalnız aggregate sayımları yazdırır.

Gerçek sunucu sonuçları ve sürüm kimlikleri
[işletim kaydındadır](../../docs/architecture/hetzner-services.md). DB, CA/PFX/keyring ve
ACME için şifreli, sunucu dışı yedek ve restore tatbikatı hâlâ kurulmalıdır; Hetzner Backup
özelliği kapalıdır. Admin web paneli/aktivasyon ekranı yayınlanmadan ilk SuperAdmin daveti
gönderilmemelidir. Resend teslimi, gerçek Turnstile tarayıcı akışı, private key rotasyonu ve
yük kabulü de kalan işlerdir. Veri/volume/key silmek bir rollback yöntemi değildir;
`docker compose down --volumes` kullanmayın.

## Frontend ingress

`frontends.conf`, ayrı frontend sunucusundaki
`/etc/nginx/conf.d/huzstudio-frontends.conf` dosyasının sürümlenen kaynağıdır.
Admin, Account ve Auth sırasıyla yalnız loopback 13000, 13001 ve 13002 portlarına
proxy edilir. TLS sertifikasının üç hostname'i kapsaması gerekir.

Account OIDC callback'i şifreli, host-only oturum çerezini yanıt başlığına yazar.
Bu başlık varsayılan Nginx 4/8 KiB tamponunu aşabilir ve başarılı girişten sonra
`upstream sent too big header` / 502 üretir. `proxy_buffer_size 16k`,
`proxy_buffers 8 16k` ve `proxy_busy_buffers_size 32k` bu sınırlı yanıtı destekler.
Güvenlik çerezi bayraklarını veya token doğrulamasını gevşetmeyin.
Callback URL'sinde tek kullanımlık kod bulunduğundan access log kapalıdır;
frontend error log yalnız kritik seviyededir. Uygulama sağlık kontrolleri ayrıca izlenir.

Kurulumdan sonra `sudo nginx -t` başarılı olmadan reload yapmayın; ardından
`sudo systemctl reload nginx` kullanın. Giriş kabulü yeni bir Account giriş
akışıyla yapılır; eski callback URL'sini yenilemek veya tekrar oynatmak kabul testi değildir.

## Otomatik frontend dağıtımı

[ADR-0036](../../docs/architecture/decisions/0036-frontend-continuous-deployment.md)
ile Admin, Account ve Auth depolarında `main` push sonrası `verify` başarılıysa
frontend sunucusuna otomatik dağıtım eklenir. Backend'teki Platform/Dine otomatik
dağıtımı zaten etkindir. Legacy Dine ve yeni Dine web kapsam dışındadır.

Sürümlenen sunucu dosyaları:

- `frontends-compose.yaml` → `/opt/huzstudio-frontends/compose.yaml`.
- `frontend-deploy-image.sh` → `/usr/local/sbin/huzstudio-frontend-deploy-image`, root:0755.
- `frontend-deploy-dispatch.sh` → `/usr/local/sbin/huzstudio-frontend-deploy-dispatch`, root:0755.
- `/opt/huzstudio-frontends/images.env`: mevcut üç imaj pin'i, root:0600, Git dışında.

`frontend-deploy-bootstrap.py`, mevcut çalışan container'lardan ilk pin dosyasını
oluşturur; mevcut pin dosyasını değiştirmez. Ayrı `huzci` hesabını, kısıtlı sudo
kuralını ve SSH AllowUsers kaydını hazırlar. Önce root sahipli helper'lar kurulmalı
ve uygulama başına üretilen **public** anahtarlar
`/var/tmp/huzstudio-{admin,account,auth}-deploy.pub` dosyalarına konmalıdır.
Private anahtarlar yalnız ilgili GitHub reposunun Actions secret'ında tutulur.
Operatör erişimi mevcut `deploy-user` hesabında kalır.

Her depoda `HETZNER_DEPLOY_ENABLED=true` değişkeni ve `HETZNER_DEPLOY_HOST`,
`HETZNER_DEPLOY_USER=huzci`, `HETZNER_DEPLOY_PRIVATE_KEY`,
`HETZNER_DEPLOY_KNOWN_HOSTS` secret'ları kullanılır. Host anahtarı mevcut güvenilir
operatör SSH bağlantısından alınır; CI `StrictHostKeyChecking=yes` kullanır.
Anahtarlar `restrict` ve uygulamaya bağlı forced command ile shell erişimini
reddeder. Backend anahtarları frontend'e kopyalanmaz.

CI doğrulanmış commit'in imajını etiketler ve en çok 500 MB sıkıştırılmış Docker
arşivini aktarır. Helper tek host kilidiyle release günceller; Compose health için
120 saniye bekler, başarısızlıkta önceki pin'i geri koyup önceki container'ı
başlatır. Hata Actions job'unda görünür. Yeniden denemek için ilgili deponun CI
akışını `main` üzerinde elle çalıştırın. Dağıtımı durdurmak için değişkeni `false`
yapın. Yalnız yerel commit sunucuyu güncellemez; GitHub'a push gerekir.

Linux'ta gerçek Docker'a dokunmadan helper kontrolleri:

```sh
bash -n ops/hetzner/frontend-deploy-{dispatch,image}.sh
python3 -m unittest discover -s ops/hetzner/tests -v
```

Sunucuda image/health kontrolü (env veya sır basmaz):

```sh
sudo docker compose -p huzstudio-frontends --env-file /opt/huzstudio-frontends/images.env \
  -f /opt/huzstudio-frontends/compose.yaml ps
```

Otomatik deployment runtime sırlarını, nginx'i, DNS'i ve backend verisini değiştirmez.
Tek instance rollout kısa kesinti yapabilir. İmajlar otomatik temizlenmez; önceki
çalışan imajları saklayıp disk kullanımını izleyin.

## Public kimlik trafik bütçesi

Public servis üretimde instance başına 300 istek/dakika kullanır; bu değer
`compose.yaml` içinde açıkça tanımlıdır. Uygulamanın yerel 30 istek/dakika
varsayılanı ortak SSO, profil doğrulaması ve Dine introspection trafiğinde
429 yanıtlarına, auth üzerinde 503 mesajına ve account üzerinde doğrulama
hatasına neden oluyordu. Kota ve eşzamanlılık korumaları etkin kalır.
Auth/account oturum izleyicileri aynı 15 saniyelik aralıkta focus/pageshow
isteklerini birleştirir; kota veya servis hatasında bir dakika bekler.
Merkezi çıkışın 204 dönmesi ve iptal edilen oturumun 401 ile reddedilmesi
ayrı ayrı doğrulanmalıdır; 429 oturumun geçerli olduğu anlamına gelmez.

## Dine merkezi admin bağlantısı — 25 Ekim 2026

Kullanıcının açık canlı yapılandırma talebiyle `Management__DineSigningKey`, yalnız
backend hostunda yeni 48 rastgele byte'dan üretildi ve admin/dine runtime dosyalarına
root:0600 olarak yazıldı. AdminApi adresi
`Management__DineBaseUrl=https://dine.backend.huzstudio.com:8443/` olarak ayarlandı.
Anahtar frontend'e, yerel checkout'a, terminal çıktısına veya Git'e aktarılmadı.

Mevcut kurulumu kontrol etmek veya ilk kez etkinleştirmek için:

```sh
sudo python3 /opt/huzstudio/backend/configure-dine-admin.py
sudo python3 /opt/huzstudio/backend/configure-dine-admin.py --apply
sudo python3 /opt/huzstudio/backend/preflight.py
sudo python3 /opt/huzstudio/backend/verify-dine-admin.py
```

`--apply`, mevcut aynı anahtarı korur; farklı anahtarları veya farklı mevcut origin'i
sessizce değiştirmez. İki dosyayı deploy kilidi altında, atomik dosya değişimleriyle
yazar; hata halinde orijinalleri geri koyar. İlk uygulamanın root-only geri dönüş
kopyaları `/var/lib/huzstudio/deploy/dine-admin-20261025T204804Z-41f1a7/` altındadır.
Anahtarlar değiştirildiğinde yalnız admin/dine uygulamaları mevcut sürüm pinleri ve
sağlık kontrollü dağıtım aracıyla yeniden oluşturulmalıdır. Geri dönüş gerekirse aynı
deploy kilidi altında bu dizindeki `admin.env`/`dine.env` kopyaları, root:0600 izinleri
korunarak kendi runtime dosyalarına alınır ve aynı iki servis yeniden oluşturulur.
Bu kopyaları terminale yazdırmayın veya Git'e eklemeyin. Sürüm geri dönüşü ayrı olarak
önceki image pinlerini kullanır.

Bu etkinleştirmede dağıtılan temiz Git commit'leri:

| Servis         | Kaynak commit                              |
| -------------- | ------------------------------------------ |
| AdminApi       | `5cf3b74333724ff0c53f27fbcbe0fef2ca3886ae` |
| Dine API       | `be4cb2c29a987808788ef816ba7dd3938cd678d1` |
| Admin frontend | `e0edff2574bf39d21543e0ceaef50e59fa182df5` |

Üç GitHub Actions çalışması hesap ödeme/harcama limiti nedeniyle runner başlamadan
başarısız oldu; uygulama test hatası kaydı yoktu. Önceki yerel .NET/PostgreSQL,
frontend ve gerçek backend browser kontrolleri geçmiş commit'ler, `git archive` ile
ilgisiz yerel değişikliklerden ayrı çıkarıldı. Sabit Dockerfile'lardan Linux amd64
imajları üretildi ve mevcut revision doğrulamalı, kilitli, sağlık kontrollü/geri
dönüşlü deploy araçlarıyla kuruldu. Public/Platform API sürümleri değişmedi.
GitHub Actions hesabı düzeltilene kadar otomatik deploy engeli devam eder.

Canlı kabul: iki API HTTPS readiness ve frontend container sağlığı geçti. Private
Dine bağlantısında TLS doğrulanarak işletme listesi, detay ve sorunlar 200; imzasız
istek 401 döndü. Dış gateway'de iç yönetim yolu 404, anonim AdminApi okuması 401'dir.
Safari'deki mevcut süper admin oturumuyla liste, iki işletmenin detayları ve sorunlar
ekranı gerçek BFF/AdminApi/Dine yolu üzerinden açıldı: MMO'S için 1 menü/1 yayın,
Bayrak Cafe için yayınlanmış menü bulunmaması uyarısı görüldü. Bu sayılar kabul anının
kaydıdır; canlı müşteri verisine yazılmadı. Anahtar veya oturum kopyalanmadı.

## Operasyon sağlık ayarlarının kalıcı düzeltmesi — 26 Ekim 2026

Canlı admin runtime dosyası ve Docker container tanımı üç
`Operations__Services__huzstudio-*` ayarını içeriyordu. Eski production
ENTRYPOINT'in `/bin/sh` katmanı, tire içeren değişken adlarını kaldırdığı için
çalışan .NET sürecinde bu ayarlar yoktu. Operasyon ekranı doğru olarak
`unconfigured` gösteriyordu; hedef servisler kapalı değildi.

Platform deposunun `757bfb204831e1bc5a154a879b22f4a6d15ba8b0` commit'i ortak
`Dockerfile.backend` başlangıcını native .NET apphost'a geçirdi. Uygulama
`/app/huzstudio-backend` üzerinden doğrudan PID 1 olarak çalışır. Proje seçimi build
zamanındaki `PROJECT` argümanıyla korunur; `UseAppHost=true` açıkça belirtilir.
Runtime assembly seçen shell betiği kaldırıldı. Eklenen production Dockerfile testi,
üç ayarın `/proc/1/environ` içinde korunduğunu, readiness'i, non-root/read-only
çalışmayı ve başarılı SIGTERM kapanışını doğrular; Linux CI'ya bağlandı.

Locked restore/audit, Release build, 52 .NET testi, format, loopback host kontrolü,
secret taraması ve gerçek production Dockerfile testi geçti. GitHub Actions
`40233809171`, hesap ödeme/harcama limiti nedeniyle runner başlamadan engellendi.
Test edilmiş commit temiz `git archive` kaynağından Linux amd64 olarak derlendi;
yalnız AdminApi mevcut kilitli, revision doğrulamalı, HTTPS sağlık kontrollü ve
başarısız rollout'ta önceki imaja dönen dağıtım aracıyla canlıya alındı.

Canlı uygulamanın ENTRYPOINT'i ve gerçek PID 1 ortamı kontrol edildi: üç ayar da
mevcut, AdminApi HTTPS readiness başarılı. Safari'deki mevcut yönetici oturumunda
Operasyon → Genel durum → Yenile ile 26 Ekim 00:06'da Platform API, Genel kimlik API
ve Yönetici kimlik API'nin altı Liveness/Readiness sonucu da **Sağlıklı** görüldü.
Runtime sırları veya servis adresleri değiştirilmedi; müşteri verisine yazılmadı.

### Dine uzaktan destek migration'ı — ADR-0044

Yeni Dine imajı sunucuya yüklendikten sonra çalışma alanından açık owner migrator:

    python3 ops/hetzner/migrate-dine-support.py --image huzstudio/dine:COMMIT_SHA --apply

COMMIT_SHA tam 40 karakterlik doğrulanmış commit olmalıdır. Komut deploy kilidini
alır; imajın revision etiketini ve root-only env dosyalarını doğrular. Ayrı migration
env dosyasını yalnız geçici migrator container'a ekler. Runtime ayarlarını, DNS'i
ve müşteri içeriğini değiştirmez; sır/bağlantı çıktısını yazdırmaz.
Yeni destek endpoint'leri için DineSupportCommand/DineSupportNote tabloları gerekir.

Salt okunur canlı destek doğrulaması:

    python3 ops/hetzner/verify-dine-support.py

Komut server'daki mevcut yönetim anahtarını yalnız süreç belleğinde kullanır;
TLS doğrulamalı dar kapsamlı GET isteklerinin durumunu yazdırır. İşletme bilgisi,
görsel, e-posta, IP, anahtar veya yanıt gövdesi çıktıya verilmez.

## Ortak uygulama dili ve origin ülke bilgisi — 28 Ekim 2026

ADR-0047/0048: Public Identity kendi kullanıcı dil tercihini saklar; Auth, Account
ve Dine aynı tercihi okur. Dil sayfası Account `/language` altındadır. Dine'ın eski
ayar adresi Account'a yönlenir. Bu değişiklik yeni schema migration'ı istemez.

Üç hostname DNS-only olduğu için Nginx yerel IPtoASN ülke tablosunu kullanır.
`ip-country.conf`, `/etc/nginx/conf.d/10-huzstudio-ip-country.conf` olarak kurulur;
`/var/lib/huzstudio/geo/country-prefixes.conf` dosyasını okur. Yalnız kesin
Auth/Account/Dine hostname'leri için gelen `CF-IPCountry` uyumluluk başlığı
`$remote_addr` sonucuyla yeniden yazılır. Private/eşleşmeyen IP tarayıcı fallback'i
kullanır. IP dış API'ye gönderilmez; DNS veya müşteri domain ayarı değiştirilmez.

Tablo yenileme, root olmayan bir hazırlık dizininde yapılır. İndirilen dosyaların
SHA-256 değerleri ve hazırlanma zamanı `manifest.json` içinde tutulur. Örnek:

```sh
python3 ops/hetzner/prepare-ip-country.py --output /private/operator/country-release
```

Hazırlanan iki dosya, `ip-country.conf` ve `install-ip-country.py` operatör SSH
kanalıyla frontend sunucusundaki özel hazırlık dizinine aktarılır. Sonra:

```sh
sudo python3 install-ip-country.py --prefixes country-prefixes.conf \
  --manifest manifest.json --config ip-country.conf
```

Kurucu checksum'u kontrol eder, mevcut ingress/tablo dosyalarını
`/var/lib/huzstudio/frontend-deploy/ip-country-*` altında yedekler ve mevcut
frontend ingress'inin diğer kurallarını korur. `nginx -t` ve reload hatasında
önceki dosyaları geri yükler. Aylık bakımda veya dağıtım sırasında tablo tekrar
hazırlanabilir; otomatik timer kurulmamıştır. Ham veriler ve üretilen milyon
CIDR satırı Git'e eklenmez. Veri kaynağı/lisans ADR-0048'de kayıtlıdır.

## Auth, Account ve ana Dine ziyaretleri

[ADR-0049](../../docs/architecture/decisions/0049-application-site-visits.md)
kapsamında `python3 ops/hetzner/configure-site-visits.py` mevcut anahtar durumunu
sır yazdırmadan okur; `--apply` her site için ayrı HMAC anahtarı ve runtime
ayarlarını hazırlar. Komut mevcut farklı anahtarları döndürmez; root-only
yedek ve atomik dosya değişimi kullanır. Önce Nginx'in kesin app host'larında
`X-Real-IP $remote_addr` yazdığı ve Next.js portlarının yalnız loopback'te
olduğu doğrulanır. Reverse proxy topolojisi değişirse toplama kapatılmalıdır.

Sıra: AdminApi imajını hazırla → açık AdminApi `--migrate` ile `AddSiteVisits`
uygula → runtime anahtarlarını hazırla → AdminApi ve üç frontend'i normal
mekanizmayla yayınla → admin `/site-visits` ve izin/audit/30 gün sınırını doğrula.
Ingress zaten `/admin/v1/` yönlendirir; yeni DNS/hostname/proxy güveni gerekmez.
Admin frontend BFF ingest'i açmaz. Root haricinde `platform.site-visits.read`
açıkça verilmelidir. Müşteri menülerinin IP toplamama kararı korunur.

## Dine ticari katalog migration'ı (ADR-0050)

Fiyat/kupon komut geçmişi için `CommercialCatalogCommands` ek tablosu gerekir.
`python3 ops/hetzner/migrate-commercial-catalog.py --image huzstudio/dine:<commit> --apply`
yalnız sunucuda yüklenmiş ve revision etiketi eşleşen imajı kabul eder. Önce root-only
`/var/lib/huzstudio/deploy/catalog-backups/` altında özel Dine dump'ı saklar, sonra
ayrı owner/migrator env ile açık migration çalıştırır. Başlangıçta otomatik migration yoktur.
Bu komut Polar'daki ürün, fiyat, kupon veya müşteri aboneliğine yazmaz.
