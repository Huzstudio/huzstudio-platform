# Kalıcı yerel çalışma ortamı

Bu ortam günlük geliştirme içindir. verify-identity.py geçici CI/test verilerinin sahibi olmaya
devam eder; günlük veritabanları test fixture'larına verilmez. Eski --serve süreçleri taşınmaz veya
silinmez. .NET SDK10.0.402, Node24.20.0/npm11.19.0, Python3.11+, Docker ve kardeş huzstudio-admin
checkout'u gerekir. Frontend kaynağı ayrı depoda kalır; araç yalnız mevcut build/start komutunu çağırır.

Backend deposundan:

```sh
python3 scripts/dev.py up
python3 scripts/dev.py status
python3 scripts/dev.py logs --service admin
python3 scripts/dev.py down
```

up locked restore/build, üç ayrı PostgreSQL volume, ayrı owner/runtime rolleri, idempotent migration,
API readiness, ortak yerel telemetri ve frontend standalone build/start işlemlerini yapar.
Zaten çalışan API migrate edilmez; kod/schema güncellemesinde önce down sonra up çalıştırın.
API public5301/platform5302/admin5303, panel http://localhost:5304/login. Port doluysa başka süreci
kapatmaz. İlk kurulumda --base-port ve --frontend ile dört ardışık port/kardeş checkout seçilebilir.
Sonraki çağrılar saklanan ayarları kullanır. Varsayılan state ~/.local/share/huzstudio/development;
--state ile ayrı ortam seçilebilir. Aynı state için eşzamanlı komutlar reddedilir.

State0700; config/log/PG env dosyaları0600. Container ve volume adları state kimliğinden gelir;
sahiplik label'ı olmayan kaynaklar devralınmaz. Native süreçler PID + başlangıç zamanıyle
izlenir, PID başka uygulamaya geçmişse sinyal gönderilmez. up kısmen başarısız olursa status/down
ile yalnız bu ortama ait kaynakları kontrol edin; otomatik force-kill/veri silme yoktur.

## İlk yönetici

```sh
python3 scripts/dev.py bootstrap --email operator@example.com
```

Önce up çalıştırın. Davet private state/admin/identity/mailbox dizinine yazılır; UserId/Token alanları
panel /activate ekranına girilir, parola orada seçilir. Root parolası seed edilmez. Tekrar bootstrap
mevcut root'u değiştiremez. Kendi test hesaplarınızı public API'ye oluşturarak ekleyebilirsiniz;
email doğrulaması private state/public/identity/mailbox dosyalarındadır. Bu dizinleri paylaşmayın.

## Kalıcılık ve dış servisler

Normal down ve makine/Docker yeniden başlatması PostgreSQL volume'larını ve DP/OIDC/MFA
anahtarlarını silmez. State veya volume'lardan yalnız birini kaybetmek kurtarma değildir.
Bu bir production yedeği değildir; dış yedekleme hedefi henüz seçilmedi.
E-posta varsayılan Local mailbox, görsel depolama Disabled, Turnstile Development kapalıdır.
Ambient shell'deki production secret'ları otomatik miras alınmaz; gerçek Resend/R2 anahtarları
ve Cloudflare widget'ı önceki ayrı yerel çalışma ortamını etkilemeden bu ortamda etkinleşmez.
Medya503 açık şekilde kullanılamıyor anlamındadır; kaybolan in-memory görsellerle sahte kalıcılık yoktur.
Gerçek dış servis testleri verify-email.py/verify-r2.py ile açık operatör komutları olarak kalır.

Telemetri mevcut huzstudio-telemetry-local Compose projesini kullanır; port3030/4318 ve kendi
kalıcı volume'u vardır. down ortak telemetriyi kapatmaz/silmez. --without-telemetry yalnız açmayı
atlar. Yerel LGTM üretim topolojisi değildir. logs yalnız açık operatör komutudur; dosyalar
credential/challenge içerebilen private çalışma diziniyle aynı gizlilik sınırındadır.

## Açık sıfırlama

```sh
python3 scripts/dev.py reset --confirm DELETE-LOCAL-DATA
```

Yalnız seçilen state'in sahiplik label'ı doğrulanan üç container/volume'u ve private anahtar/mailbox/
ayar/log dosyaları silinir. Aynı komut eski test ortamlarını, diğer state'leri veya ortak Grafana
volume'unu silmez. Geri dönüşü yoktur; normal durdurma için down kullanın. Yeniden up yeni DB ve
anahtarlar üretir. root yeniden açık bootstrap gerektirir.

## Doğrulama

`python3 -m unittest discover -s tests/deployment -v` dosya izinleri, ortam sınırları ve PID
sahipliğini sınar. `python3 scripts/verify-persistent-local.py` günlük state yerine ayrı geçici
state ve portlarda gerçek PostgreSQL kullanıcı/profil/oturum oluşturur; down/up sonrası DB,
anahtar dosyaları ve giriş cookie’sinin çalıştığını doğrular, yalnız kendi kaynaklarını açık reset
komutuyla siler. CI Linux üzerinde çalıştırır; frontend build/browser kontrolleri ayrı depodadır.

## Genel kullanıcı e-postasını Resend ile etkinleştirme

Günlük ortam varsayılan olarak Local taşıyıcı kullanır. Gerçek gönderim için açıkça seçilmiş,
Git dışındaki private `state/public/delivery.json` dosyası kullanılır:

```json
{
  "mode": "Resend",
  "environmentFile": "/absolute/private/path/resend.local.env"
}
```

Hem seçim hem environment dosyası operatöre ait ve 0600 izinli olmalıdır; symlink kabul edilmez.
Environment dosyası yalnız `Delivery__Mode=Resend`, `RESEND_API_KEY`, `RESEND_FROM_EMAIL` ve isteğe
bağlı `RESEND_FROM_NAME` içerir. Tırnaklı değerler desteklenir; shell çalıştırılmaz veya değişken
expand edilmez. Bilinmeyen/tekrarlı anahtar veya eksik sender ayarı reddedilir. Sırlar settings.json'a,
loglara veya Git'e yazılmaz; yalnız public süreç ortamına yüklenir. Admin ve platform süreçleri
bu ayarları almaz. Seçim yeniden başlatmalarda korunur; public API yeniden başlatılmalıdır.
Testler ayrı state kullanır, bu seçimi devralmaz ve gerçek e-posta göndermez.
Seçim dosyası kaldırılıp public süreç yeniden başlatılırsa Local taşıyıcıya dönülür.

### Açık R2 medya seçimi

Varsayılan hâlâ Disabled'dır. Operatör `state/public/media.json` içine
`{"mode":"R2","environmentFile":"/mutlak/özel/r2.local.env"}` seçimini koyabilir. JSON ve
ortam dosyası 0600, kullanıcıya ait, symlink olmayan dosyalar olmalıdır. Ortam yalnız Media__Mode
ve R2__AccountId/Bucket/AccessKeyId/SecretAccessKey anahtarlarını kabul eder. Sırlar state seçimine
kopyalanmaz. Public süreç yeniden başlatıldığında seçim korunur; Test media otomatik etkinleşmez.
R2 ayarı bulunması ağ/izin garantisi değildir; açık `scripts/verify-r2.py` smoke ile doğrulanır.
