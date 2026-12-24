# Dine v2 geçiş hazırlığı — 25 Ekim 2026

Bu kayıt önceki kabul aşamasıdır. Kullanıcının sonraki açık talebiyle ana panel
domaini geçişi yapıldı; [gerçek geçiş sonucu](primary-domain-cutover.md) güncel
adres, DNS, SSO ve tarayıcı kabulünü kaydeder. Aşağıdaki DNS yapılmadı notu bu
önceki çalışmanın kapsamını anlatır.

Bu çalışma müşteri verisini yeniden almaz, legacy'ye yazmaz ve trafik/DNS geçişi yapmaz.
Mevcut MMOS aktarımı korunur. Önceki durum tablolarındaki web dağıtımı ve kota
istisnası eksikleri aşağıdaki güncel kanıtlarla değerlendirilmelidir.

## Kapanan teknik kontroller

- Dine backend `c63c7e20524f838fc8329511b40aec84a6b2fdee` sunucuda çalışıyor.
  Kota ve kesin özel hostname istisnası bu sürümde uygulanmış durumda.
- Dine web `3c053831ebc1fe28f236f231848fd13cee9d08fa` frontend hostunda healthy.
  [Kalite çalışması](https://github.com/berkayhuz/huzstudio-dine-web/actions/runs/40208613046)
  ve [otomatik dağıtım](https://github.com/berkayhuz/huzstudio-dine-web/actions/runs/40209052686)
  başarılı. Yeni web dağıtımı artık açık kurulum işi değildir.
- Backend'in 74 birim/HTTP testi ve 25 gerçek PostgreSQL entegrasyon testi, sıfır
  atlama ile geçti; locked restore, Release build ve format kontrolü başarılı.
  Yeni sentetik Free tenant senaryosu 13 kategori ve tek kategoride 12 ürünle
  yayın → fiyat düzenleme → otomatik yeniden yayın → yedek → geri yükleme →
  açık aktivasyon → yeniden yayın zincirini doğrular. Fazladan kategori/ürün
  ekleme reddi, Free statüsünün korunması ve yabancı organizasyon reddi de sınanır.
  Müşteri hesabıyla tarayıcı kabulünün yerine geçmez.
- Backend hostunda flagsiz private preflight dört realm için geçti.
- Dış HTTPS kontrollerinde v2 ana sayfa/fiyatlar ve merkezi giriş 200, yetkisiz
  Dine session 401, private `/internal` 404, HTTP→HTTPS 308 ve legacy ana sayfa
  200 döndü. OIDC issuer beklenen `https://api.huzstudio.com/` ile eşleşti;
  TLS doğrulaması kapatılmadı, yönlendirmeler otomatik takip edilmedi.
- Safari'de v2 Giriş yap bağlantısı merkezi `auth.huzstudio.com/signin` sayfasına
  ulaştı; Turnstile kendiliğinden başarılı durum gösterdi. Parola girilmedi;
  MMOS oturum/menü akışı bu adımla doğrulanmış sayılmaz.

## Gerçek veritabanı geri yükleme provası

`ops/hetzner/verify-dine-restore.py`, yeni v2'nin `huz_dine` veritabanından
`pg_dump` ile tutarlı snapshot alır. Kaynağa yalnız okuma yapar. Aynı PostgreSQL
imaj kimliğiyle ağ erişimi ve yayınlanan portu olmayan, kaynakları sınırlanmış
geçici container'a schema/veri/constraint'leri `pg_restore --exit-on-error` ile yükler.
Her tablonun geri yüklenen satır sayısını snapshot COPY içeriğiyle karşılaştırır.

Gerçek sunucu sonucu: **10 tablo / 25 satır**, bütün sayımlar eşleşti. Snapshot
root-only geçici klasörde kaldı; yerel makineye indirilmedi, içerik/log olarak
yazılmadı. Geçici container ve snapshot işlem sonunda kaldırıldı. Prova aracı
için parser sınırları dahil toplam 13 ops testi geçti.

Bu prova sunucu dışı kalıcı yedek değildir. Rol/grant, Public/Platform kimlik verisi,
Data Protection/OIDC anahtarları, R2 nesneleri ve servislerin birlikte kurtarılması
henüz doğrulanmadı. Tam felaket kurtarma kapısı açık kalır.

## Trafik geçişinden önce kalanlar

1. Mevcut MMOS hesabıyla yeni oturumdan organizasyon/menüye gerçek tarayıcı kabulü;
   menü, seçenek, logo, QR ve mobil/masaüstü görünüm kontrolü.
2. Yeni ingress'te MMOS özel hostname/TLS ve eski basılı QR hedefinin kabulü.
   Mevcut legacy domainleri henüz değiştirilmez.
3. Gerçek Polar ödeme → sağlayıcı webhook'u → Pro yetkisi, iptal/yenileme ve
   fatura kabulü. Checkout iframe'inin açılması ödeme zinciri kanıtı değildir.
4. Şifreli sunucu dışı yedek ve anahtar/R2/kimlik/Platform dahil tam geri yükleme;
   geçiş anı için son veri farkı ve geri dönüş planı. Bu görev yeni veri aktarmaz.

Sonuç: v2 web kurulumu, kota uyumluluğunun sentetik entegrasyon kabulü ve ürün
veritabanının gerçek restore provası ilerledi. Legacy'yi kapatma kabulü verilmedi.
