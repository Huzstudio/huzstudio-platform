# Mail merkezi

ADR-0017'nin Resend taşıyıcısı ve ADR-0020'nin ayrı AdminApi/BFF sınırı kullanılır.
PublicApi kendi kullanıcı ve mail verisinin tek yazma sahibidir. AdminApi public DB'ye
bağlanmaz; 30 saniyelik, aktör/scope/method/path/query/body hash bağlı assertion ile çağırır.
İç yollar gateway'den yayınlanmaz. Yeni sağlayıcı veya mesajlaşma teknolojisi eklenmez.

## Yönetim sözleşmesi

| Yol | Yöntem | İzin |
| --- | --- | --- |
| /admin/v1/mail/overview | GET | platform.mail.read |
| /admin/v1/mail/messages | GET | platform.mail.read |
| /admin/v1/mail/messages | POST | platform.mail.send |
| /admin/v1/mail/messages/{id}/retry | POST | platform.mail.manage |
| /admin/v1/mail/messages/{id}/cancel | POST | platform.mail.manage |

İzinler Viewer/AccessManager'a otomatik eklenmez. Kök hesap kataloğu dinamik okur;
özel rollere açıkça atama yapılır. Panel mail.read ile açılır; alıcı seçimi ayrıca
platform.users.read gerektirir. Yazmalar admin CSRF ve güncel yetki kontrolüne tabidir.
Retry/cancel listeden dönen version değerinin çift tırnaklı If-Match biçimini ister;
eksik428, eski412. Okuma/yazma AdminApi audit'ine, gönderim/değişiklik kaynak servisin
PII'siz management audit'ine kaydedilir. Ham body/token/provider cevabı loglanmaz.

GET messages: pageSize1–100 (25), status, purpose, search (e-posta başlangıcı/en çok100),
cursor. Sıra CreatedAt azalan, Id azalan. Cursor aktör/filtre bağlı, korumalı,15 dakika;
hatalı cursor/filtre400. items/nextCursor döner; gövde veya güvenlik token'ı dönmez.
Overview son24 saatte oluşturulan kayıtların güncel durumlarını sayar; taşıyıcı modu,
90 günlük saklama ve uygulanan otomatik mail amaçlarını bildirir. Tarihler UTC'dir.

POST messages: requestId(UUID), subject(1–200/kontrol karakteri yok), body(1–8000/düz metin),
audience(selected|verified), userIds, scheduledAt(null veya en çok30 gün ileri).
İstek16KiB bütçesindedir. selected en çok100 benzersiz kullanıcı; verified en çok1000
etkin/doğrulanmış kullanıcının gönderim anındaki snapshot'ıdır. Hiç alıcı yoksa veya limit
geçilirse409 ve hiçbir mail eklenmez. selected içindeki uygun olmayan tek alıcı da tüm
isteği reddeder. Yönetici başına saatte2000 alıcı kotası429 üretir. Her alıcı ayrı zarf alır.

Aynı requestId/aktör/aynı JSON byte'ları90 günlük kayıt süresinde aynı batchId/queued
sonucunu200 ile döndürür; ilk kabul202. Farklı içerik/aktör409. Global transaction advisory
lock yarışan toplu kabulleri ve kota kontrolünü serileştirir. Ağ hatasında otomatik yeni
requestId üretmeyin; aynı isteği kullanın. Kuyruğa kabul, taşıyıcı veya gelen kutusu teslimi değildir.

## Kuyruk ve gizlilik

PublicApi'ye AddMailOperations migration'ı ayrı migrator ile uygulanır; startup migration yapmaz.
MailWorker her2 saniyede10 hazır kaydı FOR UPDATE SKIP LOCKED ile alır; bir hata sonraki
alıcıyı durdurmaz. Gönderim öncesi kullanıcı etkinliği/onayı/e-postası tekrar kontrol edilir.
Mail body Data Protection ile şifrelenir; kabul/iptal/son geçerlilikte silinir.
Metadata (alıcı/konu/amaç/zaman/deneme/durum)90 gün tutulur ve mail.read PII iznidir.

Durumlar queued, retrying, accepted, failed, expired, cancelled. En çok5 otomatik deneme;
manual backoff4/8/16/30 dakika. Manual mail planlanan zamandan20 saat sonra sona erer.
Retry başarısız ve henüz geçerli manual kaydı aynı Resend idempotency kimliğiyle tekrar
kuyruğa alır; cancel henüz kabul edilmemiş manual kaydı iptal eder. Sağlayıcının24 saatlik
idempotency penceresini aşmamak için20 saatlik son geçerlilik kullanılır. Gönderim sırasında
süreç çökmesi/DB kesintisi olabilir; mutlak exactly-once garantisi verilmez.

Otomatik confirmation/password-reset/email-change mesajları mevcut korumalı outbox ve
challenge doğrulamasından geçer. Dispatcher token'sız bir metadata kaydı tutar; hata sonrası
10/20/40/60 saniye aralığıyla en çok5 deneme yapar. Bekleyen/başarısız eski kayıtlar yeni
kayıtları bloke etmez. Geçersiz challenge iptal, geçen süre expired olur. Panelden güvenlik
token'ı yeniden oynatılmaz; kullanıcı ilgili akıştan yeni istek başlatır.

Local taşıyıcı yalnız Development'ta private mailbox'a yazar; dışarıya mail gitmez.
Resend mevcut sunucu ayarlarını kullanır. Otomatik testlerde gerçek gönderim açılmaz.
Geçmiş kayıtlar migration öncesine geriye dönük doldurulmaz; bekleyen outbox işlenince görünür.

Bu sürüm genel kullanıcı operasyonel maillerini kapsar. Yönetici davet/reset taşıyıcısı ayrı
kimlik alanında kalır. Pazarlama izni/abonelikten çıkış, sağlayıcı webhook'uyla gelen kutusu
teslim/geri sekme/açılma takibi, ek dosya ve şablon düzenleme uygulanmış olarak sunulmaz.

## Doğrulama

Locked restore/audit, Release build, dotnet format,40 host/kimlik birim testi,49 gerçek
PostgreSQL/HTTP testi ve7 mail/admin/tema browser testi geçti. Senaryolar: şifreli gövde,
idempotent tekrar kabulü, uygun olmayan alıcı/yetki reddi, If-Match, başarısız zarfın diğer
alıcıyı engellememesi, güvenli geçmiş, zamanlama, önizleme/Escape ve iptal. Geçici DB backup
restore, kalıcı key/session restart ve DB kesintisi kontrolleri geçti. Gerçek dış e-posta
gönderilmedi. verify-local ve temel host Docker non-root/read-only/health smoke geçti;
mail host'larının production container/TLS/Resend teslimi bu kanıtın dışında kalır.
