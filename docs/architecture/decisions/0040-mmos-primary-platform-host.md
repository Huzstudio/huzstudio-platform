# ADR-0040: MMOS için kesin ana platform alt alan adı

Durum: Kabul edildi. Tarih: 25 Ekim 2026.

Kullanıcı MMOS'un `mmos-dine.preview-dine.huzstudio.com` yerine
`mmos-dine.huzstudio.com` kullanmasını açıkça istedi. Yalnız bu kesin hostname
için DNS/TLS/ingress ve mevcut MMOS platform alan adı bağlaması değişir. Zone
wildcard'ı, diğer restoranlar ve MMOS'un ayrı `mmos.coffee` kaydı korunur.

Global platform namespace'i preview olarak kalır. Sunucu yönetimli
`DomainIngress:PlatformDomainOverrides:mmos-dine=huzstudio.com` ve eşleşen web
adres politikası yalnız bu etiketi ana domaine alır. Verifier gerçek DNS, HTTPS
ve uygulama marker'ını doğrulamadan etkin durum yazılmaz. Mevcut işletme yayını,
custom domain, QR kimliği, menü/snapshot/ürün verisi bu işlemde yeniden yazılmaz.
Eski preview hostu yeni adrese geçici yönlendirilir; diğer preview hostları korunur.

Önceki tek hesap importu sırasında MMOS platform adresi pending bırakılmıştır.
Açık operatör aktivasyonu mevcut organizasyon ve beklenen etiketi kontrol eder;
yalnız verified platform URL/active/version alanlarını gerçek ingress proof sonrası
günceller. Taslak işletme bilgisi kendiliğinden yayınlanmaz. Yeni kullanıcı API'si,
kimlik/token değişimi veya toplu müşteri taşıması eklenmez.
