# ADR-0039: Dine v2'nin ana Dine adresine geçişi

Durum: Kabul edildi. Tarih: 25 Ekim 2026.

Kullanıcının açık talebi: "dine-v2, dine olarak değiştirceğiz. geçişe başlayacağız".
Bu karar ADR-0032'nin panel adresini izole tutma sınırını yalnız
`dine.huzstudio.com` için değiştirir. Yeni müşteri verisi aktarılmaz; legacy kaynak,
veri, bucket, deployment ve diğer müşteri domainleri korunur.

Yeni panelin canonical/app/QR origin'i `https://dine.huzstudio.com` olur. Kesin DNS
kaydı yeni frontend `192.0.2.10` adresine gider; zone wildcard'ı ve
`preview-dine.huzstudio.com` restoran namespace'i değişmez. Eski v2 panel adresi
yeni adrese yönlenir. Host-only oturumlar paylaşılmaz; yeniden giriş gerekir.

Sertifika, Nginx, merkezi OIDC callback, Auth izinleri, runtime ve build adresleri
DNS değişiminden önce hazırlanır. OIDC callback eklenirken mevcut client, PKCE,
scope ve audience korunur. Token/key rotasyonu domain değişikliğinin gereği değildir.

Legacy Polar webhook'u `/api/polar/webhook`, yalnız bu kesin yolda eski Vercel
upstream'ine TLS ve hostname doğrulamasıyla proxy edilir. Yeni Polar webhook'u
`api.huzstudio.com/dine/v1/billing/webhook` olarak kalır; provider secret'ları
birleştirilmez. Bu, eski aboneliklerin callback'inin DNS geçişinde kaybolmasını önler.

DNS öncesi eski kayıt var/yok durumu ve private env/Nginx/image pin'leri root-only
geri dönüş kaydına alınır. Yeni adres TLS/Host çözümlemesiyle doğrudan yeni IP'de
doğrulanır; sonra yalnız kesin `dine` kaydı değiştirilir/oluşturulur. DNS geri dönüşü
önceki kesin kaydı geri yükler veya önce kesin kayıt yoksa yalnız yeni kaydı kaldırır;
wildcard'a dokunmaz. Veri/volume/key silme geri dönüş yöntemi değildir.

Bu adres geçişi gerçek müşteri tarayıcı, ödeme, özel domain veya tam felaket
kurtarma kabulünün tamamlandığı iddiası değildir; kalan kapılar ayrı izlenir.
