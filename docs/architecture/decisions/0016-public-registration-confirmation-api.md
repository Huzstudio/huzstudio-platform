# ADR-0016: Genel kullanıcı kayıt ve doğrulama API'si

Durum: Kabul edildi — sonraki API adımı kullanıcı tarafından yetkilendirildi. Tarih: 23 Ekim 2026.

## Karar ve kapsam

Yalnızca PublicApi üzerinde POST /auth/v1/registrations, POST /auth/v1/email-confirmations ve
POST /auth/v1/email-confirmations/resend eklenir. Kayıt/yeniden gönderim genel 202, başarılı
onay 204, geçersiz/süresi dolmuş/kullanılmış doğrulama 400 döner. Doğrulama POST gövdesinde e-posta sahibi parolayı kesinleştirir; bekleyen hesapta başka birinin
seçtiği parola onay sonrasında korunmaz. Bu, e-posta doğrulamasının parçasıdır. Hiçbir yanıt oturum,
cookie veya access/refresh token vermez. AdminApi üzerinde bu yollar açılmaz.
Frontend, login/SSO, parola kurtarma, Google/Apple ve canlı SMTP kapsam dışıdır.

Identity e-posta doğrulama token sağlayıcısı ve ayrı public Data Protection amaç/anahtar alanı
kullanılır. Token süresi bir saat, yeniden gönderim aralığı hesap başına 60 saniyedir.
Kullanıcı kaydı ve korumalı teslim kuyruğu aynı PostgreSQL transaction'ında yazılır.
Kullanıcıda yalnızca geçerli doğrulama token'ının SHA-256 özeti ve süre bilgisi tutulur;
onay/yeniden gönderim satır kilidiyle tek kullanımı ve eski token iptalini korur.
Parola 15–128 karakter, zorunlu karakter türü olmadan Identity hasher ile saklanır;
PBKDF2 iteration ayarı 210000'dir. Kamu API profilinin başlangıç sınırı 2 eşzamanlı istek,
30 istek/dakika ve 16 KiB gövdedir. Bunlar üretim kapasitesi veya dağıtık saldırı koruması değildir.

## Yerel teslim

Bu adımda teslim yalnızca Development ortamında, açık özel bir klasöre yapılır. Outbox payload'ı
Data Protection ile korunur; dispatcher yerel test mesajını private dosyaya yazar. Gerçek alıcıya
mesaj gönderilmez; HTTP mailbox/debug-token endpoint'i açılmaz. Mailbox en çok 100 dosya tutar;
süresi geçen yerel dosyalar ve kuyruk girdileri temizlenir. Teslim hatası kuyruk girdisini kaybettirmez.
Kalıcı anahtar dizini özel dosya izinleriyle korunur; üretim key encryption/SMTP tasarımı yapılmadan
bu yerel taşıyıcı Production'da başlatılamaz. API yanıtı mailin teslim edildiğini garanti etmez.

## Gerekçe ve kabul

Önce DB commit, sonra ayrı teslim: gönderim hatası hesapla token arasında tutarsızlık yaratmamalı.
Varsayılan Identity confirmation tek başına replay/eşzamanlılık politikasını kanıtlamaz; DB durumu
ve transaction kontrolleri eklenir. Genel yanıtlar hesap varlığını açıklamaz; mutlak zamanlama eşitliği iddia edilmez.
Gerçek PostgreSQL/HTTP testleri doğrulama-bekliyor hali, şifre hash'i, token replay/expiry,
yeniden gönderim/kota, eşzamanlı onay ve admin ayrımını sınar. Token/parola sabitleri merkezi policy
dosyasındadır; host trafik sınırları yapılandırılır. Gelecekte ölçümle değiştirilebilir. API OpenAPI response metadata'sı içerir; dokümantasyon UI'si açılmaz.
