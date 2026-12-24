# ADR-0022: Merkezi operasyon paneli

Durum: Kabul edildi. Tarih: 24 Ekim 2026.

## Bağlam ve karar

Proje sahibi Grafana'da görülen günlük izleme ihtiyaçlarını admin panelinde istemiştir.
Grafana ekranı iframe ile gömülmez. Mevcut Prometheus/Loki/Grafana altyapısı veri kaynağı
olarak kalır; AdminApi sabit, izin kontrollü sorguları çalıştırır. Frontend yalnız kendi BFF'sini kullanır.
Bu karar yeni hosting sağlayıcısı, bildirim kanalı veya üretim topolojisi seçmez.

## Kapsam ve sınırlar

- Servis liveness/readiness kontrolleri yalnız sunucu yapılandırmasındaki üç güvenilen hedefe gider.
  İstekten URL/Host alınmaz; redirect/cookie/Authorization aktarılmaz. Eksik hedef bilinmiyor sayılır.
- Trafik/hata oranları, p50/p95/p99, durum sınıfları ve en yavaş route şablonları sorgulanır.
- Zaman aralıkları 15 dakika/1 saat/6 saat/24 saat; grafik başına yaklaşık120 örnek, en fazla
  10 route ve100 log. Serbest PromQL/LogQL ve keyfi upstream URL kabul edilmez. Log araması
  en fazla100 karakterlik literal metindir; girdi sorgu diline kaçışlanır.
- CPU/bellek uygulama sürecine aittir; fiziksel Hetzner sunucusu olarak sunulmaz. CPU oranı
  atanmış işlemci kapasitesine göre, bellek working set olarak ölçülür.
- Her backend yalnız kendi runtime DB yetkisiyle pg_stat_database ve pg_database_size okur.
  Kullanıcı tabloları, SQL metni, bağlantı dizeleri ve diğer servis DB'leri okunmaz.
- Prometheus kuralları kaynak kontrolünde tutulur ve panel kapalıyken de30 saniyede bir
  değerlendirilir. Readiness, telemetri kesintisi,5xx,gecikme,CPU,bellek ve DB erişimi için
  üç serviste toplam21 kural vardır. Eşik/süre değişimi yapılandırma değişikliğiyle yapılır.
  Bildirim gönderimi, susturma ve kural düzenleme UI'sı bu okuma kapsamının parçası değildir.
- Uyarı geçmişi Prometheus ALERTS örneklerinden gelir; eksiksiz olay arşivi veya teslim garantisi
  değildir. Sıfır/eksik/NaN ayrılır; ölçüm yokluğu sağlıklı sistem diye sunulmaz.
- platform.operations.read izni, PII içermeyen audit ve mevcut BFF/CSRF sınırları korunur.
  Telemetri ölçümü kapalı olduğunda yeni worker/veritabanı sorgusu başlatılmaz.

## Sonuç ve doğrulama

Grafana'nın dashboard editörü, veri kaynağı yöneticisi ve bütün ürün özellikleri yeniden yazılmaz.
Operatörün günlük gözlem ihtiyacı admin ekranlarından karşılanır. Canlı alarm kanalı, fiziksel
sunucu/container izleme ve üretim retention/backup hedefleri sunucu kiralanınca ayrıca seçilir.
Kontroller: bounded sorgular/izin/SSRF, gerçek PostgreSQL düşük yetkili istatistik okuma, Prometheus
kural doğrulama, gerçek collector/API browser testleri, mobil/açık/koyu grafik görünümü.
