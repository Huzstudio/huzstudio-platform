# ADR-0012: Genel kullanıcı ve yönetici kimliğinin ayrılması

Durum: Kabul edildi — proje sahibinin açık yanıtları. Tarih: 23 Ekim 2026.

## Bağlam

Genel kullanıcılar kendileri kayıt olacak, e-posta doğrulayacak ve uygulamalar arasında merkezi
SSO kullanacak. Yönetimde herkese açık kayıt olmayacak; ilk süper admin ek yöneticiler ve
sınırlı roller oluşturabilecek. Proje sahibi yönetici kimlik deposunun da genel kullanıcılardan
ayrı olmasını istedi; MFA'yı şimdilik zorunlu tutmamayı seçti.

## Karar

[Kimlik ve erişim sözleşmesi](../identity-access-contract.md) uygulanacak gereksinimdir.
Genel kullanıcı giriş adresi auth.huzstudio.com olarak belirlenir; önceki account.huzstudio.com
adres taslağının yerini alır. API protokol adresleri/issuer henüz seçilmez.
Kullanıcı birden fazla organizasyonda bulunabilir. Ürün kurulumu merkezi kayıttan ayrıdır.
Yönetici hesapları, oturumları ve veritabanları tamamen ayrılır. Genel kullanıcı kimliğiyle
admin erişimi veya otomatik hesap dönüşümü olmaz. MFA bu aşamada zorunlu değildir.

## Önceki kararlarla ilişki

ADR-0005'in aynı merkezi kimlik kullanılabileceğine ilişkin maddesinin yerine bu karar geçer;
merkezi panelin diğer sahiplik ve denetim kuralları geçerlidir. Önceki gerekçe geçmişte korunur.
Host güvenlik sözleşmesindeki MFA değerlendirmesi bu aşamada zorunlu MFA olarak uygulanmaz.

## Alternatifler ve sonuçlar

Tek hesap deposunda yönetici rolü veya tek veritabanında ayrı tablolar kullanmak proje sahibinin
istediği izolasyonu karşılamaz. Ayrı depolar ayrı yaşam döngüsü, erişim kimliği ve migration
sorumluluğu getirir. Aynı insan iki kimlik alanında bağımsız hesap kullanır.
SSO kolaylığı kullanıcı ürün erişiminin yerine geçmez. MFA olmadan parola ele geçirilmesine
karşı ikinci faktör koruması bulunmaz; bu belgede MFA'nın uygulanmış olduğu iddia edilmez.

## Açık kararlar

Sağlayıcı/oturum modeli, DB cluster ve ağ ayrımı, ilk süper adminin kurulumu, rol/izin matrisi,
şifre kurtarma ayrıntıları ve oturum/izin iptali politikası ayrıca seçilecek.
Auth kodu, veritabanı ve arayüz bu değişiklikle oluşturulmaz.
