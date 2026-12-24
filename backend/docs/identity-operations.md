# Kimlik işletimi ve üretime geçiş kapıları

Bu belge canlı sistem kurulmuş olduğunu belirtmez. Bugünkü çalışma yerel API/test kanıtıdır.

## Sırlar ve anahtarlar

- Kullanıcı/admin DB, runtime/migrator rolleri ve anahtarları ayrı tutulur. Runtime DDL yapamaz.
- SMTP yerine Resend API taşıyıcısı seçildi. Anahtarlar yalnızca ortam/sır deposunda; çıktı ve Git'te yoktur.
- Production/Staging: Resend, VerifyFull DB TLS, HTTPS issuer/host ve üç private PFX ayarı gerekir.
  Data Protection key ring kalıcı ve sertifikayla şifreli olur; signing/encryption anahtarları ayrıdır.
- Sertifika son geçerliliği başlangıçta doğrulanır. Otomatik ACME, secret vault veya rotasyon servisi kurulmadı.
  Rotasyonda eski doğrulama/decryption/DP anahtarlarının token/oturum ömrü boyunca erişilebilirliğini
  koruyan çok anahtarlı rollout planı ayrıca doğrulanmadan eski dosyayı silmeyin. Mevcut startup tek
  signing/encryption PFX yükler; kesintisiz production rotasyonu tamamlanmış sayılmaz.
- Admin host'una public PFX/key ring/issuer/client/session credential vermeyin.
  Admin yalnızca kendi DP koruma sertifikasını kullanır; OIDC signing/encryption uçları açılmaz.
  İlk kök kurulum/davet yenileme ve yönetici yetki sınırları admin-access-api.md belgesindedir.
- Sohbette paylaşılmış geçici API/S3 anahtarlarını yenileyin; yerel private dosyayı güncelleyip yeniden başlatın.
  Genel Cloudflare hesap yönetim token'ı uygulama tarafından kullanılmaz.

## Yedekleme ve kurtarma

PostgreSQL backup, R2 nesneleri, Data Protection key ring ve onu açan sertifika/private key,
OIDC signing/encryption private key'leri birlikte kurtarılabilir olmalıdır. Birini kaybetmek geçmiş
oturum/token/mesajların açılamamasına neden olabilir. Yedekler şifreli, ayrı erişimle, sürümlü ve
geri yükleme tatbikatlı saklanır; RPO/RTO ve saklama süresini canlı kapasite/topoloji seçimiyle belirleyin.

verify-identity.py geçici kullanıcı/profil/oturum/audit verilerini pg_dump ile alır, ayrı DB'ye
pg_restore yapar ve sayıları karşılaştırır. Ayrıca aynı private key ring ile süreç yeniden başlatmada
bekleyen doğrulama token'ının çalıştığını sınar. Bunlar birlikte anahtar+R2+DB felaket kurtarma
tatbikatının yerine geçmez. Otomatik backup schedule, production key recovery ve R2 replication yapılmadı.

Schema değişimi ayrı migrator CLI'sı ile; startup'ta otomatik migration yok. İleri migration ve
tekrar uygulama testlidir. Canlı migration öncesi backup, model farkı, lock süresi, restore uyumu ve
rollback/forward fix planını inceleyin. Migration Down kullanmak tek başına veri kurtarma planı değildir.

## Güvenlik, audit ve kapasite

Audit credential değişimiyle aynı transaction'da; opak kullanıcı/sabit olay/zaman, 90 gün retention.
PII/credential/request body/IP yoktur; immutable harici arşiv veya SIEM henüz kurulmadı.
İstek loglarında query/body, cookie veya Authorization açmayın. Resend/R2 SDK response loglarını açmayın.

Parola hash iterasyonu 210000; en az 15/en çok 128 karakter; lockout 5/15 dakika.
Dağıtık IP/cihaz abuse kontrolü, breached-password taraması, e-posta domain riski ve istemci bazlı
kotaya geçiş canlı trafik/tehdit ölçümüyle ayrı çalışmadır. Mevcut instance kotası DDoS koruması değildir.
Cookie merkezi origin'de kalır; CSRF/CORS ve proxy allowlist ortamda tekrar test edilir.

Temsilî yükte login/hash, DB pool, R2/WebP CPU/native bellek ve outbox gecikmesini ölçün.
Gerçek TLS/proxy, e-posta SPF/DKIM/DMARC/teslim, CDN access/cache/purge, kullanıcı veri saklama/silme
ve anahtar rotasyonu doğrulanmadan bu yerel uygulamayı üretime hazır olarak değerlendirmeyin.
Frontend ve ürün yetkileri bu çalışmanın dışındadır; merkezi giriş tek başına ürün erişimi sağlamaz.

MFA sırları realm/user amaçlı DP ile şifrelenir; kurtarma kodları hash'lenir. Keyring/koruma
sertifikası kaybı MFA faktörlerini de etkiler. Parola reseti MFA'yı devre dışı bırakmaz.
Organizasyon DB ve keyring yedeği kimlik yedeklerinden ayrı tutulur. Dağıtım dosyaları
[hazırlık sözleşmesidir](deployment-readiness.md); canlı topoloji kurulmuş değildir.
