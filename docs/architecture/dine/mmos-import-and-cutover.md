# Tek hesap aktarımı ve legacy geçiş kapıları

25 Ekim 2026. [ADR-0038](../decisions/0038-scoped-legacy-dine-import.md), önceki
boş veri başlangıcına kullanıcının açıkça istediği tek hesap istisnasını tanımlar.
Bu belge yeni Dine'ın legacy yerine alınmasına onay vermez.

Güncel geçiş hazırlığı ve önceki açıkları daraltan gerçek doğrulamalar
[25 Ekim kabul kaydındadır](cutover-acceptance-20261025.md). Web dağıtımı tamamlandı;
kota/hostname istisnası backend'de uygulandı, kota üstü Free menünün yayın/restore
zinciri sentetik PostgreSQL testinde geçti. Aşağıdaki ilk aktarım tablosu tarihsel
durumdur; müşteri tarayıcı/domain/ödeme ve tam kurtarma kapıları açık kalır.

## Aktarım kapsamı

MMO’S hesabı için kaynak yalnız okunur; legacy uygulama, Supabase Auth/Storage,
Vercel ve mevcut DNS değişmez. Kullanıcı kimliği/e-posta doğrulama durumu ve eski
parola hash'i Public Identity'ye; Owner üyeliği ve Dine erişimi Platform'a; işletme,
menüler ve geçmiş Dine'a ayrı operatör işlemleriyle aktarılır. Aktif kaynak hesapta
MFA yoktur. Kaynakta kişisel ad/soyad bulunmadığı için işletme adı kişisel ad diye
uydurulmaz. Kaynak oturum/reset token'ları taşınmaz; kullanıcı yeniden giriş yapar.

Beklenen sayımlar: 1 işletme, 1 menü, 13 kategori, 120 ürün, 57 seçenek grubu,
228 seçenek, 9 menü sürümü, 1 yayın, 3 yedek, 1 operasyon kaydı, 1 logo.
Kimlikler, sabit QR kimliği, sıralar, tam sayı fiyatlar, seçenekler, görünürlük/stok,
menü deneyimi, işletme bilgileri ve snapshot/yedek içeriği korunur. Tek SVG logo,
mevcut Dine güvenli rasterizer'ıyla WebP'ye dönüştürülür; yalnız yeni izole bucket'a
kopyalanır. Eski asset referansları güncel ve tarihsel belgelerde yeni anahtara çevrilir.

Kaynak/payload/receipt kişisel veri içerir ve Git dışında özel erişimle tutulur.
Operatör araçları ve tekrar doğrulama yöntemi [buradadır](../../../ops/migrations/dine/README.md).
Bu veri kopyası legacy'deki sonraki değişiklikleri otomatik senkronize etmez.

## Aktarım sonucu

25 Ekim 2026 sunucu aktarımı tamamlandı. Yukarıdaki sayımların tamamı üç hedef
veritabanında exact JSON-record set karşılaştırmasıyla doğrulandı. Logo yeni izole
bucket'tan geri okunup SHA-256 ile doğrulandı. Kimlik importundan önce bcrypt uyumlu
Public API `bd36520` sürümü sunucuda readiness kontrolünden geçti; Platform CI gerçek
PostgreSQL login/rehash testlerini geçti. Auth `e145cca` CI ve dağıtımı başarılıdır.
Müşterinin gerçek parolası bilinmediği için müşteri hesabıyla tarayıcı girişi denenmedi.
Tekrar çalıştırma aynı payload ile yeni kayıt üretmez; veriler uygulamada değiştikten
sonra eski payload ile doğrulama doğal olarak fark bildirir, üzerine yazılmaz.

Sunucu receipt'i `/var/lib/huzstudio/migrations/mmos-20261025/receipt.json` altında
root erişimlidir; yerel özel kopya `.assets/migrations/mmos-20261025/` dizinindedir.
Kaynak ve hedef domain yönlendirmelerinde değişiklik yapılmadı.

## Doğrudan değiştirmeden önce kalan kapılar

