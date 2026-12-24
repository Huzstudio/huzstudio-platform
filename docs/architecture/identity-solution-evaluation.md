# Kendi yönetilen kimlik çözümü değerlendirmesi

Durum: ASP.NET Core Identity + OpenIddict seçimi kabul edildi; paket sürümleri henüz seçilmedi.
Aşağıdaki karşılaştırma seçimin gerekçesini ve alternatifleri korur.
Araştırma: 23 Ekim 2026, resmi kaynaklar. [ADR-0014](decisions/0014-identity-stack-proposal.md).
Gereksinimler [kimlik sözleşmesinden](identity-access-contract.md) gelir.
Bu çalışma kod, servis, veri tabanı, giriş ekranı veya canlı dağıtım oluşturmaz.

## Öneri

Huzstudio için öncelikli aday **ASP.NET Core Identity + OpenIddict** birleşimidir.
Bu bir kimlik sunucusu geliştirme yaklaşımıdır; hazır sunucunun yalnızca ayarlarını yapmak değildir.
Gerekçemiz mevcut .NET geliştirme akışı, ürüne ait kuralların aynı araçlarla incelenebilmesi ve
özellikle doğrulanmamış hesaba yalnızca doğrulama izni veren politikanın açık uygulanabilmesidir.
.NET kullanmak tek başına güvenlik üstünlüğü değildir; bu tercih geliştirme/inceleme uyumuna dayanır.
Hazır sunucu önceliği seçilirse **Keycloak** güçlü alternatiftir.

## Adaylar

| Aday                                          | Sağladığı temel                                              | Huzstudio'ya kalan sorumluluk                                                             | Değerlendirme                                          |
| --------------------------------------------- | ------------------------------------------------------------ | ----------------------------------------------------------------------------------------- | ------------------------------------------------------ |
| ASP.NET Core Identity + OpenIddict            | Üyelik/parola bileşenleri ve OIDC/OAuth protokol katmanı     | Hesap yaşam döngüsü, yönetim izinleri, doğrulama/kurtarma, istemci ve oturum politikaları | Öncelikli öneri; daha çok uygulama geliştirmesi        |
| Keycloak                                      | Yapılandırılabilir kimlik sunucusu, oturum ve hesap yönetimi | Ayrı kurulumlar, akış özelleştirme/kanıtı, sürüm işletimi ve uygulama yetkileri           | Hazır sunucu için güçlü alternatif                     |
| ASP.NET Core Identity + Duende IdentityServer | .NET üyelik ve OIDC/OAuth bileşenleri                        | Entegrasyon ve akış geliştirmesi, üretim lisans değerlendirmesi                           | Teknik alternatif; lisans koşulları ayrıca incelenmeli |
| Yalnızca Identity API token uçları            | Basit cookie/özel token akışları                             | Merkezi standart OIDC sağlayıcısı hedefini tek başına karşılamaz                          | Tek başına önerilmiyor                                 |

Tablo proje ihtiyaçlarına göre mimari değerlendirmedir; benchmark, güvenlik sertifikası veya
ürünlerin varsayılan ayarlarla sözleşmemizi karşıladığı iddiası değildir.

### ASP.NET Core Identity + OpenIddict

