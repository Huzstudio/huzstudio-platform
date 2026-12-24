# Legacy Dine ve Vercel kaldırma hazırlığı

25 Ekim 2026 kullanıcı Vercel ve legacy Dine'ı kaldırmayı açıkça istedi. Bu yetki
kapatma hazırlığı ve ilgili kaynakların emekliye ayrılmasını kapsar; diğer Vercel
projeleri, müşteri veritabanları, R2 bucket'ları veya GitHub hesabı silinmez.

## Doğrulanan durum

- Yeni `https://mmos.coffee/` HTTPS 200 döndürüyor.
- Yeni ingress'teki `/api/polar/webhook` eski Vercel deployment'ına bağlı; GET 405
  gerçek upstream'e erişimi doğruluyor. Bu bağımlılık kaldırılmadan proje silinemez.
  Yeni API webhook'una kör yönlendirme yapılmaz: legacy ve yeni provider secret,
  customer/subscription kimlikleri ayrı olabilir.
- Cloudflare'da Vercel hedefli kayıtlar: `*.huzstudio.com` CNAME ve
  `_acme-challenge.huzstudio.com` için iki NS (ns1/ns2.vercel-dns.com).
  Yeni kesin domain kayıtları bunlardan bağımsız; wildcard'ın kalan domain
  tüketicileri Vercel envanteriyle eşleştirilmeden bu kayıtlar silinmedi.
- Vercel hesabı/proje bağlantısı henüz mevcut değil; uygun entegrasyon bulundu ve
  bağlantı önerildi. Proje/domain/deployment envanteri bu erişimi bekliyor.
- Legacy deposunda bir değiştirilmiş ve iki untracked kaynak dosyası vardı.
  `.assets/legacy-retirement-20261025/` altında 0700 klasör/0600 dosyalarla tam
  Git history bundle, HEAD'e göre binary working-tree patch ve iki untracked
  kaynak kopyası alındı. `git bundle verify` geçti. Orijinal checkout değişmedi.
  Bu kaynak yedeği canlı Supabase/R2 veya ödeme sağlayıcı verisi yedeği değildir.

## Kapatma sırası

1. Vercel'de kesin Dine projesini ve bağlı domainleri envanterle; diğer projeleri koru.
2. Eski Polar abonelikleri ve webhook teslimatlarının gerekliliğini sağlayıcıdan
   doğrula. Gerekiyorsa bağımsız uyumluluk servisini hazırla; gerekmiyorsa yalnız
   eski endpoint kaydını devreden çıkar. Yeni aktif aboneliklere dokunma.
3. Eski hostları yeni hedefe taşı veya açıkça kapat; DNS/TLS ve QR davranışını doğrula.
4. Kullanılmayan Vercel DNS kayıtlarını envanter karşılaştırmasıyla kaldır; MX,
   DKIM, Resend, iCloud, yeni A kayıtları ve R2 custom domain'ini koru.
5. Doğrulanmış geri dönüş/yedekten sonra yalnız eski Dine deployment/projesini
   kapat. Kalan eski credential, cron ve otomatik deploy bağlantılarını iptal et.
6. Yerel legacy checkout'u doğrulanmış özel arşive taşı; GitHub deposunu önce
   arşivle. Kalıcı GitHub/veritabanı/bucket silme bu hazırlığın sonucu değildir.

Bu kayıt bir tamamlanma beyanı değildir: Vercel projesi, wildcard kayıtları,
legacy webhook, kaynak checkout ve müşteri verileri henüz silinmedi.

## Gerçek kapatma sonucu

Vercel bağlantısı aynı görevde açıldı; kesin `huzstudio-dine` projesi
`prj_j28rXhKW2iHhZxJLmfaj1X9kDTC0` bulundu. Kullanıcı eski aktif abonelik olmadığını
ve eski webhook'un kapatılabileceğini açıkça doğruladı. Eski webhook proxy'si
kaldırıldı, endpoint 410 döndürüyor. Yeni Polar endpoint'i değiştirilmedi.

Vercel proje pause işlemi başarılı; eski upstream'e doğrudan TLS doğrulamalı
istek 503 dönerek kapatıldığını doğruladı. Proje/deployment kalıcı silinmedi;
Vercel'de durdurulmuş kayıt olarak kalıyor. GitHub `berkayhuz/huzstudio-dine`
`isArchived=true` doğrulandı. Yerel checkout özel arşive taşındı; aktif `src/`
altında legacy uygulama kalmadı. Uncommitted kaynaklar ve tam Git geçmişi korundu.

Cloudflare'daki üç kesin Vercel kaydı private receipt alındıktan sonra kaldırıldı.
Önce/sonra ID seti karşılaştırması diğer bütün DNS kayıtlarının korunduğunu
kanıtladı. www MMOS sertifikası kök+www kapsamıyla genişletildi; yeni ingress
`www.mmos.coffee` üzerinden köke 308 dönüyor. Ana Dine ve MMOS 200, eski webhook
410, www 308, TLS doğrulaması ve Nginx syntax/reload başarılı; 13 ops testi geçti.

Supabase, eski R2 bucket/CDN, GitHub repo geçmişi ve müşteri verileri silinmedi.
Kalıcı Vercel proje silme ve eski provider credential/webhook kaydının sağlayıcıda
silinmesi bu sonuçta tamamlanmış sayılmaz; çalışan legacy uygulama durduruldu.

22:41–22:42 TRT olay notu: Kullanıcı eski Vercel edge'inde DEPLOYMENT_PAUSED
503 görüntüsü bildirdi. Acil süreklilik için proje kısa süre unpause edildi ve
MMOS hostuna özel geçici yeni-menu redirect kuralı oluşturulup promote edildi
(route 027ef73e-871d-4553-85c3-d224a2870c94, version
2ed34464-c7d4-47d9-8e38-040dbf87bca7). Kullanıcı hemen ardından sorunun çözüldüğünü
ve Vercel'in açılmamasını istedi. Proje tekrar pause edildi. Son doğrulama:
public mmos.coffee 200; eski Vercel IP'sine zorlanmış HTTPS 503. DNS ve yeni
sunucu değiştirilmedi. Redirect kuralı durdurulmuş projede kalır; çalıştığı iddia
edilmez. Kullanıcının yeni talebi olmadan Vercel tekrar açılmaz.
