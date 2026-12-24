# Ortak görsel işleme ve R2

Huzstudio.Platform.Media teknik modülü görseli işler ve Cloudflare R2'ye S3 protokolüyle erişir.
Kimlik/parola/kullanıcı entity'si içermez. İlk tüketici profil fotoğrafıdır; diğer görsel türleri
aynı ImageProcessor ve kendilerine ait ImageProfile ile eklenecek. Diğer ürün endpoint'leri oluşturulmadı.
Modül aynı depodaki projedir; bağımsız ürünler için paket dağıtımı ilk gerçek ikinci tüketicide ele alınacak.

## Güvenli işleme

PNG/JPEG/WebP girdi kabul edilir; dosya uzantısı veya istemci Content-Type'ı kanıt sayılmaz.
SkiaSharp codec ile boyut/format/frame denetimi, tam decode ve yeni yüzeye re-encode yapılır.
SVG/GIF/animasyon, bozuk içerik, aşırı boyut/piksel ve geçersiz base64 reddedilir. Kaynak dosya,
EXIF, orijinal dosya adı veya istemci URL'si R2'ye aktarılmaz; uzak URL indirme yoktur.

Avatar profili: en çok 8 MiB sıkıştırılmış girdi, 4096x4096 / 16.777.216 piksel, en çok 512x512
çıktı, en-boy oranı korunur, WebP kalite 80, en çok 256 KiB çıktı. Görsel büyütülmez.
JPEG orientation etiketi decode sonrasında çizim dönüşümünde uygulanır; metadata çıktıya taşınmaz.
Decode eşzamanlılığı 1'dir; doluysa 429. HTTP photo JSON gövdesi 12 MiB, diğer auth JSON 16 KiB.
Bu sayılar üretim kapasitesi/SLO garantisi değildir; 4096x4096 decode native bellek maliyeti taşır.
Diğer görsel kategorileri farklı çıktı profili kullanabilir; orijinal dosyayı kaydetme yolu açılmaz.

## Depolama ve sahiplik

Dosya R2'dedir; PostgreSQL sadece opak PhotoKey ve cleanup intent'i tutar. Anahtarda e-posta,
kullanıcı adı, telefon veya kullanıcı tarafından seçilmiş dosya adı bulunmaz. Yeni key her yüklemede
sunucu tarafından oluşturulur. Profil yazma/silme yalnızca sahibine açıktır ve If-Match gerektirir.

Yüklemeden önce bir cleanup intent'i kalıcılaştırılır. R2 yazımı tamamlanınca profil referansı ve
intent birlikte güncellenir; önceki nesne silme için işaretlenir. Başarısız/terk edilmiş intent'ler
bir saat sonra sınırlı background batch ile temizlenir. SQL ve R2 arasında dağıtık transaction yoktur;
üretimde bucket envanteriyle mutabakat ve lifecycle/backup ayrıca işletilmelidir. Object key overwrite
edilmez; eski bir CDN URL'sinin kendiliğinden yeni fotoğrafı göstermesi beklenmez.

Şu anda nesne private, no-store cache metadata ile yazılır ve kendi profil fotoğrafı kimlik
kontrollü API'den image/webp olarak okunur. Planlanan CDN origin'i **https://cdn.huzstudio.com**.
R2 custom domain bağlamak bucket'ı kamuya açabilir; bu çalışma bucket'ı public yapmaz, DNS/CDN
kurmaz ve kişisel fotoğrafı anonim bir URL'ye açmaz. Public ürün görselleri ve özel profil görsellerinin
CDN erişim/cache politikası, Cloudflare Worker/WAF veya ayrı bucket ile canlı kurulumda ayrılmalıdır.
CDN'den gizli dosya okunması için yalnızca tahmin edilmesi zor key yeterli güvenlik değildir.

## Yapılandırma

Varsayılan Media__Mode=Disabled: auth/profil metni çalışır, görsel yazma 503 döner.
R2 için yalnızca ortam/sır deposundan:

```text
Media__Mode=R2
R2__AccountId=
R2__Bucket=
R2__AccessKeyId=
R2__SecretAccessKey=
```

Endpoint account ID'den HTTPS *.r2.cloudflarestorage.com olarak üretilir. Kullanıcı endpoint/host
veremez; redirect/cookie kapalı, bağlantı 1 saniye/toplam 3 saniye, otomatik SDK retry kapalıdır.
Yalnızca bucket'a gerekli object read/write yetkili S3 credential verin; hesap düzeyi yönetim token'ı
uygulama tarafından okunmaz. R2 bağımlılığı kesilince fotoğraf endpoint'i 503, mevcut profil metni çalışır.

Bu makinedeki geçici R2 ayarları Git dışında ~/.config/huzstudio/r2.local.env dosyasında 0600
izinle saklanır. Dosya commit edilmez. Gerçek R2 ile yerel deneme:

```sh
set -a
source "$HOME/.config/huzstudio/r2.local.env"
set +a
python3 scripts/verify-identity.py --serve
```

Dikkat: --serve veritabanı geçicidir; gerçek R2 nesneleri kalıcıdır. Bu modda yüklenen gerçek
fotoğraflar için script kapanmadan önce operatör cleanup/mutabakat planı gerekir. Üretim verisi
oluşturmak için bu disposable host'u kullanmayın; tek nesnelik güvenli deneme için verify-r2.py kullanın.

Otomatik test script'i ortamda R2 credential olsa da Media__Mode=Test ve Delivery__Mode=Local
kullanır; gerçek bucket veya alıcıya dokunmaz. Test store yalnızca Development'da etkinleşebilir,
bellekte en çok 100 test nesnesi tutar ve script kapanınca silinir. R2 değildir; kalıcı geliştirme verisi değildir.

Ayrı açık gerçek R2 smoke komutu:

```sh
python3 scripts/verify-r2.py
```

Bu komut yalnızca rastgele verification/*.webp altında kendi sentetik nesnesini oluşturur,
4096x4096 -> 512x512 WebP çıktısını okur, byte eşitliğini ve silinmesini kontrol eder. Mevcut nesnelere
ve DNS'e dokunmaz; CI'da çalıştırılmaz. Ağ/deletion hatasında yalnızca kendi verification nesnesi için
operatör cleanup gerekebilir; SDK error/credential çıktıları bastırılır. Başarılı gerçek R2 testi CDN
ve üretim izin/ölçek garantisi değildir. Sohbette paylaşılan geçici anahtarlar operatör tarafından yenilenmelidir.

Kaynaklar: [Cloudflare .NET/S3](https://developers.cloudflare.com/r2/examples/aws/aws-sdk-net/),
[custom domain ve erişim](https://developers.cloudflare.com/r2/buckets/public-buckets/),
[SkiaSharp](https://github.com/mono/SkiaSharp).
