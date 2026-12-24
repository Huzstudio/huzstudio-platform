# ADR-0034: Hetzner sunucu güvenliği ve Docker temeli

Durum: Kabul edildi. Tarih: 24 Ekim 2026.

## Bağlam ve yetki

Kullanıcı boş Hetzner sunucusunda Ubuntu 26.04 kurdu; sunucu güvenliği ve Docker
kurulumunu açıkça istedi. Bu karar yalnızca host temelini kapsar. Uygulama
dağıtımı, veri tabanı, ingress/TLS, DNS ve CI/CD ayrı aşamalardır.

## Karar

- Ubuntu paket güncellemeleri ve günlük otomatik güvenlik güncellemeleri uygulanır;
  otomatik yeniden başlatma kapalıdır. Gerekli ilk yeniden başlatma doğrulanır.
- Yönetim `deploy-user` hesabı ve yerel SSH açık anahtarıyla yapılır. Parolasız sudo
  bu hesabı tam yetkili operatör yapar; CI/CD hesabı olarak kullanılmaz.
- Yeni hesapla ayrı bağlantı ve sudo doğrulanmadan root SSH kapatılmaz.
  SSH parola/keyboard-interactive girişi ve X11/agent forwarding kapatılır.
- UFW IPv4/IPv6 gelen trafiği varsayılan reddeder, yalnız TCP 22 açılır.
  Fail2ban SSH denemelerini systemd journal üzerinden izler.
- Docker Engine, Buildx ve Compose Docker'ın imzalı resmi apt kaynağından kurulur.
  Docker API TCP'ye açılmaz; Docker grubu üyeliği verilmez, sudo kullanılır.
- Docker `local` log sürücüsü dosya boyutu ve adet sınırıyla kullanılır.
  UFW'yi atlayan container portları için DOCKER-USER zincirinde dış arayüzden
  yeni bağlantılar engellenir; kural Docker her başlatıldığında uygulanır.
  Sonraki ingress aşaması gerekli istisnaları açıkça tasarlamalıdır.

## Alternatifler ve sonuçlar

Doğrudan root ile yönetim yerine ayrı operatör hesabı seçildi. Dağıtım kolaylığı
için kontrolsüz Docker port yayını yerine ağ sınırı seçildi. Kubernetes ve bir
hosting paneli bu boş tek sunucuda gerekli değildir. Container güvenliği, sır
yönetimi, yedekleme ve production kabulü bu host kurulumuyla tamamlanmış sayılmaz.

## Kabul kanıtı

Yeni SSH/sudo oturumu, root/parola ret kontrolleri, UFW/Fail2ban durumu, Docker
hello-world, Compose smoke testi, dışarıya yayınlanan test portunun engellenmesi
ve yeniden başlatmadan sonra servis/kural sürekliliği kontrol edilir. Gerçek
sonuçlar [host işletim kaydında](../hetzner-host.md) tutulur. Anahtar ve parolalar
depoya yazılmaz.

## Kaynaklar

- [Docker Ubuntu kurulumu ve firewall sınırı](https://docs.docker.com/engine/install/ubuntu/)
- [Ubuntu güvenlik güncellemeleri](https://documentation.ubuntu.com/security/security-updates/)
