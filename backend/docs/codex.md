# Çalışma sözleşmesi
Önce README.md ve docs/local-development.md dosyalarını oku.
Bu depo ortak platform ve kullanıcı/yönetici kimlik API temellerini içerir.
ADR-0014/0015 kapsamında Identity + OpenIddict + PostgreSQL temeli yetkilidir.
Dine, frontend ve canlı dağıtım ekleme. Kimlik çalışmasından önce docs/identity-development.md dosyasını oku.
Mevcut HTTP koruma ve gözlemlenebilirlik paketlerini sürümlü NuGet referanslarıyla kullan; depolar arası ProjectReference veya kaynak kopyalama yapma.
Her adlandırılmış tip ayrı dosyada; kaynaklar her csproj için src/ altında sorumluluk klasörlerinde olmalı.
Kontroller: locked restore/audit, Release build, format, test, scripts/verify-local.py, scripts/verify-feed.py, scripts/scan-secrets.py ve Docker build/run smoke.
Docker doğrulanmadıysa açıkça belirt; dosya bulunması çalışan container kanıtı değildir.
Değişiklikleri kontrol et, göreve ait dosyaları commit ve mevcut dala push et; ilgisiz değişikliklere dokunma.

Kayıt/doğrulama değişikliğinde docs/public-registration-api.md dosyasını oku ve
scripts/verify-identity.py kontrolünü çalıştır. Doğrulama token'ını HTTP/loga çıkarma;
local taşıyıcı Production'da etkinleştirilemez. Frontend oluşturma.

Genel kullanıcı auth/profil/görsel çalışmasında docs/public-auth-api.md, docs/media-storage.md ve
docs/identity-operations.md belgelerini izle. Tüm görseller ortak Media modülünden normalize edilmiş WebP
olarak R2'ye gider; orijinal dosya veya fotoğraf byte'ı PostgreSQL'e yazılmaz. Gerçek R2 smoke yalnızca
açık operatör komutudur; otomatik testler Test storage ve Local email kullanır. Gerçek Resend gönderimini
otomatik testlerde açma. CDN hedefi cdn.huzstudio.com; bucket/DNS public erişimini kendiliğinden açma.

Yönetici kimlik/rol çalışmasında docs/admin-access-api.md ve ana depo ADR-0019 sözleşmesini izle.
Yeni özellikte admin yönetim API/izin/audit/gizlilik sözleşmesini ve capability envanterini birlikte değerlendir;
planlanan paneli tamamlanmış gösterme. Admin/public veri, cookie ve anahtar sınırlarını koru.

Admin frontend artık bağımsız huzstudio-admin deposundadır (ADR-0020). Kullanıcı dizinini
PublicApi sahipliği ve ayrı management assertion sınırıyla tut; frontend'e bu anahtarı verme.

MFA/kullanıcı/organizasyon/operasyon değişikliklerinde docs/admin-integration-v2.md,
docs/deployment-readiness.md ve ana depo ADR-0021'i izle. Panel tasarımı ayrı dalda; frontend
deposunun değişikliklerini bu backend görevine katma. Hassas izinler yerleşik rollere otomatik verilmez.
