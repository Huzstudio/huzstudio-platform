# ADR-0038: Açık yetkili tek hesap Dine veri aktarımı

Durum: Kabul edildi. Tarih: 25 Ekim 2026.

Kullanıcı legacy `mmos` hesabının tüm kullanıcı/işletme/menü verilerini yeni
backende taşımayı açıkça istedi. Önceki boş veriyle başlangıç kararına yalnız
bu hesap için istisnadır; legacy source/DB/Auth/Storage/DNS salt okunur kalır.
Cutover veya legacy verisini silme yetkisi oluşturmaz.

Kaynak tek kullanıcı/owner kapsamıyla tutarlı JSON snapshot olarak okunur;
kişisel veri, hash, obje ve ID eşlemeleri Git dışında 0700/0600 özel alanda kalır.
Kimlik PublicApi'ye, organizasyon/Owner üyeliği/ürün erişimi PlatformApi'ye,
restoran/menü/yayın/medya/yedek Dine DB'ye ayrı operatör aktarımıyla gider.
Uygulama runtime'larına başka servisin DB erişimi verilmez. Eski oturum veya
reset token'ı yeni oturum yetkisi değildir. Çakışma varsa üzerine yazılmaz.

Parola bcrypt hash'i açık bir legacy marker ile yalnız operatör tarafından
ithal edilir. Public Identity hasher doğru parolada Identity rehash ister;
normal kilit/MFA/hesap kontrolleri sürer. Yeni/reset parola politikası değişmez.
Eski kısa parolayı doğrulamak için yalnız login yeni-parola minimumunu uygulamaz.

Restoran/menü/kategori/ürün/seçenek/yayın/yedek ve QR kimlikleri korunur.
Görseller kaynakta değiştirilmeden ayrı yeni Dine bucket'ına kopyalanır; SVG
logo mevcut Dine güvenli normalleştiricisinden geçirilir. Fiyatlar integer minor
unit olarak korunur. Kaynak kimlik/fingerprint ve sayım raporu özel receipt'tedir.

Mevcut custom domain'in yeni sunucuda TLS/ingress doğrulaması yapılmadığı için
hedef domain pending kalır; kaynak domain/aktif legacy sitesi yönlendirilmez.
Legacy custom-domain istisnası ve import/profil metadatası provenance içinde
korunur, sahte ücretli plan verilmez. Bu istisnanın ve bütün ürün davranışlarının
cutover öncesi kabulü ayrı kapıdır. Aktarım başarılı olması görünüm, domain,
ödeme, fatura, plan/kota ve veri geri alma eşitliğinin kabul edildiği anlamına gelmez.
