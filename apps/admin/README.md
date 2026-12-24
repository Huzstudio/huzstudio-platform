# Huzstudio admin

Next.js App Router + TypeScript + Kumo ile merkezi yönetim arayüzü. Bağımsız özel depo;
backend checkout'u veya veritabanı credential'ı build için gerekmez. Node 24.20.0 ve npm11.19.0 kullanılır.

## Başlatma

```sh
npm ci
cp .env.example .env.local
npm run dev
```

http://localhost:3000. Mevcut backend yönetici host'u localhost:5082 üzerinde olmalıdır.
Backend olmadan giriş sayfası açılır; veri isteyen ekranlar açık hata/yeniden deneme gösterir.
Örnek hesap, fake veri ve arka kapı yoktur. Yönetici hesabı backend bootstrap/davet akışıyla oluşur.
Genel kullanıcı kaydı bu uygulamada bulunmaz.

İlk yerel kök hesap ve geçici backend kurulumu backend deposundaki docs/admin-access-api.md
belgesindedir. Daha önce açık kalan eski --serve sürecini kendi terminalinden Ctrl+C ile kapatıp
güncel backend'i --serve --bootstrap-admin ile başlatın. Çıktıdaki private mailbox davetinde UserId/Token
alanları /activate ekranına girilir; yönetici kendi parolasını belirler. Yerel taşıyıcı gerçek mail göndermez.
Kurtarma kodları /reset-password ekranına girilir; token URL query'sine veya loga konmaz.

## Mevcut ekranlar

- Giriş, davet kabulü ve parola kurtarma.
- Yönetim özeti (sayılar yalnız yönetici kimlik alanındandır).
- Genel kullanıcı listesi, e-posta başlangıcına göre arama ve cursor sayfalama.
- Ayrı profil izniyle kişisel ayrıntılar; profil düzenleme, erişimi kapatma/açma ve tüm oturumları iptal etme.
- Yöneticiler, davet, rol atama, erişimi kapatma/açma.
- Yerleşik/özel roller, izin matrisi, özel rol oluşturma/güncelleme/silme.
- Denetim kayıtları, özellik/API envanteri, kendi oturumları ve parola değiştirme.
- Kendi yönetici hesabında isteğe bağlı TOTP, tek gösterimlik kurtarma kodları, kod yenileme ve MFA kapatma.
- Organizasyon oluşturma/düzenleme, Sahip/Yönetici/Üye atama, üyelik kaldırma ve ürün erişimi.
- Ürün kataloğu oluşturma/düzenleme ve erişim durumunu değiştirme.
- Operasyon: servis sağlığı, trafik/hata ve p50/p95/p99 grafikleri, yavaş uç noktalar, filtreli loglar, süreç CPU/bellek, PostgreSQL ölçümleri ve uyarı durum/geçmişi.

Kalıcı hesap silme/anonimleştirme, başka kullanıcının parolasını/MFA’sını değiştirme, yönetimden
profil fotoğrafı yükleme ve ürün içi Dine/Stay işlemleri desteklenmiyor. Bunlar çalışan yönetim
işlemi olarak gösterilmez. Rol/hesap değişiklikleri
backend tarafından denetlenir, sürüm koşulları ve oturum iptali uygulanır.

## Kontroller

```sh
npm ci
npm audit
npm run typecheck
npm run lint
npm test
npm run format:check
npm run build
npx playwright install chromium
npm run test:e2e
```

Standart browser kontrolü backend yokken hata/Origin/path/CSP davranışını doğrular; gerçek hesap
testi açıkça atlanır. Gerçek PostgreSQL/backend ile tüm browser akışı için önce bu depoyu build edin,
sonra backend deposunda açık entegrasyon komutunu çalıştırın (yerel mutlak yolu kendinize göre verin):

```sh
python3 -u scripts/verify-identity.py --post-check npm --prefix /absolute/path/to/huzstudio-admin run test:e2e
```

Bu komut geçici üç DB/API host'u ve frontend sunucusu açar; kök hesabı/davet/rolleri üretir,
gerçek giriş, kullanıcı yönetimi, rol/davet/aktivasyon, sınırlı erişim, organizasyon/ürün ve MFA akışlarını sınar. Otomatik dış e-posta/R2
kullanılmaz. Yalnız kendi geçici kaynaklarını kapatır; var olan sunuculara dokunmaz.

## Ayrı sunucular

