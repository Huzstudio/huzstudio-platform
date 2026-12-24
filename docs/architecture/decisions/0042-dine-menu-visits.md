# ADR-0042: Menü ziyaretleri ve kalıcı görüntülenme sayaçları

Durum: ADR-0046 ile geçersiz kılındı. Tarih: 25 Ekim 2026.

İlk karar müşterilerin menü ziyaretlerini admin tablosunda göstermeyi; anonim ziyaretçi,
zaman, IP ve cihaz ayrıntılarını 30 gün, menü başına toplam sayıyı süresiz saklamayı
öngörüyordu. IP toplama kararı ADR-0046 ile kaldırıldı.

Dine verinin tek sahibidir. Tarayıcı görünür menü için aynı origin'e olay gönderir;
Dine web sunucusu ayrı ingestion anahtarıyla gövde ve zamanı imzalar. Tarayıcıya sır
verilmez. Backend yayın/domain/ürün erişimini yeniden doğrular, olay kimliğiyle
tekrarları eler ve ayrıntı ile kalıcı sayacı tek transaction içinde yazar. Başarısız
analitik menünün kullanımını engellemez; sayaç kaydedilen olayları gösterir ve
insan/gerçek kişi sayısı iddiası taşımaz. Bot veya engelleyici etkisi olabilir.

Anonim kod host-only HttpOnly 30 günlük cookie'den üretilir; işletmeler arası
korelasyon için ortak kimlik yayımlanmaz. (İlk kararda IP yalnız operatörün açıkça
yapılandırdığı, güvenilir ingress tarafından yeniden yazılan tek IP başlığından
alınıyordu.) UA ayrıştırılarak cihaz/tarayıcı/OS sınıfları tutulur; ham UA,
URL sorguları, referrer, konum, ad, e-posta veya merkezi oturum kaydedilmez.

Ham kayıtlar 30 günlük sorgu sınırıyla görünür; saatlik, sınırlı batch temizliğiyle
silinir. Menü kimliği ve toplam sayısı ayrı tabloda süresiz kalır; IP/ziyaretçi
kalıcı toplama taşınmaz. Kalıcı toplamlar bu özelliğin açılmasından itibaren başlar.

Admin BFF → AdminApi → imzalı Dine iç API sınırı korunur. Ayrı
`products.dine.visits.read` izni gerekir; yerleşik okuma rollerine verilmez.
Okumalar audit edilir; anonim kod veya arama filtreleri audit/loga kopyalanmaz. Listeler
sınırlı, cursor korumalı ve filtre/aktör bağlamına bağlıdır. Aynı izin kalıcı
menü toplamlarını da okur. PostgreSQL migration açık operatör adımıdır.
