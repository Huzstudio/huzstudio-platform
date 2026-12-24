# ADR-0030: Hesap dondurma ve 14 günlük silme

- Durum: Kabul edildi; kullanıcının 24 Ekim 2026 talebi.
- Kapsam: Public kimlik backend'i ve account arayüzü; admin hesapları ayrıdır.

Dondurma yönetici Disabled alanından bağımsız FrozenAt durumudur. Doğru parola ve etkinse MFA
kanıtı ile talep edilir; bütün oturumlar ve grant'lar iptal edilir. Başarılı yeni giriş dondurmayı
kaldırır. Yönetici tarafından kapatılmış hesabı bu akış yeniden açmaz.

Kalıcı silme talebi sunucu UTC saatine göre tam 14 gün sonrasına planlanır. UI bunu ve bu aralıkta
başarılı girişin iptal etkisini onay öncesinde açıkça gösterir. Talep tüm oturumları kapatır.
Başarısız login, şifre reset veya API erişimi iptal değildir. Vade dolduktan sonra login engellenir;
worker gecikmesi süreyi uzatmaz. Login ve silme aynı kullanıcı satır kilidinde yarış güvenlidir.

Dakikalık, sınırlı batch worker identity/profil/oturum/challenge/outbox/mail ve subject token/grant
kayıtlarını siler. Fotoğraf için durable cleanup intent'i transaction içinde korunur; R2 kesintisinde
yeniden deneme yapılır. Yedeklerin zamanında yok olması veya gelecekteki harici ürün verilerinin
silinmesi bu worker'ın yaptığı işlem olarak sunulmaz; ilgili servisler kendi sözleşmesini uygular.

Account BFF lifecycle ve MFA yönetimine yalnız allowlist ile erişir. Sunucu bearer token'ı,
exact Origin, özel request header, JSON sınırları korunur. Mevcut parola + etkinse TOTP/recovery
proof backend'de doğrulanır. MFA setup/enable/disable/recovery-codes ve current-session signout
aynı account-scope bearer modelini kullanır; public cookie çağrılarında CSRF hâlâ zorunludur.

Testler; 14 günlük vade, başarısız girişin etkisizliği, başarılı girişle iptal, vade sonrası ret,
worker'ın fiziksel SQL silmesi, MFA ve frontend onay/çıkış davranışlarını gerçek PostgreSQL üzerinde
ve sentetik kullanıcılarla doğrular. Gerçek R2 ayrı açık smoke ile sınanır, otomatik testler Test media kullanır.
