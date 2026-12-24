# Repo ve klasör düzeni

## Ana deponun rolü

`huzstudio`, mimari sözleşmelerin ve ürünler arası karar kayıtlarının bulunduğu çalışma alanı deposudur.
Uygulama kaynak kodları bağımsız depolarda tutulur. Ana depoya ortak bir .NET solution,
ürün paketleri veya tüm ürünleri derleyen bir build zinciri eklenmez.
Bu seçim [ADR-0001](decisions/0001-workspace-and-repository-boundaries.md) ile kaydedilmiştir.

## Sürüm kontrolündeki düzen

```text
huzstudio/
├── AGENTS.md
├── README.md
├── TOOLING.md
├── docs/
│   ├── codex.md
│   └── architecture/
│       ├── README.md
│       ├── engineering-foundation.md
│       ├── api-contract.md
│       ├── repository-layout.md
│       └── decisions/
│           ├── README.md
│           ├── 0001-workspace-and-repository-boundaries.md
│           ├── 0002-shared-engineering-foundation.md
│           ├── 0003-building-blocks-build-and-ci.md
│           ├── 0004-observability-first-package.md
│           ├── 0005-central-administration.md
│           ├── 0006-http-api-contract.md
│           ├── 0007-aspnetcore-error-and-trace-package.md
│           └── 0008-csharp-source-layout.md
└── src/                         # Git dışında, bağımsız yerel checkout'lar
```

`package.json` yalnızca bu deponun belge araçlarını yönetir; ürünlerin bağımlılık yöneticisi değildir.
Ana deponun format kontrolü `src/` altındaki depoları denetlemez.

## Mevcut yerel checkout'lar

| Yol                                        | Durum                                                                                    |
| ------------------------------------------ | ---------------------------------------------------------------------------------------- |
| `src/huzstudio-design/`                    | Mevcut bağımsız tasarım sistemi deposu                                                   |
| `src/project-dine/huzstudio-dine-legacy/`  | Mevcut legacy uygulama; kendi depo adı `huzstudio-dine`                                  |
| `src/project-dine/huzstudio-dine-backend/` | Mevcut bağımsız .NET Dine ürün backend deposu                                            |
| `src/huzstudio-building-blocks/`           | Mevcut ortak paket deposu; Observability, AspNetCore, ortak Turnstile React paketi ve CI |

Yerel klasör adı uzak deponun adından farklı olabilir. Legacy klasörün yeniden adlandırılması
uzak deponun adını veya uygulamanın çalışma davranışını değiştirmez.

Ortak platformun ilk yerel host deposu da `src/huzstudio-platform/` altında oluşturulmuştur.
Ayrı kullanıcı/yönetici kimlik API veri temelleri ve PostgreSQL migration'ları eklendi;
kayıt/giriş/token veya ürün iş endpoint'i ve frontend içermez.

## Planlanan yerleşim

Aşağıdaki ağaç mevcut checkout'ları ve gelecekteki hedefleri birlikte gösterir; yorumlar durumlarını belirtir.
Planlanan depolar bu aşamada oluşturulmamıştır.

```text
src/
├── huzstudio-design/            # Mevcut ortak tasarım sistemi
├── huzstudio-admin/             # Mevcut Next.js/Kumo merkezi yönetim arayüzü
├── huzstudio-auth/              # Mevcut Next.js/Tailwind merkezi kimlik arayüzü
├── huzstudio-web/               # Planlanan ana site deposu
├── huzstudio-building-blocks/   # Mevcut teknik paket deposu; Observability 0.1.0, AspNetCore 0.3.0 ve web/turnstile-react 0.1.0
├── huzstudio-platform/          # Mevcut yerel ortak API host deposu
├── huzstudio-account/           # Mevcut Next.js/Tailwind; girişli profil ve hesap yönetimi
├── project-dine/
│   ├── huzstudio-dine-legacy/    # Mevcut
│   ├── huzstudio-dine-backend/   # Mevcut
│   └── huzstudio-dine-web/       # Mevcut bağımsız Next.js Dine arayüzü
└── project-stay/                # Ürün çalışması başladığında
    ├── huzstudio-stay-backend/
    └── huzstudio-stay-web/
```

