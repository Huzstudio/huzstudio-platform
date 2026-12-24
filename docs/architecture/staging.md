# Dört uygulamalı yerel staging

> Historical workspace reference. See the [migration notes](../archive/README.md) for current ownership and rollout guidance.

Bu staging, production imajlarına eşdeğer dört Next.js standalone build'ini; Public Identity,
Admin Identity, Platform ve Dine API'lerini; ayrıca her birine ait geçici PostgreSQL veritabanlarını
birlikte çalıştırır. Bütün portlar loopback'te rastgele seçilir. Kimlik/Platform veritabanları
`scripts/verify-identity.py` tarafından, Dine veritabanı ise ayrı etiketli container tarafından
oluşturulur. Mevcut geliştirme servisleri ve aktif Dine production kullanılmaz.

Staging kullanıcısı, yönetici, posta kutuları, cookie anahtarları, manifest ve servis logları
yalnızca `--state` ile seçilen 0700 özel klasörde tutulur; dosyalar 0600 izinlidir. Bu klasöre
erişimi olan işletim sistemi kullanıcıları manifestteki sentetik hesap bilgilerini okuyabilir.
`down` yalnızca kendi worker/container kaynaklarını durdurur. Klasör, test kanıtı saklanmak istenirse
elle silinebilir.

## Hazırlık

Docker, .NET SDK 10, Node.js 24 ve dört frontend'in npm bağımlılıkları kurulu olmalı. Platform ve
Dine backend'leri Release olarak derleyin; dört frontend'e üretim build alın:

```sh
dotnet build src/huzstudio-platform/Huzstudio.Platform.sln -c Release
dotnet build src/project-dine/huzstudio-dine-backend/Huzstudio.Dine.sln -c Release
npm --prefix src/huzstudio-admin run build
npm --prefix src/huzstudio-auth run build
npm --prefix src/huzstudio-account run build
npm --prefix src/project-dine/huzstudio-dine-web run build
```

## Başlatma ve doğrulama

Yeni ve gizli bir state yolu seçin; var olan staging klasörü hiçbir zaman benimsenmez:

```sh
python3 scripts/staging.py up \
  --state /tmp/huzstudio-staging-review \
  --admin-source src/huzstudio-admin \
  --auth-source src/huzstudio-auth \
  --account-source src/huzstudio-account \
  --dine-source src/project-dine/huzstudio-dine-web \
  --dine-api-source src/project-dine/huzstudio-dine-backend

python3 scripts/staging.py verify --state /tmp/huzstudio-staging-review
python3 scripts/staging.py test --state /tmp/huzstudio-staging-review
```

`test` Dine kayıt/e-posta doğrulama/merkezi giriş, Dine onboarding ve menü yayınını, QR ve
organizasyon izolasyonunu, Auth oturum kapatmayı, aynı kullanıcıyla Account OIDC/profile akışını ve
Admin'in gerçek API ile yönetim/davet/rol akışını tarayıcıda çalıştırır. Playwright çıktıları ve
kimlik bilgileri state klasöründe kalır. Özet manifest konumunu yalnız `up` çıktısındaki private
`STAGING_MANIFEST` satırı gösterir.

```sh
python3 scripts/staging.py down --state /tmp/huzstudio-staging-review
```

Bu staging yerel Production frontend build'lerini ve izole entegrasyonları doğrular. Canlı DNS/TLS,
Cloudflare, gerçek R2/Polar/Mail, sunucu topolojisi, yedekleme/geri yükleme ve production yük/SLA
kabulü sağlamaz. Production ön kontrolleri her bağımsız uygulamada ayrıca çalıştırılmalı; gerçek
sunucu olmadan bu adımlar deployment kanıtı sayılmaz.
