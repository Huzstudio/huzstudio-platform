# Canlıya geçiş ve kurtarma prosedürü

Bu prosedür hazırlıktır; sunucu kurulmuş veya yedekleme hizmeti çalışıyor anlamına gelmez.
Her sürümde sorumlu operatör, zaman, image digest, migration ve test sonuçları kaydedilir.
Secret, e-posta token'ı ve resolved Compose çıktısı bu kayda eklenmez.

## 1. Ön kontrol

Üç ayrı 0600 operatör env dosyası ve üç ayrı 0700 private dizin hazırlayın. Runtime env içinde
owner/migrator ve bootstrap ayarları bulunmaz. PFX/keyring dosyaları container UID'si tarafından
okunabilir olmalı; diğer kullanıcılara açılmaz. Yanlış izinleri chmod777 ile düzeltmeyin.

```sh
python3 scripts/verify-deployment.py --public /secure/public.env --admin /secure/admin.env --platform /secure/platform.env
```

Bu komut sır değerlerini yazmaz, değişiklik yapmaz. Eksik Turnstile/Resend/R2, HTTP origin,
yetersiz DB TLS ve migration credential'ını yakalar. Başarılı olması gerçek credential/CA/rol
ayrıcalıklarını veya sunucu erişimini doğrulamaz. Ortam formatı literal KEY=value'dur; shell export,
quote/interpolation yoktur. Ekstra/env dışı production override vermeyin.

## 2. Sürüm ve migration

Önce tüm CI kontrolleri yeşil olmalı. Üç backend image'ını aynı kaynak commit'inden oluşturun;
her image'ın digest'ini kaydedin, previous release digest'lerini saklayın. Latest ile rollback yapmayın.
Önce DB+anahtar yedeği alın ve ayrı ortamda kurtarılabilir olduğunu doğrulayın.

Migration incelemesinde tablo boyutu, lock süresi, indeks maliyeti ve eski image uyumunu değerlendirin.
Her host'un --migrate komutunu ayrı migrator env ile tek sefer çalıştırın; eşzamanlı migration
çalıştırmayın. Başarısızlıkta rollout'u durdurun. Migration credential'larını runtime'a taşımayın.
Backward-compatible schema ile deploy edin; kolon silme/yeniden adlandırmayı ayrı sürüme bırakın.
İlk admin --bootstrap işlemi açık operatör komutudur; tekrarlı seed/password ayarı yapılmaz.

Yeni image'ı önce private health/readiness ile, ardından gateway üzerinden kontrol edin. Public
OIDC discovery ve JWKS, code/PKCE/refresh; admin login/CSRF/MFA ve public/admin izolasyonu sınanır.
/internal ve bilinmeyen yollar dışarıdan404; admin HTML/RSC/API yanıtları no-store olmalıdır.
Turnstile widget action/hostname'i gerçek domain üzerinden doğrulanmalıdır.

## 3. Yedek kapsamı ve geri yükleme

Üç DB için ayrı pg_dump custom-format yedeği, ayrıca üç private dizin ve OIDC PFX'leri gerekir.
pg_dump client/server major uyumunu kontrol edin. DB'nin runtime kullanıcısına yedekleme için
fazladan ayrıcalık vermeyin; ayrı backup rolü ve private pg_service/pgpass dosyası kullanın.
Parola komut satırı veya shell history'ye girmez. Mantıksal DB dump'ları arasında atomik snapshot
olmadığı için felaket tatbikatında tutarlılık sınırını belirtin; tutarlı restore noktası gerekiyorsa
bakım penceresinde yazmaları/outbox işçilerini durdurup yedek alın.

Yedekleri plaintext ortak diskte bırakmayın. Kurumun seçtiği şifreli yedek deposunda ayrı anahtar,
minimum erişim ve ayrı konum kullanın. Her yedeğin checksum, DB server/client sürümü, source commit,
image digest ve dosya envanterini şifreli manifest'te tutun. Şifreleme anahtarı yedeğin yanında olmaz.
Retention/RPO/RTO henüz belirlenmediği için operatör bunları yazılı seçmeden scheduler kurulmuş sayılmaz.
R2 için bağımsız nesne yedeği gerekir; profil fotoğrafı silme işçisi geri alma sistemi değildir.

Tatbikat: ayrı boş DB'lere restore edin, aynı realm keyring ve onu açan eski PFX'i geri koyun,
servisleri dış e-posta/nesne silme işçileri kapalı izole ağda başlatın. Sayılar yanında örnek profil,
MFA ve mevcut token/oturumun açılabilmesini doğrulayın. R2 nesnesiyle profile PhotoKey ilişkisinin
korunduğunu kontrol edin. Süreyi ölçüp RTO ile karşılaştırın. Kaynak DB'ye pg_restore --clean
çalıştırmayın. Gerçek sır veya kullanıcı verisini CI artifact'ine yüklemeyin.

Mevcut scripts/verify-identity.py geçici PostgreSQL restore, oturum/key restart ve outage kanıtıdır;
production yedek deposu ve tüm anahtar+R2 kurtarma tatbikatının yerine geçmez.

## 4. Geri dönüş ve olay yönetimi

Readiness bozulur, login/refresh hata oranı artar veya güvenlik sınırı ihlal edilirse rollout durur.
Schema eski image ile uyumluysa önceki digest'e geri dönün; Down migration'ı otomatik çalıştırmayın.
Uyumsuzsa yazmaları kapatıp forward fix veya ayrı DB'ye doğrulanmış restore planını uygulayın.
Eski DP/signing/encryption PFX'lerini mevcut token ömrü boyunca saklayın; tek sertifikalı mevcut
host ile kesintisiz signing-key rotasyonu doğrulanmadı. Sertifika silmek rollback yöntemi değildir.

Alert kurallarının firing olması bildirim teslimi değildir. Alıcı ve kanal seçildiğinde gerçek
sentetik alarm üretip on-call teslimini doğrulayın. Log/metric retention ve disk kapasitesi ayrıca
seçilir. Yerel LGTM all-in-one production servisi olarak kullanılmaz.

## 5. Dış hizmet kanıtı

R2: scripts/verify-r2.py sadece kendine ait sentetik nesneyi yazar/okur/siler. Gerçek bucket'ı
public yapmaz. Resend: scripts/verify-email.py --recipient <operator-mailbox> tek mesaj gönderir;
API accepted sonucu inbox teslimi değildir. Alıcı spam/inbox kontrolünü ayrıca kaydeder.
Bu komutlar CI veya normal build'de otomatik çalışmaz. Sohbette paylaşılan eski secret'ları canlıya
çıkmadan rotate edin ve private dosyaları güncelleyin; kaynak kodda secret bulunmamalıdır.
