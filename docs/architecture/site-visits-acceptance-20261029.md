# Uygulama ziyaretleri kabul kaydı — 29 Ekim 2026

Kapsam: [ADR-0049](decisions/0049-application-site-visits.md). Auth, Account ve
ana Dine sitesinin IP içeren ziyaret kaydı; admin `/site-visits` görünümü.
Müşteri menülerinde ADR-0046 IP toplamama kararı devam eder.

## Doğrulama

- Locked restore/audit, Release build, C# format ve pending-model kontrolü geçti.
- 51 kimlik birim testi, 7 host testi ve 66 gerçek PostgreSQL entegrasyon testi geçti.
  İmza/gövde/zaman bağlama, yanlış anahtar, tekrar, ayrı izin, audit, IP normalizasyonu,
  30 gün görünürlük, sayfalama ve filtreye bağlı cursor testleri dahildir.
- Backend loopback/trace/feed/secret kontrolleri ve Docker non-root/read-only,
  loopback sağlık ve düzgün kapanış smoke'u geçti.
- Dört frontend'de lint, tür, birim test, format ve production build kontrolleri geçti;
  üretim bağımlılık audit'i açık bulmadı. Dine tasarım sistemi kontrolü geçti.
- Yerel Admin/Account Turbopack önbellekleri beklediği için bu iki uygulama temiz
  geçici kaynak kopyalarında `npm ci`, production build ve typecheck ile doğrulandı.
  Yalnız yinelenmiş, üretilmiş tip dosyaları geçici yedeğe taşındı; kullanıcı kaynakları korundu.
- Gerçek geçici backend ile Playwright: imzalı kayıt, giriş, admin menüsü, site/IP
  filtreleri, boş/hata durumu, açık/koyu ve mobil görünüm geçti. Üç screenshot
  görüntülenerek kontrol edildi. Test yalnız sentetik hesap/IP kullandı; gerçek mail yoktur.
- Operatör yapılandırma/dağıtım testlerinin 23'ü geçti. Site anahtarları ayrıdır;
  status okuması uzun deploy kilidini beklemez, yazmalar dolu kilitte hemen reddedilir.

## Canlı yayın

