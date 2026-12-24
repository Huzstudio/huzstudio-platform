# Mail merkezi

Platform → Mail merkezi (/mail), platform.mail.read izniyle açılır. Aynı Kumo yüzeyleri,
semantik tokenlar ve Açık/Koyu/Sistem teması kullanılır. Backend bağlantısı yoksa hata/yeniden
deneme gösterilir; örnek veri veya başarılıymış gibi gösterilen gönderim yoktur.

- Tüm gönderimler: alıcı e-posta başlangıcı, tür ve durum filtresi; gerçek cursor sayfalama.
- Kuyruk: başlangıçta queued; retrying ve diğer durumlara filtreyle geçilebilir.
- Gönderilemeyenler: başlangıçta failed; süresi dolmuş/iptal kayıtlar da filtrelenebilir.
- Otomatik mailler: e-posta onayı, parola sıfırlama, e-posta değişikliği; tetikleyici ve gerçek kayıtlar.
- Yeni mail: seçili en çok100 alıcı veya tüm etkin/doğrulanmış en çok1000 kullanıcı;
  konu/düz metin/yerel saat diliminde isteğe bağlı zamanlama, önizleme ve açık gönderim onayı.

Gönderim platform.mail.send, manual başarısız maili tekrar kuyruğa alma/iptal platform.mail.manage
ister. Tekil kullanıcı seçimi ayrıca platform.users.read ister. Eski sürüm412 hatası güncel
listeyi yenilemeyi gerektirir. Failed/expired otomatik maillerin token'ı panelden oynatılmaz;
kullanıcı ilgili hesap akışından yeni istek başlatmalıdır.

BFF yalnız overview/messages GET, messages POST ve UUID/retry|cancel POST yollarını aktarır.
Mevcut16KiB body, Origin/CSRF, no-store ve yalnız admin cookie forwarding sınırları korunur.
Retry/cancel listeden gelen version'ı If-Match olarak iletir. Gönderim isteği aynı form içeriği
ve requestId ile tekrar denenir; backend tekrar kabulü aynı gruba bağlar. Form içeriği browser
storage'a kaydedilmez. Sayfadan ayrılınca kaydedilmemiş içerik kaybolur.

Üst sayılar son24 saatte oluşturulan maillerin güncel durumudur. accepted yalnız taşıyıcı kabulü;
gelen kutusuna teslim/açılma değildir. Local mod açıkça dışarıya mail gitmediğini gösterir.
Kayıtlar90 gün saklanır; içerik/kod/link yerine sınırlı gönderim metadata'sı gösterilir.
Bu sürüm genel kullanıcı operasyonel mailleri içindir. Yönetici kimlik mailleri ayrı kalır.
Pazarlama izni/abonelikten çıkış, sağlayıcı webhook teslim/geri sekme takibi ve şablon düzenleme
henüz uygulanmamıştır; panel bunları çalışan özellik olarak sunmaz.

Backend PublicApi AddMailOperations migration'ı önce uygulanmalıdır. İzinler Viewer/AccessManager'a
otomatik verilmez; kök yönetici özel rol üzerinden açıkça atar. Gerçek dış gönderim mevcut
Resend sunucu ayarlarına bağlıdır; otomatik test yalnız yerel private mailbox kullanır.

## Doğrulama

npm ci/audit (0 açık), lint, typecheck,18 birim testi ve production build geçti. İzole gerçek
backend üzerinde mail/admin/tema için7 browser testi geçti; mail sayfası açık/koyu ve390px
mobilde, önizleme/Escape, zamanlama ve iptal ile doğrulandı. Değişen dosyaların formatı geçti.
Tam browser paketindeki mevcut lokasyon kaynak başlığı ve operasyon istek hızı beklentileri
başarısız kaldı; bu görev bu iki alanı değiştirmez. Genel format kontrolü çalışma ağacındaki
mevcut locations.tsx değişikliğinde hata bildiriyor; bu dosya mail commit'ine alınmaz.
