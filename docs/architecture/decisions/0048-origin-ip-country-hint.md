# ADR-0048: Doğrudan Nginx ingress'inde IP ülke bilgisi

Durum: Kabul edildi. Tarih: 28 Ekim 2026.

ADR-0047 dağıtım kontrolünde Auth, Account ve Dine'ın DNS-only olarak doğrudan
Nginx'e ulaştığı doğrulandı. Cloudflare ülke başlığı bu topolojide bulunmaz.
Kullanıcının IP ülkesi → tarayıcı dili ve manuel sunucu dağıtımı taleplerini
DNS/proxy modunu değiştirmeden tamamlamak için origin ülke eşlemesi gerekir.

Nginx'in yerleşik `geo` modülü, IPtoASN'ın IPv4/IPv6 ülke tablolarından üretilen
CIDR dosyasını yerelde okur. Veri kaynağı [IPtoASN](https://iptoasn.com/), lisans
[PDDL 1.0](https://opendatacommons.org/licenses/pddl/1-0/)'dır. Ülke bir IP tahminidir;
yetki, faturalama, mevzuat veya kesin fiziksel konum girdisi değildir.

- Sunucu yalnız toplu herkese açık tabloları indirir; ziyaretçi IP'si üçüncü tarafa gönderilmez.
- Yerel/private, dokümantasyon ve eşleşmeyen adresler boş ülke üretir; tarayıcı fallback'i korunur.
- Yalnız kesin auth/account/dine hostname'lerinde mevcut uygulama adaptörünün
  `CF-IPCountry` uyumluluk başlığı Nginx tarafından **yeniden yazılır**. Adı Cloudflare
  kökeni garantisi değildir; DNS-only üretimde değer yerel tablodan gelir.
- İstemcinin aynı isimli başlığı korunmaz. Kaynak `$remote_addr`'dır; forwarded başlıklara güven eklenmez.
- Yeni DNS, dış API, ücretli ürün, kullanıcı IP kaydı veya müşteri domain değişikliği yoktur.
- Tablo sürümü SHA-256 ve UTC indirme tarihiyle kaydedilir. Yenileme açık operatör
  komutudur; aylık bakımda ve dağıtım sırasında tekrar hazırlanabilir. Otomatik timer eklenmez.

Hazırlayıcı yalnız doğrulanmış IP aralıkları ve iki harfli ülke kodlarından Nginx
satırları üretir. Dosya değişimi atomiktir; dağıtımda önce `nginx -t`, sonra reload
uygulanır. Önceki tablo ve konfigürasyon geri dönüş için saklanır.
