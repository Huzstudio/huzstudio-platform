# Yeni Dine domain ve dağıtım planı

25 Ekim güncellemesi: Kullanıcı ana panel adresine geçişi açıkça istedi.
Panel için aşağıdaki izole adres planının yerini yalnız panel kapsamında
[ana adres geçişi](primary-domain-cutover.md) ve ADR-0039 alır. Restoran
preview namespace'i ve diğer müşteri domainlerinin korunması devam eder.

Yetki: [ADR-0032](../decisions/0032-dine-isolated-domains.md).
Yeni Dine, var olan bağımsız frontend ve backend hostlarına kurulur. Legacy uygulama
ve müşterilerin alan adları bu çalışmanın kapsamı dışındadır.

## Adres ve servis sınırları

| İşlev          | Yerel                               | Yeni production                                     |
| -------------- | ----------------------------------- | --------------------------------------------------- |
| Dine panel/BFF | `http://127.0.0.1:3003`             | `https://dine-v2.huzstudio.com`                     |
| Restoran       | `http://<subdomain>.localhost:3003` | `https://<subdomain>.preview-dine.huzstudio.com`    |
| Dine API       | `http://127.0.0.1:5305`             | Yeni sunucuda özel servis; origin adı/TLS kurulacak |
| Merkezi kimlik | `http://127.0.0.1:5301`             | Bağımsız merkezi Public Identity kurulumu gerekli   |
| Auth / Account | `http://127.0.0.1:3000` / `:3002`   | Kendi bağımsız dağıtımları gerekli                  |

`<subdomain>` Dine'ın doğruladığı `-dine` son ekli tek etikettir. QR kimliği
restoran adresinden bağımsızdır. Yerel `.localhost` özel host çözümlemesi tarayıcı/OS
üzerinden loopback'e gider; Cloudflare kaydı oluşturulmaz. Geliştirme sunucusu public
ağa açılmaz. Bir istemci `.localhost` çözmezse lokal resolver kullanılır; gerçek zone'a
localhost A kaydı eklenmez.

## Cloudflare kayıt kapsamı

Mevcut zone envanteri denetlendi. Dine v2 panel hostu için eski Vercel wildcard
kaydını değiştirmeyen kesin A kaydı; yeni menü namespace'i için ayrı wildcard A kaydı
oluşturuldu. İkisi de DNS-only olup yalnızca yeni frontend IP'sine gider.

Yalnızca yeni IP'ye işaret eden iki kayıt planlanır:

| Tür | Cloudflare adı   | İçerik        | İlk doğrulama profili |
| --- | ---------------- | ------------- | --------------------- |
| A   | `dine-v2`        | `192.0.2.10` | DNS only              |
| A   | `*.preview-dine` | `192.0.2.10` | DNS only              |

IPv6 yalnızca yeni sunucuda gerçekten çalışıyorsa ayrı AAAA eklenir. Zone kökü,
`*`, mevcut `dine`, `auth`, `account`, MX/TXT, nameserver ve zone genel SSL modu
korunur. Yeni namespace'i açıkça kapsayan kayıtlar, eski wildcard yönlendirmesini
küresel olarak değiştirmez; bu namespace altında eski kayıt/müşteri olmadığı ayrıca
kanıtlanmalıdır. Cloudflare'daki global redirect/page/cache/WAF kuralları da yeni
hostları etkileyebilir; yalnızca yeni host kapsamıyla kontrol edilir.

Cloudflare Universal SSL tam-zone kurulumunda kök ve ilk seviye hostları kapsar;
`restoran.preview-dine.huzstudio.com` kapsamda değildir. İlk profil DNS-only +
origin'de public CA sertifikasıdır. Sertifika SAN kapsamı
`dine-v2.huzstudio.com` ve `*.preview-dine.huzstudio.com` olmalı; wildcard için
DNS-01 doğrulama/otomatik yenileme gerekir. ACME yalnızca yeni namespace'in
`_acme-challenge` kayıtlarına etki etmeli. Mevcut challenge kayıtları silinmez;
otomasyonun DNS düzenleme erişimi özel secret store'da tutulur.
Cloudflare Origin CA sertifikası doğrudan DNS-only tarayıcı erişimi için uygun
bir public CA sertifikasının yerine konmaz.

Cloudflare proxy açılacaksa bu ikinci seviye kapsam için uygun edge sertifikası
ayrıca hazırlanır. Backend'in gerçek ingress IP doğrulaması Cloudflare anycast
adreslerine körlemesine izin verecek şekilde genişletilmez; uçtan uca routing ve
TLS/application kanıtı yeni topolojiye göre tekrar değerlendirilir.

