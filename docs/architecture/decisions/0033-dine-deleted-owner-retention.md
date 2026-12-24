# ADR-0033: Silinen hesapların Dine işletmelerine etkisi

Durum: Kabul edildi. Tarih: 24 Ekim 2026.

Kullanıcı production hazırlığında hesap silme politikasını açıkça onayladı:
başka sahibi olan işletme çalışmaya devam eder; tek sahibi silinen işletmenin yayını
kapanır ve işletme verileri 30 günlük kurtarma süresinden sonra temizlenir.
Bu karar mevcut legacy veya production müşterilerinde işlem yapılması yetkisi değildir.

## Sorumluluk ve akış

ADR-0030'daki 14 günlük kimlik silme bekleme süresi değişmez. Bu sürede başarılı giriş
silme talebini iptal eder. Yeni 30 günlük ürün süresi, kimlik kalıcı silme olayı ve
Platform'ın tek sahipli işletme kararıyla başlar; hesap silme talebi anında başlamaz.

- Public Identity kalıcı silme ile birlikte dayanıklı, tekrar teslim edilebilir olay
  üretir. Silinen kişinin subject'i dışında profil/credential ürüne aktarılmaz.
- Platform organizasyon/üyelik sahibidir. Güncel sahipleri transaction içinde kontrol
  eder. Başka etkin sahip varsa yalnız silinen üyeliği kaldırır; işletmenin Dine
  yayınını kapatmaz. Üye/yönetici, sahip yerine sayılmaz.
- Başka sahip yoksa Platform Dine erişimini/yayını kapatacak dayanıklı durum üretir;
  Dine bunu idempotent tüketir. Servis kesintisi olayın kaybolmasına veya yayının
  açık varsayılmasına yol açmaz; mevcut public eligibility denetimi kapalıdır.
- Dine kendi işletme, menü, yayın, domain ve medya sahipliği verisini yönetir.
  Önce 30 gün kurtarılabilir duruma alır, sonra sınırlı batch ile temizler.
  Medya silme niyeti veri transaction'ıyla dayanıklı kaydedilir; sağlayıcı kesintisi
  nesneyi kayıp niyetle bırakmaz ve tekrar deneme başka işletmenin nesnesini silmez.
- Kurtarma eski silinmiş kimliği geri getirmez. Yetkili operatörün yeni/geçerli sahibe
  atama ve Platform üzerinden kurtarma işlemiyle olur. Yetkisiz self-servis sahiplenme
  veya sadece eski e-posta adresiyle geri alma yoktur. 30 gün dolduktan sonra geri
  yükleme normal ürün akışı olarak vaat edilmez.
- Tahsilat/fatura ve saklanması gereken ticari kayıtlar işletme temizliğinden ayrı
  tutulur. Bu karar bunlar için bir hukuki süre belirlemez; ayrı retention kararı
  verilmeden otomatik ödeme kaydı imhası yapılmaz. Kalan ticari veriye erişim
  sıradan/public menü kanallarından sağlanmaz.

## Kabul

Paylaşılan sahiplik, tek sahip, sonradan sahip değişimi, tekrarlı olay, servis kesintisi,
30 günlük sınır, kurtarma, purge tekrar denemesi ve organizasyon izolasyonu sentetik
veriyle doğrulanır. Doğrulama gerçek müşteri kaydı veya gerçek dış sağlayıcı silmesi
kullanmaz. İşletim durumu ve henüz doğrulanmamış sağlayıcı davranışı açıkça raporlanır.
