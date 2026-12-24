# ADR-0013: Kendi yönetilen kimlik ve zorunlu e-posta doğrulaması

Durum: Kabul edildi — proje sahibinin açık yanıtları. Tarih: 23 Ekim 2026.

## Bağlam ve karar

[Kimlik sözleşmesinin](../identity-access-contract.md) sağlayıcı seçim gereksinimleri netleştirildi:

- Kimlik altyapısını Huzstudio yönetecek; yönetilen harici kimlik hizmeti kullanılmayacak.
- İlk sürüm e-posta/parola sunacak; Google ve Apple ile giriş daha sonra eklenecek.
- E-posta doğrulanmadan yalnızca e-posta doğrulama akışı kullanılabilecek. Şifre kurtarma dahil
  doğrulama dışı hesap işlemleri ve uygulama erişimi açılmayacak.
- Aynı e-posta yönetici ve genel kullanıcı tarafında kullanılabilecek; parola, oturum,
  doğrulama durumu ve kurtarma birbirinden bağımsız olacak.

ADR-0012'nin kimlik/veritabanı izolasyonu ve MFA'nın şimdilik zorunlu olmaması geçerlidir.
Yeni kimlik ürünü, veritabanı veya servis bu kararla kurulmaz.

## Alternatifler ve sonuçlar

Yönetilen kimlik hizmeti seçilmez. Kendi yönetilen hazır sunucu ve .NET bileşenleri henüz açık
alternatiflerdir; kendi yönetmek protokol veya kriptografi icat etmek demek değildir.
Sürüm güncelleme, anahtarlar ve kurtarma işletim sorumluluğu Huzstudio'da olacaktır.
Doğrulama öncesi şifre kurtarma istisnası tanımlanmaz; doğrulama e-postasına erişemeyen veya
adresini yanlış giren kişinin izleyeceği yol doğrulama akışında ayrıca çözülecek.

## Sonraki tasarım adımı

Bu gereksinimlere göre kendi yönetilen kimlik seçenekleri karşılaştırılacak. Protokol/oturum modeli,
admin izolasyonu, hesap bağlama ve ayrı veritabanı desteği değerlendirilmeden ürün seçilmeyecek.
Doğrulama linki/yeniden gönderim, oturum iptali, şifre kurtarma, e-posta teslimi ve ilk süper admin
kurulumu ayrı akış tasarımı gerektirir. Bugün çalışan auth uygulaması veya yeni frontend yoktur.