Kaynaklar: [Cloudflare wildcard DNS](https://developers.cloudflare.com/dns/manage-dns-records/reference/wildcard-dns-records/),
[Universal SSL kapsamı](https://developers.cloudflare.com/ssl/edge-certificates/universal-ssl/limitations/).

## Sunucu geldiğinde uygulanacak kurulum

1. Yeni, legacy'den ayrı host/hesap üzerinde bağımsız web ve .NET imajları hazırlanır.
   Yeni Dine reposu dışında eski Vercel deploy hook'u/secret kullanılmaz. Veritabanı
   yeni boş PostgreSQL'dir; migration sahibi ile runtime rolü ayrıdır.
2. Merkezi Identity/Platform ve ayrı Auth/Account servisleri gerçek HTTPS origin'leriyle
   kurulmalı ya da yeni sistem için zaten işletilen doğrulanmış merkezi hostlar
   kullanılmalı. Eski Supabase kullanıcıları bu servislerde var sayılmaz.
3. Public Identity'de Dine PKCE istemcisi tam
   `https://dine-v2.huzstudio.com/auth/callback` ile kaydedilir; Dine scope/audience,
   ayrı introspection resource ve ayrı Platform servis anahtarı hazırlanır.
   Auth `AUTH_DINE_ORIGIN` kesin panel origin'ine ayarlanır. Başka aktif merkezi
   Dine istemcisi varsa callback listesi veya istemci kimliği körlemesine değiştirilmez.
4. Yeni reverse proxy panel ve tek etiketli restoran wildcard'ını yalnızca yeni
   frontend'e taşır; bilinmeyen Host reddedilir. Request Host korunur. Public .NET
   portu, PostgreSQL, private Platform servisleri internete açılmaz. Tek güvenilen
   proxy hop'u ve HTTPS başlığı API host sözleşmesine göre doğrulanır.
5. DNS kayıtları eklenmeden önce HTTP yönlendirme, public CA sertifikası ve frontend
   marker'ı yeni IP'ye resolve edilerek kontrol edilir. `X-Huzstudio-Public-Site: 1`
   tek başına sertifika veya kimlik kanıtı değildir. TLS hostname doğrulaması kapanmaz.
6. Yalnızca iki yeni DNS kaydı eklenir. DNS, sertifika yenileme, sağlık, login/callback,
   boş veriyle onboarding/yayın/QR ve yetki iptali doğrulanır. Gerçek .NET Manual
   verifier başarılı olmadan adres aktif sayılmaz.
7. Eski müşteri hostlarına salt okunur smoke kontrolleri yapılır. Sorunda yalnızca
   yeni kayıtlara/yeni dağıtıma geri dönülür. Zone wildcard, eski veri ve Vercel
   dağıtımı geri dönüş aracı olarak değiştirilmez. Yeni DB kayıtları yedeksiz silinmez.

Kendi domainini bağlayan yeni müşteri için sahiplik TXT, gerçek A/AAAA veya CNAME,
public CA sertifikası ve routing doğrulanır. Sertifika otomasyonu seçilmeden
"otomatik özel domain kurulumu hazır" denmez.

## Üretim konfigürasyonu eşlemesi

Web imajındaki statik canonical/sitemap üretimi için public build arg
`NEXT_PUBLIC_SITE_URL=https://dine-v2.huzstudio.com` kullanılır. Bu bir sır değildir;
yalnızca runtime env değiştirmek önceden üretilmiş statik adresleri değiştirmez.

Sırlar `.env` örneklerine yazılmaz; secret store ayrı cookie, introspection,
Platform anahtarı, DB TLS, R2, Polar ve Turnstile kimliklerini sağlar.

| Servis | Anahtar                             | Değer / koşul                                       |
| ------ | ----------------------------------- | --------------------------------------------------- |
| Web    | `DINE_APP_ORIGIN`                   | `https://dine-v2.huzstudio.com`                     |
| Web    | `DINE_LOCAL_DEVELOPMENT`            | `false`                                             |
| Web    | `DINE_PUBLIC_PLATFORM_DOMAIN`       | `preview-dine.huzstudio.com`                        |
| Web    | `DINE_PUBLIC_MENU_ORIGIN`           | Yerel değer production'a taşınmaz                   |
| API    | `DOTNET_ENVIRONMENT`                | `Production`                                        |
| API    | `DomainIngress__Mode`               | `Manual`                                            |
| API    | `DomainIngress__PlatformDomain`     | `preview-dine.huzstudio.com`                        |
| API    | `DomainIngress__PublicAddresses__0` | `192.0.2.10` (Dine public web ingress)             |
| API    | `DomainIngress__LocalPublicOrigin`  | Production'da kullanılmaz                           |
| API    | `Dine__PublicOrigin`                | `https://dine-v2.huzstudio.com`                     |
| API    | `ApiProtection`                     | Kesin API hostları ve gerçekten güvenilen tek proxy |

Backend ve web kendi domain belgelerindeki doğrulanmış güncel anahtarları kullanır.
Kimlik/backend origin'leri gerçek yeni sunucu topolojisi belirlendiğinde doldurulur;
hayali çalışan endpoint veya boş secret ile production hazır sayılmaz.

## Kullanıcıdan daha sonra gerekenler

- Yeni sunucu/hosting tercihi, public IP ve erişim yöntemi.
- Yeni Cloudflare kayıtlarını uygulamak için yetkili erişim veya kayıtların kullanıcı
  tarafından girilmesi. API anahtarı sohbet mesajında paylaşılmaz.
- Public CA DNS-01 sertifika/yenileme için güvenli erişim yöntemi ve son ingress ürünü.
- Production merkezi kimlik, e-posta/Turnstile, R2 ve Polar ortamlarının güvenli sırları.

Sunucu yokken bu adımların uygulanması mümkün değildir; kod, yerel doğrulama ve
bağımsız imaj/konfigürasyon hazırlığı buna bağlı olmadan tamamlanır.