GitHub Actions işleri hesap ödemesi/harcama limiti hatasıyla runner başlamadan durdu
([API CI](https://github.com/berkayhuz/huzstudio-platform/actions/runs/40948958285)).
Yerel kontroller sonrası mevcut SSH sağlık/geri alma yardımcılarıyla manuel yayın yapıldı.
İmajlar `git archive HEAD` kaynaklarından `linux/amd64` olarak oluşturuldu; ilgisiz yerel
çalışma ağacı değişiklikleri dahil edilmedi. Commit ve source OCI etiketleri doğrulandı.

| Servis         | Canlı kaynak commit'i                      |
| -------------- | ------------------------------------------ |
| AdminApi       | `22dc3fa00bf6bf1622b6f16ef4383a3b97fb2bd4` |
| Admin frontend | `00abe0f5f5df1e3d6808e5d03249cb747a3756a3` |
| Auth           | `7e389f82e60615fa948e7733a77a2955c1e5113c` |
| Account        | `e611b13463f5801ed1db7e9ab6535e2790af53b6` |
| Dine web       | `61c62a9eef7d2748d7be624aaa1568aa303cf192` |

AdminApi için ayrı owner migrator ile `AddSiteVisits` uygulandı; runtime'a owner
credential verilmedi. Her site için ayrı root-only runtime HMAC anahtarı kuruldu,
Nginx IP üzerine yazma ve yalnız loopback uygulama portları doğrulandı.
AdminApi HTTPS readiness ve dört frontend container health kontrolleri geçti.

Canlı HTML istekleri: Auth `/signin` 200, Account `/profile` 307 (oturum gerektirir),
Dine `/` 200. Admin `/site-visits` anonim isteği 307 ile girişe yönlendirir;
API listesi anonim kullanıcıya ve ingest imzasız isteğe 401 döner.
Üç site için gerçek ziyaret satırları veritabanında aggregate sorguyla doğrulandı;
IP değerleri terminal çıktısına alınmadı. Gönderilen sahte `X-Real-IP` ve
`X-Forwarded-For` değerlerinin kayda geçmediği doğrulandı.

Canlı yetkili operatör tarayıcısı kullanılmadı; yetkili ekranın uçtan uca kanıtı
geçici gerçek backend/browser testidir. IP ziyaretleri hesap kimliği veya başarılı
giriş kanıtı değildir; 1.5 saniyelik en iyi çaba aktarımında kayıt kaybı mümkündür.

## Ülke eklentisi — 29 Ekim 2026

ADR-0048'in mevcut yerel Nginx eşlemesi, imzalı ziyaret olayındaki isteğe bağlı
`countryCode` alanına bağlandı. `AddSiteVisitCountry` yalnız nullable iki harfli
sütun ekler; tarihsel satırlar bilinmiyor kalır. Yeni anahtar veya veri kaynağı yoktur.
Admin ülkeyi Türkçe adı ve koduyla gösterir; VPN/proxy tahmin sınırı ekranda belirtilir.

- 52 kimlik birim testi ve 7 host testi geçti. Ülke normalizasyonu, eksik/bozuk/XX/ZZ
  değerler ve Unicode harf genişlemesini kabul etmeme testleri eklendi.
- Docker bağlantısının kesildiği ilk tam testten sonra ortam yeniden başlatıldı;
  tekrar çalıştırmada 67 PostgreSQL entegrasyon testi geçti. Yeni ülke alanının
  gerçek imzalı ingest → veritabanı → yetkili liste akışı doğrulandı.
- Admin 34, Auth 31, Account 21 ve Dine 294 test geçti; son ASCII normalizasyon
  düzeltmesi üç adaptörün ilgili testleriyle tekrar doğrulandı. Lint/tür/format,
  production build ve Dine style kontrolleri geçti. Admin/Account build'leri
  önceki temiz geçici kaynak kopyalarında doğrulandı; son imajlar commit kaynaklarından derlendi.
- Güncellenen gerçek backend/browser testi ülke sütunu ve “Türkiye (TR)” hücresini,
  açık/koyu/mobil görünümü doğruladı. Screenshot'lar görüntülenerek kontrol edildi.
- Locked restore, C# format, model/migration uyumu, loopback/feed ve secret kontrolleri geçti.

GitHub CI aynı ödeme/harcama limiti nedeniyle runner başlatamadı
([CI](https://github.com/berkayhuz/huzstudio-platform/actions/runs/40953462457)).
Beş commit imajı mevcut SSH sağlık/rollback yardımcılarıyla yayınlandı;
AdminApi migration'ı ayrı owner env ile rollout'tan önce uygulandı.

| Servis         | Ülke alanını içeren canlı commit           |
| -------------- | ------------------------------------------ |
| AdminApi       | `9e89823eeeebb203658d2fbed8361e59855c8a6a` |
| Admin frontend | `c9e88c4331a6a1cd0f7f6a667bcf43f4772e3e98` |
| Auth           | `3de6ace66be4ab352b2b4e2892b8ddaf81176a89` |
| Account        | `bf31bffe53cf1dc795a2a551b1faa67e3953062c` |
| Dine web       | `7c68c84157e0f0897b01a584e1b40a51583fc3c5` |

Canlı HTML isteklerinden sonra üç sitede de `countryCode=TR` satırları aggregate
SQL ile doğrulandı. Gönderilen sahte `CF-IPCountry: ZZ` ve `X-Real-IP` başlıkları
ülke eşlemesini değiştirmedi; ülke Nginx'in gerçek bağlantı IP'sinden üretildi.
Ziyaretçi IP'leri çıktıya alınmadı. Üç frontend ve admin container health,
AdminApi HTTPS readiness kontrolleri geçti. Aynı 30 gün/izin/audit sınırı korunur.
