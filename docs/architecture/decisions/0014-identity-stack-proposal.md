# ADR-0014: Kimlik bileşenleri seçimi

Durum: Kabul edildi — proje sahibi öneriden devam edilmesini onayladı. Tarih: 23 Ekim 2026.

## Bağlam

ADR-0012/0013 gereği kendi yönetilen SSO, ayrı yönetici/kullanıcı veritabanları, başlangıçta
email/parola, yalnızca doğrulama erişimi ve daha sonra Google/Apple girişi gerekir.
[Resmi kaynak karşılaştırması](../identity-solution-evaluation.md) bu koşullara göre yapıldı.

## Karar

ASP.NET Core Identity üyelik/parola bileşenleri ve OpenIddict OIDC/OAuth protokol katmanı
kullanılacak. Kullanıcı ve yönetim için ayrı host/veritabanı ve güven sınırı tasarlanacak.
Hazır sunucu tercih edilirse iki ayrı kurulumlu Keycloak başlıca alternatiftir.
Identity API özel token uçları tek başına merkezi OIDC sağlayıcısı olarak seçilmesin.
Duende üretim lisansı/Community uygunluğu ayrı doğrulama gerektiren alternatif olarak kalsın.

## Sonuçlar ve karşılık

.NET bileşenleri mevcut geliştirme/inceleme akışına uyar ve özel doğrulama kısıtını açık
uygulama kurallarında tutar. Bunun karşılığı hesap yaşam döngüsü ve oturum davranışlarının
uygulama/test bakımını üstlenmektir; hazır kimlik sunucusu kurulmuş sayılmaz.
Kendi protokol/kriptografi veya özel parola algoritması geliştirilmez.
Keycloak hazır yetenekler sunar; ayrı veritabanı şartı tek kurulum/iki realm ile karşılanmış sayılmaz.
Bu iki seçenek arasında üstünlük güvenlik garantisi değil, sorumluluk ve bakım tercihidir.

## Durum ve sonraki adım

Teknoloji seçimi kabul edildi; henüz kod/DB/servis kurulmadı. Önce [kimlik akışları](../identity-flows.md) ve ayrı host sınırları,
sonra testlerle küçük yerel protokol doğrulaması hazırlanır. Sürüm, DB sağlayıcısı, adresler,
istemci oturum modeli ve repo/proje yerleşimi bu belgeyle kesinleşmez.
