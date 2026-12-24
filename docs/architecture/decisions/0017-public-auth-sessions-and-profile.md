# ADR-0017: Genel kullanıcı oturumu ve merkezi profil

Durum: Kabul edildi — genel kullanıcı auth ve ortak profil gereksinimiyle yetkilendirildi.

## Karar

Genel kullanıcı kimlik host'u merkezi profilin tek yazma sahibidir. İsim ve soyisim kayıt
sırasında zorunludur; fotoğraf, doğum tarihi, ülke, il, ilçe ve telefon isteğe bağlıdır.
Bunlar ürün üyeliği veya işletme profili değildir. Yönetici hesaplarına kopyalanmaz.
Telefon E.164 biçiminde saklanır; SMS doğrulaması olmadan doğrulanmış sayılmaz.
Doğum tarihi saat dilimsiz ISO tarihtir; gelecek tarih reddedilir. Ülke ISO 3166-1 alpha-2,
il/ilçe sınırlı serbest metindir; adres doğruluğu veya resmi nüfus bilgisi iddia edilmez.

Profil kayıt gövdesinde alınır. Doğrulanmamış hesap sonradan profil endpoint'ine erişemez.
Fotoğraf güvenlik nedeniyle ayrı doğrulanmış kullanıcı yüklemesidir: kayıt sırasında elde
edilmiş bir dosya URL'sine veya uzak içerik indirmeye güvenilmez. Ön kayıt fotoğrafı için
genel anonim upload yüzeyi açılmaz. Fotoğraf uygulama tarafından decode/re-encode edilir;
EXIF/orijinal ad saklanmaz. Dosya R2'de, opak referans PostgreSQL'dedir; owner-only endpoint'ten sunulur.
Kayıtta fotoğraf alanı isteğe bağlı olduğundan kullanıcı doğrulama/giriş sonrasında tamamlar.

Tarayıcı SSO'su host-only HttpOnly cookie ve OpenIddict Authorization Code + S256 PKCE
üzerinden çalışır. Özel JWT/parola grant'i yoktur. Cookie 8 saat mutlak, sliding kapalıdır;
her istekte DB oturum/stamp/aktif/doğrulanmış durumu kontrol edilir. CSRF token'ı giriş ve
cookie yetkisi kullanan bütün yazma işlemlerinde zorunludur. Cookie domain ayarlanmaz.
Yerel HTTP istisnası yalnızca Development loopback içindir; üretimde Secure zorunludur.

Access token 5 dakika, authorization code 1 dakika, refresh token 7 gündür; kullanıcı,
oturum ve hesap security stamp'i yeniden denetlenir. Refresh rotation/replay OpenIddict
storage ile uygulanır. Profil API'si doğru audience ve token entry durumunu doğrular.
İzin verilen istemci ve redirect URI'ler operatör CLI provision işlemiyle oluşturulur;
HTTP dynamic registration ve wildcard redirect yoktur. Test istemcileri ürün değildir.
OIDC uçları JSON Problem Details middleware'inden ayrı protokol dalındadır; aynı ingress,
boyut/kota/zaman ve gizlilik kuralları korunur. SSO iki kayıtlı test istemcisiyle kanıtlanır.

Parola değiştirme, sıfırlama ve e-posta değiştirme tüm mevcut oturumları/token yetkilerini
iptal eder; yeni giriş gerekir. Kurtarma yalnızca doğrulanmış aktif hesaba mesaj üretir;
istek genel 202, token 30 dakika, tek kullanım ve kullanıcı/amaç bağlıdır. E-posta değişikliği
mevcut parolayı ve yeni adresin doğrulanmasını gerektirir; değişiklik tamamlanana kadar eski
adres geçerlidir. Güvenlik olayları ayrı DB audit tablosuna sabit olay adı ve opak kullanıcı
kimliğiyle atomik yazılır; parola/token/e-posta/telefon/IP içermez. Otomatik saklama 90 gündür.

Resend seçilmiştir; canlı gönderim açık yapılandırma gerektirir. Anahtar yalnızca ortam/sır
deposundan gelir; depoda veya sohbette yeniden yayımlanmaz. Outbox idempotency anahtarı
kullanılır, dış hedef sabit HTTPS api.resend.com'dur, redirect ve HTTP credential logları kapalıdır.
Yerel/CI testler sahte taşıyıcı kullanır; gerçek alıcıya göndermez. Anahtar/sertifika/yedekleme
üretim ön koşullarıdır; yerel test kanıtı üretim işletim onayı sayılmaz.

## Dayanak ve sınırlar

- [OpenIddict ASP.NET Core](https://documentation.openiddict.com/integrations/aspnet-core)
- [PKCE](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange)
- [Token iptali](https://documentation.openiddict.com/configuration/token-storage)
- [ASP.NET Core CSRF](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery)
- [Resend idempotency](https://resend.com/blog/engineering-idempotency-keys)

Google/Apple, isteğe bağlı MFA, yönetici giriş/rol yönetimi, ürün/organizasyon erişimi,
frontend, DNS ve Hetzner dağıtımı bu uygulamanın dışında kalır. Dağıtık abuse önlemi ve
üretim yük/SLO kanıtı canlı ortam hazırlığıdır; yerel süreç içi kota bunların yerine geçmez.

## API geliştirme uyumu

Üretim/dış tüketicisi olmayan kayıt v1 geliştirme sözleşmesine proje sahibinin açık talebiyle
firstName/lastName zorunlu girdileri eklenir; örnekler ve testler aynı değişiklikte güncellenir.
Yayınlanmış tüketici sözleşmesinde bu değişiklik major gerektirir. Ortak görsel depolama/format
kararı [ADR-0018](0018-r2-webp-media.md) ile ayrıntılandırılmıştır.
