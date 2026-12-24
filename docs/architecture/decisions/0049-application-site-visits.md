# ADR-0049: Auth, Account ve Dine uygulama ziyaretleri

Durum: Kabul edildi. Tarih: 29 Ekim 2026. Dayanak: kullanıcının bu üç siteye girenlerin
IP adresleri dahil kaydedilmesi ve merkezi admin panelinde gösterilmesi talebi.

Bu kayıtlar yönetim amaçlı uygulama ziyaretleridir; AdminApi kendi veritabanında
sahiplenir. Müşteri menü analitiği ayrı kalır ve ADR-0046 geçerlidir. Yalnız
`auth.huzstudio.com`, `account.huzstudio.com`, `dine.huzstudio.com` kesin host'ları
kapsamdadır. Admin, müşteri menüsü ve preview host'ları dahil değildir.

- Sunucu tarafı Next.js proxy adaptörleri HTML GET ve gerçek RSC gezinme isteklerini
  kaydeder; API, static dosya, OIDC callback, prefetch ve health probe kaydedilmez.
- IP yalnız Nginx'in `$remote_addr` ile yeniden yazdığı `X-Real-IP` başlığından alınır.
  Uygulama portları dışarıya kapalı kalır. `SITE_VISITS_TRUST_PROXY=1` açık işletim
  önkoşuludur; forwarded zinciri veya tarayıcının bildirdiği kullanıcı kimliği kullanılmaz.
- Her uygulamanın ayrı en az 32 byte anahtarı, HTTPS HMAC-SHA256 imzası, 60 saniyelik
  zaman penceresi ve UUID tekrar engeli vardır. Bu anahtar yönetim yetkisi vermez.
- IP, site, UTC zamanı, ilk sayfa grubu ve sınıflandırılmış tarayıcı/cihaz saklanır.
  Query, fragment, form içeriği, parola, cookie, token, tam user-agent veya hesap kimliği
  saklanmaz. IP kişi kimliği veya tekil ziyaretçi kanıtı değildir.
- Ziyaretler 30 gün görünürdür; dakikalık retention worker eski satırları en fazla
  5000 satırlık partilerle siler. Yedekler kendi mevcut saklama politikasına tabidir.
- `platform.site-visits.read` ayrı hassas izindir; yerleşik normal rollere otomatik
  verilmez. Root mevcut tüm-izin kuralıyla erişir. Her liste okuması IP içermeyen
  `site_visits_read` audit olayı üretir. BFF yalnız GET listeyi açar, ingest'i açmaz.
- Liste 25 satırlı, filtreye ve aktöre bağlı 15 dakikalık imzalı cursor ile sayfalanır;
  site ve IP tam eşleşme filtreleri desteklenir. Yanıtlar `no-store` olur.
- Analitik aktarımı 1.5 saniye sınırıyla arka plandadır; arıza oturum açmayı/gezinmeyi
  durdurmaz. Bu en iyi çaba kaydıdır; eksiksiz trafik veya başarılı giriş denetimi değildir.

Kurulum: AdminApi migration'ı, ayrı runtime anahtarları ve normal API/frontend yayını.
Kodun bulunması canlı veri toplandığını kanıtlamaz. IP toplama kapsamı ve saklama
süresi ilgili uygulama gizlilik metinlerinde işletim sahibi tarafından açıklanır.

## 29 Ekim 2026: IP ülke tahmini

Kullanıcının ülke bilgisini görme talebiyle ziyaret olayına isteğe bağlı
`countryCode` eklenir. Kaynak ADR-0048'in yerel Nginx eşlemesidir; kesin uygulama
host'larında üzerine yazılan `CF-IPCountry` başlığı, aynı IP güven sınırı ve HMAC
gövdesiyle taşınır. Üçüncü tarafa IP gönderilmez, yeni veri kaynağı eklenmez.
Admin Türkçe ülke adı ve iki harfli kod gösterir. Boş/geçersiz/XX/ZZ değerler ve
tarihsel kayıtlar `null`/“Bilinmiyor” olur; geçmişe ülke backfill'i yapılmaz.
IP tahmini VPN/proxy çıkış ülkesini yansıtabilir; kimlik veya kesin konum değildir.
Aynı 30 gün saklama, ayrı okuma izni ve audit sınırı geçerlidir.
