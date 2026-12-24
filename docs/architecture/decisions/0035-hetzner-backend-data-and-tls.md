# ADR-0035: Hetzner backend veri ve TLS hazırlığı

Durum: Kabul edildi. Tarih: 24 Ekim 2026.

## Bağlam

Kullanıcı dört .NET API için veritabanı, ortam ayarları ve HTTPS hazırlığını istedi;
public API adresini `api.huzstudio.com`, DNS sağlayıcısını Cloudflare olarak seçti.
Host temeli ADR-0034 ile kuruldu. Bu karar uygulama/CI/CD yayını değildir.

## Karar

- Tek PostgreSQL 18 cluster'ında public identity, admin identity, platform ve Dine
  için dört ayrı DB; her biri ayrı owner/migrator ve runtime rolü kullanır.
  PUBLIC CONNECT/schema izinleri kaldırılır; runtime yalnız kendi DB'sinde DML
  ve sequence kullanır, DDL/rol/veritabanı oluşturamaz. Migration açık operatör işidir.
- PostgreSQL yalnız internal Docker ağındadır, host portu yayınlanmaz. SCRAM ve
  TLS zorunludur; istemci `VerifyFull` ile private CA ve DNS adını doğrular.
- Kalıcı veri Docker volume'de, sırlar `/etc/huzstudio`, realm private dosyaları
  `/var/lib/huzstudio/private` altında Git dışında tutulur. Runtime env ayrı
  migration env'den owner parolası almaz. Anahtar üretimi mevcut dosyayı ezmez.
- Public/admin/platform DP koruma anahtarları ve Public OIDC signing/encryption
  anahtarları ayrıdır. API TLS sertifikaları realm başına ayrıdır. CA private key
  yalnız operatörde kalır; runtime sadece kendi PFX'leri ve public CA'yı alır.
- API Kestrel doğrudan HTTPS sunar; yalnız loopback host portları yayınlanır.
  API'ler private DNS üzerinden doğrulanmış HTTPS ile haberleşir. Forwarded
  header güveni açılmaz. Nginx host üzerinde TLS ingress sağlar; `/internal`
  dışarıya kapalı, izinli API/protokol yolları açık, catch-all 404'tür.
- Public edge sertifikası ACME HTTP-01 ile alınır, DNS önce bu sunucuyu göstermelidir.
  Hazırlıkta gerçek sertifika yoksa HTTPS config etkinleştirilmez; self-signed edge
  sertifikası veya doğrulama kapatma ile public HTTPS hazır gösterilmez.
- Resend/R2/Turnstile üretim değerleri kullanıcı tarafından sağlanana kadar açık
  eksik işaretleri kalır; yerel geliştirme sırları otomatik kopyalanmaz. Gerçek
  e-posta/ödeme/nesne yazma testleri bu hazırlığın parçası değildir.

## Alternatifler ve sonuçlar

Dört fiziksel DB container'ı yerine kaynakları sınırlı tek cluster seçildi. DB/rol
izolasyonu fiziksel arıza izolasyonu değildir. Yaklaşık 4 GB RAM için başlangıçta
768 MB DB limiti, 70 bağlantı ve API başına pool 10 kullanılır; yük testi kapasiteyi
belirler. TLS termination sonrası HTTP yerine mevcut uygulama sözleşmesine uygun
uçtan uca HTTPS seçildi. Kubernetes veya yönetilen veritabanı eklenmedi.

Yedekleme/restore, production sır onayı, Dine client/resource provisioning, app
migration ve rollout ayrıca tamamlanmalıdır. Aktif legacy Dine veri/DNS/dağıtımı
bu görevde değiştirilmez.

## Kabul

Compose ve nginx syntax; gerçek PostgreSQL TLS/yanlış hostname/cleartext reddi;
dört runtime için çapraz DB/DDL reddi ve owner default grant kanıtı; private
sertifika zinciri/anahtar ayrımı ve dosya izinleri kontrol edilir. Public DNS ve
ACME yoksa eksik adım işletim kaydında açıkça belirtilir.
