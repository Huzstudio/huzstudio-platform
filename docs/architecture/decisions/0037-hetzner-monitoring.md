# ADR-0037: Hetzner operasyon izleme altyapısı

Durum: Kabul edildi. Tarih: 25 Ekim 2026.

Kullanıcı Operasyon ekranının canlı servis sağlığı, trafik, log, CPU, bellek,
veritabanı ve uyarı verileriyle çalışmasını istedi. ADR-0022 sorgu/mahremiyet
sözleşmesi korunur. Geliştirme için ayrılmış all-in-one LGTM imajı kullanılmaz.

Backend hostunda ayrı Grafana, Prometheus, Loki ve OpenTelemetry Collector
container'ları kurulur. Sürümler ve imaj digest'leri sabitlenir. API'ler özel CA
ile doğrulanan TLS OTLP alıcısına gönderir. AdminApi Grafana'ya TLS ve yalnız
Viewer service-account token'ıyla bağlanır; üç sağlık hedefi özel HTTPS API
isimlerine sabitlenir. Telemetri/veri portları internete açılmaz. Grafana yalnız
loopback operatör portu ve Docker servis ağı üzerinden erişilir. Prometheus ve
Loki ayrı internal ağdadır. Sırlar Git dışında root korumalı dosyalarda tutulur.

4 GB host için bellek üst sınırları Grafana 384 MB, Prometheus 512 MB, Loki
384 MB, Collector 128 MB'dir. Prometheus 7 gün/2 GB, Loki 72 saat retention
kullanır. Kalıcı volume'ler container yenilemelerinde korunur. İşletim verisi
kritik uygulama verisinin/yedeklerinin yerine geçmez; ayrı host ve yüksek
erişilebilirlik bu tek sunuculu ilk kurulumun kapsamı değildir. Disk ve bellek
kullanımı kabul sırasında ölçülür. İmaj veya veri otomatik silinmez.

Request telemetry mevcut sabit route/method/status alanlarıyla sınırlıdır;
istek gövdesi, gerçek URL/query, cookie, kullanıcı kimliği veya SQL ihraç
edilmez. DB ölçümleri API'nin kendi düşük yetkili runtime bağlantısıyla alınır.
Panel mevcut AdminApi izin/BFF sınırında kalır; Grafana token'ı tarayıcıya verilmez.
21 mevcut Prometheus kuralı değerlendirilir; e-posta/SMS/Slack bildirimleri eklenmez.
Uyarı geçmişi yalnız gerçek firing örneklerinden oluşur, başlangıçta boş olabilir.

Kabul: config/rule kontrolleri, gerçek üç HTTPS sağlık hedefi, her servisten
Prometheus process/DB/HTTP serileri ve Loki kayıtları, Viewer ile sabit Grafana
sorguları, uyarı kuralları ve erişim reddi, restart sonrası veri devamlılığı.
Sentetik ölçümler canlı başarı kanıtı olarak kullanılmaz. Yeni Dine veya legacy
üretim uygulaması bu iş kapsamında değiştirilmez.
