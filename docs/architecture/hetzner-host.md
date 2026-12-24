# Hetzner host işletim kaydı

Karar: [ADR-0034](decisions/0034-hetzner-host-bootstrap.md). Tarih: 24 Ekim 2026.

Bu sayfa ilk host kurulumunun kaydıdır. Sonraki [veri ve HTTPS hazırlığı](hetzner-services.md)
ile PostgreSQL ve nginx eklendi; güncel public portlar TCP 22/80/443'tür.

## Erişim ve sınır

Host `ubuntu-huzstudio-backend`, Ubuntu 26.04.1 LTS, 2 vCPU, yaklaşık 4 GB RAM,
38 GB kök disk. Bu kayıt yalnızca yeni boş backend sunucusuna aittir; legacy
Dine, mevcut production DNS ve uygulama verileri değiştirilmez.

Operatör bağlantısı (anahtar yerel SSH agent'a yüklenmiş olmalı):

```sh
ssh -i ~/.ssh/huzstudio_hetzner_v2 deploy-user@192.0.2.20
sudo docker compose version
```

`deploy-user` parolasız sudo ile tam host yönetim yetkisine sahiptir. Anahtar ve
parolalar sürüm kontrolünde tutulmaz. CI için daha sonra ayrı yetki tasarlanır.
Root SSH ve SSH parola girişi kapalıdır. Anahtar kaybında Hetzner Rescue ile
kurulu diskte `/home/deploy-user/.ssh/authorized_keys` onarılır; yeniden kurulum
gerekmez. Konsoldan root parola sıfırlamak SSH root politikasını değiştirmez.

## Sunucu yapılandırması

- `/etc/ssh/sshd_config.d/00-huzstudio.conf`: yalnız `deploy-user`, açık anahtar,
  root/parola/keyboard-interactive/X11/agent forwarding kapalı, üç auth denemesi.
- `/etc/sudoers.d/deploy-user`: operatör sudo kuralı.
- UFW: IPv4/IPv6 gelen varsayılan deny, giden allow, yalnız TCP 22 açık.
- `/etc/fail2ban/jail.d/huzstudio.local`: journal üzerinden sshd, beş hatalı
  denemede bir saat ban; on dakikalık pencere, UFW eylemi.
- `/etc/apt/apt.conf.d/60huzstudio-security`: günlük otomatik Ubuntu güvenlik
  güncellemeleri, otomatik reboot kapalı. Üçüncü taraf Docker deposu bu otomatik
  güvenlik güncellemelerine dahil değildir; sürümleri bakımda güncellenir.
- `/etc/apt/sources.list.d/docker.sources` ve `/etc/apt/keyrings/docker.asc`:
  Docker resmi stable apt kaynağı ve scoped imza anahtarı.
- `/etc/docker/daemon.json`: `local` log driver, 10 MB × 3 dosya/container,
  `no-new-privileges`, `live-restore`; uzak TCP Docker API açılmaz.
- `/usr/local/sbin/huzstudio-docker-firewall`: DOCKER-USER üzerinde dış ağ
  arayüzünden NEW bağlantıları düşürür; mevcut bağlantı yanıtları korunur.
- `/etc/systemd/system/docker.service.d/20-huzstudio-firewall.conf`:
  Docker her başladığında firewall scripti çalışır. IPv6 Docker zinciri varsa
  aynı kural uygulanır; yeni IPv6 Docker ağı etkinleştirilirse kural tekrar
  çalıştırılır ve dış erişim yeniden sınanır.

UFW reload sonrasında Docker zincirlerini ve dış erişim testini tekrar doğrulayın.
Container portları UFW'yi aşabildiğinden yalnız UFW durumuna güvenilmez.
HTTP/HTTPS henüz açılmaz. Sonraki ingress aşaması yalnız gerekli portlara
kontrollü istisna eklemeli; API/DB portları internete yayınlanmamalıdır.

## Bakım kontrolleri

```sh
sudo sshd -t
sudo ufw status verbose
sudo fail2ban-client status sshd
sudo iptables -S DOCKER-USER
sudo systemctl status docker fail2ban --no-pager
sudo docker info --format '{{.LoggingDriver}}'
sudo apt-get update
sudo apt-get upgrade
test ! -e /var/run/reboot-required || cat /var/run/reboot-required
```

Reboot gerektiğinde planlı bakım yapılır ve yeni SSH oturumu, Docker/firewall
kuralları ve uygulama sağlık kontrolleri tekrar doğrulanır.

## Doğrulama

24 Ekim 2026 tarihinde gerçek sunucuda doğrulandı:

- Sistem paketleri ve çekirdek güncellendi; reboot sonrası `7.0.0-38-generic`.
  Ubuntu'nun phased rollout nedeniyle ertelediği 15 paket zorla yükseltilmedi.
- Yeni `deploy-user` SSH bağlantısı ve `sudo -n` başarılı; root ve anahtarsız
  bağlantı reddedildi. Etkin sshd ayarları root/parola girişinin kapalı olduğunu gösterdi.
- UFW IPv4/IPv6 yalnız TCP 22 açık; Fail2ban sshd jail aktif.
- Docker Engine 29.9.2, Compose 5.6.1, Buildx 0.38.1; `hello-world` başarılı.
- Compose ile geçici nginx container'ı çalıştı; loopback HTTP 200. Dışarı
  yayınlanan TCP 18081 isteği timeout verdi; DOCKER-USER DROP sayacı arttı.
- Gerçek reboot sonrası SSH/sudo, Docker/containerd, UFW, Fail2ban ve Docker
  firewall kuralı aktif. Container otomatik başladı, yeniden HTTP 200 verdi;
  dış port tekrar engellendi. Test container'ı ve ağı ardından kaldırıldı.
- `unattended-upgrade --dry-run` başarılı, günlük timer'lar etkin; otomatik
  reboot kapalı. Reboot sonrasında başarısız systemd unit veya reboot gereksinimi yok.

Geçici testteki Compose manifesti `/tmp` altındaydı; reboot bunu temizlediği
için kaldırma öncesi tekrar kopyalandı. Uygulama dağıtım dosyaları ileride kalıcı
bir konumda tutulmalıdır. Uygulamalar, PostgreSQL, TLS/DNS, CI/CD,
yedekleme/geri yükleme ve production yük testi bu aşamanın kapsamı değildir.