Identity kullanıcı, parola, rol ve e-posta doğrulama bileşenleri sunar.
OpenIddict OAuth/OIDC protokolüne odaklanır; kullanıcı doğrulamasını uygulayana bırakır.
Dolayısıyla ikisi farklı sorumlulukları tamamlar; OpenIddict hazır kayıt/kurtarma uygulaması değildir.
[Microsoft Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0),
[OpenIddict kapsamı](https://documentation.openiddict.com/introduction).

OpenIddict Apache-2.0 lisanslıdır. Client WebIntegration listesinde Google ve Sign in with Apple vardır;
bu destek ürün hesabı bağlama, doğrulama politikası ve sağlayıcı yapılandırmasını otomatik çözmez.
[Resmi depo/lisans](https://github.com/openiddict/openiddict-core),
[resmi provider listesi](https://documentation.openiddict.com/integrations/web-providers).

Üretilecek uygulama akışlarının bakımı ve testleri bize aittir. Sürüm güncelleme, anahtar rotasyonu,
kalıcı koruma anahtarları, oturum iptali, e-posta teslimi, hız sınırları ve denetim ayrıca tasarlanır.
Bu seçenek protokol, parola hash algoritması veya token kriptografisini kendimiz yazma gerekçesi değildir.

### Keycloak

Resmi doküman kayıt, parola kurtarma, e-posta doğrulama ve oturum yönetimini sunar.
Realm'ler mantıksal kimlik sınırıdır. Bu yüzden tek kurulumda iki realm açmak, ayrı veritabanı
koşulumuzun kanıtı değildir. Bu aday için önerilen topoloji ayrı DB kimlikleriyle **iki ayrı Keycloak
kurulumu** olur; realm başına özel veri deposu eklentisi varsayılmaz. Bu topoloji bizim çıkarımımızdır.
[Sunucu yönetimi](https://www.keycloak.org/docs/latest/server_admin/index.html),
[veritabanı yapılandırması](https://www.keycloak.org/server/db).

Keycloak'ın hazır yönetim konsolu Huzstudio'nun bütün ürünleri yönetecek admin panelinin yerine geçmez.
Kimlik sunucusunun sistem yöneticisi ile Huzstudio uygulama süper admini de aynı yetki değildir.
.NET API'lerle protokol üzerinden çalışması mümkündür; Java tabanlı sunucunun işletimi ayrı sorumluluktur.
Hazır sunucu olmasına rağmen yalnızca-doğrulama şartının kurtarma ve hesap yönetimindeki bütün yolları
kapsadığı kanıtlanmalıdır. Resmi kılavuz, doğrulamayı tamamlayamayan kayıtlar için forgot-password
akışını da önerir; bu varsayımı bizim daha dar politikamıza doğrudan aktaramayız.
Apple entegrasyonunun seçilen sürümde nasıl sağlanacağı ayrıca doğrulanmalı; Google desteğinden
hareketle Apple'ın da aynı biçimde hazır olduğunu varsaymıyoruz.

### Duende IdentityServer

Üretim kullanımı lisans gerektirir; koşulları sağlayan kuruluşlar için Community Edition başvurusu
bulunur. Huzstudio'nun uygunluğu veya lisans maliyeti hakkında varsayım yapılmadı. Ücretsiz geliştirme
kullanımı sınırsız ücretsiz üretim hakkı olarak değerlendirilmez.
[Üretim lisansı](https://docs.duendesoftware.com/general/licensing/),
[Community koşulları](https://duendesoftware.com/products/communityedition).
Bu nedenle teknik seçenek olarak tutulur; şu an ilk öneri değildir.

### Neden yalnızca MapIdentityApi değil?

Microsoft, built-in bearer token seçeneğini basit senaryolara yönelik özel token olarak tanımlar;
standart JWT veya tam kimlik sağlayıcısı değildir. Bu yüzden hazır token uçlarını açmak hedeflediğimiz
standart merkezi SSO sağlayıcısını kurmuş olmak anlamına gelmez.
[Microsoft açıklaması](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0).

## Önerilen sorumluluk ve oturum sınırları

Aşağıdakiler sağlayıcı önerisi kabul edilirse ayrıntılandırılacak hedeflerdir; mevcut proje envanteri değildir.

- Genel kullanıcı kimlik host'u kendi credential/oturum/protokol veritabanını kullanır;
  auth.huzstudio.com genel giriş yetkilisidir.
- Yönetici kimlik host'u farklı veritabanı ve servis kimliği kullanır. Ayrı issuer, imzalama ve
  cookie/Data Protection anahtarları, oturumlar, client kayıtları ve kabul politikaları önerilir.
  Yönetici kimlik host'unun adresi ayrıca seçilir; admin.huzstudio.com panel adresi olarak kalır.
- Genel kullanıcı sağlayıcısından gelen token, admin API'sinde admin rol claim'i yazsa bile kabul edilmez.
  İmza/issuer/audience/istemci kapsamı ve uygulama izni birlikte değerlendirilir.
- Organizasyon üyelikleri ve ürün hakları platform iş modelindedir; hazır kimlik sunucusunun realm/group
  yapısına zorunlu taşınmaz. Auth host'u ürün domain'lerini ve veri tabanlarını sahiplenmez.
- Aynı e-postanın iki alanda kullanılması desteklenir; parola, doğrulama ve kurtarma çapraz çalışmaz.

İnsanların tarayıcıyla girişi için OIDC Authorization Code + PKCE önerilir. OpenIddict bunu destekler;
nihai istemci modeli BFF/server session ile doğrudan browser client alternatifleri karşılaştırılarak seçilir.
[PKCE desteği](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange).
SSO, her uygulamaya tek ortak cookie/token dağıtmak değildir: uygulama kendi oturumunu oluşturur,
merkezi kimlik oturumu geçerliyse yeniden parola istemeden geçiş hedeflenir.
Bu tasarım otomatik sessiz girişin her tarayıcıda her koşulda çalışacağı garantisini vermez.

Mevcut Huzstudio.AspNetCore profili JSON-only iş API'leri içindir. OIDC redirect, authorize/token,
form ve doğrulama linklerine aynı response/method/CORS davranışı körlemesine uygulanamaz.
Kimlik host'unun protokole uygun ingress/hata/CSRF/cookie politikası ayrıca tasarlanmalıdır;
mevcut iş API host'unu değiştirip bütün OIDC uçlarını oraya eklemek bu önerinin parçası değildir.

## Kabul öncesi inceleme ve küçük doğrulama çalışması

Önce öneri proje sahibi tarafından incelenir. Ardından kurulumdan önce somut akış/sınırlar yazılır;
frontend ve ürün geliştirmesi açılmaz. Sürüm seçimi/audit ve .NET 10 uyumu uygulama aşamasında doğrulanır.
Ayrı süreç/veritabanlarıyla şu kabul kanıtları gerekir:

1. Kayıt sonrası yalnızca doğrulama; doğrulanmamış hesaba uygulama token/oturumu veya kurtarma yetkisi verilmemesi.
2. Tek kullanımlı doğrulama/kurtarma, süre aşımı, yeniden gönderim ve iptal davranışları.
3. İki örnek istemciyle kullanıcı SSO'su; gerçek ürün veya frontend gerektirmeyen test istemcileri.
4. Kullanıcı token'ının yönetimde, yönetici kimliğinin müşteri girişinde otomatik kabul edilmemesi.
5. Aynı e-postalı hesapların parola/doğrulama/kurtarma bağımsızlığı; veritabanı erişim kimliklerinin ayrılığı.
6. İlk süper adminin tek seferlik güvenli kurulumu; herkese açık admin kaydının bulunmaması.
7. Sonraki sınırlı adminin rol yükseltememesi; oturum/yetki iptali ve denetim davranışları.

Bunlar bugün çalıştırılmış auth testleri değildir. Bu turda yalnızca resmi kaynak araştırması,
belge tutarlılığı/bağlantı ve format kontrolü yapılmıştır; hiçbir aday kurulmamıştır.