Tarayıcı → admin.huzstudio.com (Next.js/BFF, frontend sunucusu) → api.huzstudio.com
(backend sunucusu). ADMIN_APP_ORIGIN ve ADMIN_BACKEND_ORIGIN runtime server-only ayarlardır;
üretimde ikisi de HTTPS ve ADMIN_LOCAL_BACKEND=false olmalıdır. Public/admin DP anahtarı veya DB
parolası frontend'e verilmez. Backend sunucusunun aynı olması servis/veri sınırlarını kaldırmaz.
Bu uygulama statik export değildir; Node runtime gerekir. Production build/start:

```sh
npm run build
PORT=3000 HOSTNAME=127.0.0.1 npm start
```

Dockerfile bağımsız non-root standalone imaj üretir. Reverse proxy TLS/rate-limit/body/header
bütçeleri, private ağ/servis erişimi ve DNS canlı ortamda ayrıca kurulur; burada dağıtım yapılmadı.
Cloudflare/CDN admin HTML, RSC ve API yanıtlarını cache etmemelidir.

Production öncesi `ADMIN_APP_ORIGIN`, `ADMIN_BACKEND_ORIGIN` ve
`ADMIN_LOCAL_BACKEND=false` değerlerini secret/config store üzerinden verip
`npm run verify:deployment` çalıştırın. Bu kontrol yalnızca HTTPS/origin yapılandırmasını doğrular;
canlı DNS, TLS, API erişimi veya reverse proxy kabulü değildir.

Ayrıntılar: [mimari ve güven sınırı](docs/architecture.md), [Kumo kurulumu](https://kumo-ui.com/installation/).

## UI standardı ve görünüm

Bütün ajanlar [zorunlu UI standardına](docs/ui-standard.md) uyar. Hesabım → Görünüm
menüsünden Açık, Koyu veya Sistem seçilir; giriş ekranında da Görünüm menüsü vardır.
Varsayılan Sistem'dir. Tercih bu tarayıcıda bir yıl saklanır; cihazlar arasında eşitlenmez.
Sistem seçiliyken işletim sistemi görünüm değişikliği anında izlenir.

## Yeni yönetim ekranları

Sözleşme, izinler, ETag davranışı ve MFA sırlarının yaşam döngüsü
[panel yönetim kapsamı](docs/platform-management.md) belgesindedir. Yeni hassas izinler mevcut
Viewer/AccessManager rollerine otomatik verilmez; süper admin özel rol oluşturup açıkça atar.
Operasyon için backend sunucusunda Operations__GrafanaOrigin ayarlanır; bu adres/sır browser'a verilmez.
Yerel Grafana ops/observability yığınıyla çalışır; eksik kaynak veya ölçüm başarı/sağlıklı veri gibi gösterilmez.

[Mail merkezi](docs/mail-center.md): genel kullanıcılara tekil/toplu ve zamanlanmış mail,
otomatik güvenlik maillerinin geçmişi, hata inceleme ve kuyruk yönetimi.

## Automatic Hetzner deployment

Pushes to `main` deploy this application to the frontend server after the CI
`verify` job succeeds. Pull requests never deploy. Set repository variable
`HETZNER_DEPLOY_ENABLED=true` and secrets `HETZNER_DEPLOY_HOST`,
`HETZNER_DEPLOY_USER`, `HETZNER_DEPLOY_PRIVATE_KEY`, `HETZNER_DEPLOY_KNOWN_HOSTS`.
The per-application SSH key can only invoke its forced deployment command.
CI builds a Linux amd64 image pinned to the source commit and sends it over SSH;
runtime secrets stay on the server. Deployment is serialized, waits for container
health and restores the previous image on failure. Use the CI workflow's manual
Run workflow action on `main` to retry; set the variable to `false` to suspend
automatic deployment. Server helpers are maintained in the workspace repository
under `ops/hetzner/frontend-deploy-*.sh`.

[Dine merkezi yönetimi](docs/dine-management.md): işletme listesi, detay, sorunlar ve ayrı okuma izni.

[Menü ziyaretleri](docs/menu-visits.md): 30 günlük anonim ziyaret ayrıntıları ve kalıcı menü görüntülenme toplamları.

[Merkezi abonelik ve ödeme yönetimi](docs/admin-billing.md): ayrıntılı Free/Pro listesi, ödemeler, altyapı ve kontrollü komutlar.

[Dine uzaktan destek](docs/dine-support.md): müşteri işletme ve menü düzenleme,
ayrı yayın, domain/medya, yedekler ve yönetici işlem geçmişi.
