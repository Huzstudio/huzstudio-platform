# ADR-0018: R2 ve ortak WebP görsel işleme

Durum: Kabul edildi — proje sahibinin Cloudflare R2/WebP ve cdn.huzstudio.com talebi.

Görsellerin sahibi uygulama alanıdır; normalize etme ve storage erişimi teknik modüldedir.
İlk tüketici public kullanıcı profil fotoğrafıdır. Huzstudio.Platform.Media aynı platform deposunda
kimlikten bağımsız modül olarak başlar. Diğer ürünler geliştirildiğinde aynı sözleşme/paket kullanılır;
bu çalışma ürün endpoint'i veya gereksiz genel upload servisi oluşturmaz.

PNG/JPEG/WebP girdiler decode, boyut/piksel sınırı, orientation düzeltme, yeniden boyutlandırma ve
metadata'sız WebP re-encode işleminden geçer. Orijinal dosya R2'ye ya da PostgreSQL'e yazılmaz.
Avatar profili 8 MiB / 4096x4096 girdiyi en çok 512x512, kalite 80, 256 KiB WebP'ye dönüştürür.
Diğer görsel kategorileri gerektiğinde kendi boyut/kalite profiliyle aynı işlem hattını kullanır.
Animasyon/vektör/aşırı boyut/bozuk dosya reddedilir; uzantı veya kullanıcı Content-Type'ına güvenilmez.
R2 taşıyıcısı da WebP dışındaki payload'ı reddeder. Decode eşzamanlılığı 1, HTTP toplam bütçesi sınırlıdır.

R2 S3 uyumlu AWS SDK ile sabit account endpoint'ine TLS üzerinden erişilir. Bucket ve bucket'a
sınırlandırılmış S3 anahtarları ortam/sır deposundadır. Cloudflare hesap yönetim token'ı kullanılmaz.
Otomatik testler gerçek dış servise veya alıcıya gitmez; private yerel/fake taşıyıcı açık Development
moduyla sınırlıdır. Gerçek R2 testi yalnızca kendi rastgele verification/*.webp nesnesini oluşturur/siler.

Profil sahibi-only yazma/okuma ve ETag korunur. PostgreSQL opak object key, sürüm ve cleanup intent'i
tutar. Yükleme öncesi intent kaydı, başarılı referans değişimi ve gecikmeli eski/başarısız nesne temizliği
vardır. SQL+R2 dağıtık transaction yoktur; production envanter mutabakatı ve bucket backup/lifecycle
ayrıca doğrulanacaktır. Nesne anahtarlarında PII ve kullanıcı kontrollü dosya yolu olmaz.

CDN hedefi https://cdn.huzstudio.com'dur; bu karar DNS/custom domain/public bucket kurmaz.
R2 custom domain bucket'ı kamuya açabileceğinden özel profil görselleri şimdilik kimlik kontrollü
API ve private/no-store nesne metadata'sıyla sunulur. Kamuya açık ürün görselleri ile özel içerikler
CDN Worker/WAF veya ayrı bucket erişim politikasıyla ayrılmadan ortak bucket public yapılmaz.
Tahmin edilmesi zor URL yetki kontrolünün yerine geçmez. CDN public/cache/purge işletimi canlı
altyapı işidir; bugün yalnızca R2 depolama ve WebP işlem hattı doğrulanır.

Dayanak: [Cloudflare .NET/S3](https://developers.cloudflare.com/r2/examples/aws/aws-sdk-net/),
[public bucket güven sınırı](https://developers.cloudflare.com/r2/buckets/public-buckets/),
[SkiaSharp](https://github.com/mono/SkiaSharp).