Platform deposu gateway ve ortak backend alanlarını barındırır. İçindeki solution ve proje sayısı
uygulama planında belirlenir. Bağımsız dağıtılacak birimler aynı depoda bulunabilir; repo sınırı
mikroservis sınırı değildir. Ayrı kimlik arayüzü deposuna gerçekten ihtiyaç olup olmadığı sağlayıcı
seçimiyle netleşir. Boş servisler veya kullanılmayan teknoloji iskeletleri önceden üretilmez.

## Adlandırma

- Depolar ve yerel proje kökleri: `huzstudio-<alan>` veya `huzstudio-<ürün>-<katman>`.
- Ürün gruplama klasörleri: `project-<ürün>`; bunlar kendi başına Git deposu değildir.
- Yeni .NET solution adları: `Huzstudio.<Alan>.sln`.
- Yeni .NET proje/namespace adları: `Huzstudio.<Alan>.<Sorumluluk>`.
- Örnekler: `Huzstudio.Platform.sln`, mevcut `Huzstudio.Dine.sln`.

Bu kurallar mevcut design veya legacy projeler için toplu yeniden adlandırma talimatı değildir.

## Depo bağımsızlığı

Her uygulama deposu kendi README, talimatlar, SDK/bağımlılık sürümleri, testler, CI ve dağıtım
sözleşmesine sahip olur. Tek başına klonlanabilmeli ve belgelenen gereksinimlerle kontrol edilebilmelidir.
Ortak bir bileşen paket olarak dağıtılacaksa açık sürüm ve uyumluluk politikası gerekir;
`../../başka-depo` gibi dosya/proje referansları kullanılmaz.

Alt depolardaki commit ve push işlemleri o deponun kökünde yapılır. Ana depoya yanlışlıkla embedded
repository veya submodule eklenmez. Otomatik checkout veya submodule yönetimi şu an kapsam dışıdır;
yeni çalışma alanı kurulurken gerekli depolar README'deki doğrulanmış bağlantılardan ayrı klonlanır.
Sırlar, yerel varlıklar, build çıktıları ve kullanıcı çalışma dosyaları sürüm kontrolüne alınmaz.

Ortak teknik paketlerin sınırları ve uygulama sırası [mühendislik sözleşmesinde](engineering-foundation.md)
tanımlıdır. Building Blocks deposu platform servisleri veya ürün iş kuralları içermez.

`huzstudio-admin` bağımsız Next.js/Kumo merkezi operatör arayüzüdür; ADR-0020 BFF sınırını tanımlar.
Yönetim işlemlerinin sahibi ilgili backend servisidir; ayrı yönetim API/BFF deposu ihtiyacı
[ADR-0005](decisions/0005-central-administration.md) kapsamında açık karardır.

`huzstudio-auth`, `auth.huzstudio.com` için bağımsız Next.js/Tailwind kimlik arayüzüdür.
`account.huzstudio.com` için bağımsız `huzstudio-account` deposu bulunur. Account profil/fotoğraf/e-posta/parola ve oturum yönetimini içerir; girişten sonra OIDC code + PKCE ile geçiş yapılır ve her korunan sunucu render'ı
public backend oturumunu doğrular. Ayrı host-only oturumlar ve kesin callback sınırı
[ADR-0029](decisions/0029-account-oidc-session.md) kapsamında tanımlanmıştır.

.NET proje içi kaynak yerleşimi [ADR-0008](decisions/0008-csharp-source-layout.md) kuralını izler:
her `.csproj` için `src/` kaynak kökü ve her dosyada tek adlandırılmış tip.

Admin frontend ayrı frontend sunucusunda, backend host'ları ayrı backend sunucusunda çalışabilir.
[ADR-0020](decisions/0020-nextjs-admin-and-bff.md) güncel bağlantı ve güven sınırıdır.

## Dine yeniden kurulum çalışması

[ADR-0031](decisions/0031-dine-legacy-replacement.md), Dine için bağımsız web deposunu ve mevcut .NET backend deposunda yeniden kurulumu yetkilendirir. Yeni frontend bağımsız depoda oluşturuldu; kapsamlı uçtan uca/görsel kabul henüz tamamlanmadı. Aktif legacy üretim deposuna bu geçişte commit/push yapılmaz; yerinde korunur. ADR-0038 ile kullanıcının açıkça istediği tek hesap salt okunur kaynaktan yeni backende aktarılır; diğer hesapların aktarımı veya cutover kapsamda değildir. [Kaynak incelemesi ve kabul matrisi](dine/migration.md) geçişin güncel kapsamını kaydeder.