| Kapı                           | Mevcut durum / yapılması gereken                                                                                                                                                                                                                                                                              |
| ------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Hesap ve yetki                 | Merkezî auth/SSO ve ayrı Dine erişimi uygulanmış durumda. İçe aktarılan gerçek hesapla yeni web üzerinden oturum→organizasyon→menü akışı müşteri parolası olmadan doğrulanmış sayılamaz. Synthetic bcrypt→Identity rehash testi ayrı kanıttır.                                                                |
| Legacy özel alan adı istisnası | Kaynak hesap Free ve kesin hostname istisnasına sahip. Yeni backend özel alan adında ücretli plan istiyor. İstisna yalnız provenance olarak korunur; sunucu yönetimli kesin hostname yetkisi ve negatif izolasyon testleri uygulanmadan eşitlik yoktur. Sahte ücretli abonelik verilmez.                      |
| Kota ve mevcut veriler         | Hesapta Free sınırının üzerinde mevcut kategori/ürün var. Veri silinmez; düzenleme/yayın/yeniden yayın/import işlemlerinin mevcut verileri engellemediği gerçek hesapla doğrulanmalı. Kaynak tek seferlik import hakkı provenance olarak korunur; yeni backend davranışı ayrıca kabul edilmelidir.            |
| Yeni web dağıtımı              | Backend sunucuda çalışıyor; bağımsız yeni Dine frontend'inin izole adreste dağıtımı, BFF ortamı ve kesin OIDC callback/issuer/audience ayarları tamamlanıp tarayıcıdan doğrulanmalı. Legacy adresi bu sırada korunmalı.                                                                                       |
| Gerçek ekran kabulü            | Aynı menüyle onboarding, restoran, kategori/ürün/seçenek, yayın/önizleme, müşteri menüsü ve QR rotaları; mobil/masaüstü, TR/EN, light/dark ve temalar karşılaştırılmalı. Kaynak dosya eşitliği ekran/iş akışı kabulü değildir.                                                                                |
| Yayın ve operasyonlar          | Taslak/yayın farkı ve source-token algoritması, otomatik yeniden yayın, program, çeviri, CSV/XLSX/JSON, yedek geri yükleme ve snapshot referanslı asset temizliği gerçek tenant üzerinde izole kabulden geçmeli. Tarihsel yayın hash'i korunur; farklı algoritma kaynaklı dirty görünümü ayrıca ele alınmalı. |
| Domain, TLS ve QR              | Yeni ingress'te subdomain/custom-host sahipliği, gerçek HTTPS, müşteri menüsü, logo/medya ve eski basılı QR hedefi doğrulanmalı. Aktarılan hedef domain pending/inactive kalır. Eski domain'e trafik geçişi yapılmaz.                                                                                         |
| Ödeme ve üyelik                | Canlı Polar checkout, fiyatlar, dönüş, imzalı webhook, iptal/yenileme/fatura ve idempotency sağlayıcı ortamında kabul edilmeli. Tarihsel checkout referansı aktif abonelik veya ödeme yetkisi değildir.                                                                                                       |
| Son veri farkı ve geri dönüş   | Geçiş anında son kaynak snapshot/delta, çakışma politikası, tutarlı yedek ve gerçek restore provası gerekir. Çalışan legacy'deki yeni değişiklikler bugünkü kopyada yoktur. Diğer kullanıcılar bu tek hesap yetkisiyle taşınmaz.                                                                              |
| İşletim                        | API otomatik dağıtımı ve izleme kurulmuş durumda; Dine web dağıtımı, ürün hata/uyarıları, kaynak sınırları ve geri alma prosedürü uçtan uca doğrulanmalı.                                                                                                                                                     |

Tüm kapılar kapanmadan “legacy yerine alınca her şey eskisi gibi çalışır” kabulü
verilemez. Özellikle özel alan adı istisnası ve mevcut Free kotası ilk gerçek tenant
üzerinde doğrulanacak somut uyumluluk konularıdır.
