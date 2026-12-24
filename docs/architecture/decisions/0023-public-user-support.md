# ADR-0023 — Genel kullanıcı güvenlik görünümü ve görsel moderasyonu

Durum: Kabul edildi. Tarih: 2026-10-24.

Yönetim paneli genel kullanıcıların güvenlik durumunu ve profil görselini, birbirinden ayrı
`platform.users.security.read`, `platform.users.media.read` ve `platform.users.media.manage`
izinleriyle yönetir. Hassas yeni izinler mevcut yerleşik rollere otomatik eklenmez.
PublicApi veri sahibidir; AdminApi kısa ömürlü, hedef/HTTP yöntemi/gövde ile bağlı management
assertion kullanır. Admin doğrudan public veritabanına erişmez.

Güvenlik görünümü e-posta doğrulama, erişim, MFA, kilit bitişi ve etkin oturum sayısını gösterir.
Parola, security stamp, token, kurtarma kodu, MFA sırrı ve oturum cookie değeri gösterilmez.
Görsel moderasyonu mevcut WebP'yi yetkili, önbelleksiz bağlantıyla görüntüler ve sürüm koşullu
olarak kaldırır. Nesne anahtarı/CDN adresi tarayıcıya verilmez. Kaldırma mevcut asenkron nesne
silme işçisini kullanır; depolama kesintisi kullanıcı profilinden ayırmayı engellemez.

Okumalar ve değişiklikler her iki kimlik alanında audit edilir. Değişikliklerde CSRF, If-Match ve
tek kullanımlık assertion makbuzu korunur. Yönetici kullanıcı adına giriş yapamaz; parola/MFA
sıfırlama, doğrulamayı atlama ve kalıcı hesap silme bu kararın kapsamı değildir.
