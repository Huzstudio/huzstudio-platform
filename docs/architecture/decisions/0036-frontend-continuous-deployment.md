# ADR-0036: Frontend uygulamalarının otomatik dağıtımı

Durum: Kabul edildi. Tarih: 25 Ekim 2026.

## Bağlam ve yetki

Kullanıcı uygulama depolarına commit/push yapıldığında sunucuların otomatik
güncellenmesini istedi ve `ssh huz-backend` / `ssh huz-frontend` erişimini verdi.
ADR-0035 kapsamında Platform ve Dine backend CI/CD zaten çalışır. Frontend
sunucusunda çalışan Admin, Account ve Auth imajları elle sabitlenmişti.

## Karar

Üç frontend'in kendi GitHub Actions CI akışına, yalnız `main` push veya `main`
üzerinden elle başlatmada ve `verify` başarılıysa çalışan deploy job eklenir.
`HETZNER_DEPLOY_ENABLED=true` etkinleştirme anahtarıdır. Linux amd64 imajı
kaynak commit SHA'sı ve repo etiketiyle üretilir, sıkıştırılıp SSH üzerinden
frontend hostuna gönderilir. PR kodu dağıtılmaz. Backend'in mevcut akışı korunur.

Frontend'de ayrı `huzci` hesabının uygulama başına ayrı SSH anahtarı vardır.
`authorized_keys` forced command ve `restrict` ile uygulama adı sabitlenir.
Hesap genel shell, Docker grubu veya genel sudo erişimi almaz. Root sahipli
helper yalnız izinli servis ve 40 haneli commit kabul eder; imajın kaynak repo
ve revision etiketlerini kontrol eder. GitHub host anahtarı, operatörün mevcut
SSH bağlantısından doğrulanan sunucu anahtarıyla pinlenir.

Runtime env dosyaları sunucuda kalır. Root-only `images.env` üç imajın sürümünü
tutar; tek host kilidi eşzamanlı release dosyası güncellemelerini önler.
Compose yalnız ilgili uygulamayı yeniler; container health başarısızsa veya
rollout kesilirse önceki imaj yeniden başlatılır. CI aktif dağıtımı yeni push
geldiğinde iptal etmez. İmajlar otomatik silinmez, önceki sürüm geri dönüş için kalır.

## Alternatifler ve sınırlar

Ayrı webhook servisi veya sunucuda periyodik Git pull yerine mevcut backend
CI/CD'nin imaj aktarımı yaklaşımı izlenir. Uygulama kaynakları sunucuya klonlanmaz;
GitHub runner sunucu sırlarını okumaz. Yeni registry veya sunucuda build gerekmez.

Tek instance Compose yenilemesi kısa kesinti yaratabilir; sıfır kesintili rollout
vaadi yoktur. Veritabanı migration/yedekleme bu değişikliğin parçası değildir.
Legacy Dine ve yalnız yerel çalışma izni olan yeni Dine web dağıtıma eklenmez.
Yeni Dine backend'in mevcut CI/CD'si korunur. Gelecek servisler kendi açık
host/runtime sözleşmesiyle ayrıca eklenir.

## Doğrulama

Helper testleri yanlış servis/komut/revision ve kaynak repo reddini, boş arşiv
reddini, başarılı rollout'u ve health hatasında önceki sürüme dönüşü sahte Docker
ile sınar. Gerçek kabul, üç deponun push CI çalışmasının başarılı deploy job'u ve
sunucudaki image SHA/container health kontrolüdür.
