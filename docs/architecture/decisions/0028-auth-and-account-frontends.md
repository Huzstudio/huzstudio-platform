# ADR-0028: Auth ve account arayüzü sınırları

- **Durum:** Kabul edildi
- **Tarih:** 24 Ekim 2026
- **Karar sahibi:** Proje sahibi

## Bağlam

Genel kullanıcı kimlik doğrulama arayüzü ile kullanıcı hesap arayüzünün iki farklı alan adında
çalışması isteniyor. Bu arayüzler farklı yaşam döngülerine sahip olacak ve aynı frontend uygulaması
gibi dağıtılmayacak.

## Karar

- Kimlik doğrulama arayüzü `auth.huzstudio.com` alan adında ve bağımsız `huzstudio-auth` deposunda
  geliştirilir.
- Hesap arayüzü `account.huzstudio.com` alan adında ve bağımsız `huzstudio-account` deposunda
  geliştirilir.
- Bu karar, hesap uygulamasının kesin özelliklerini, route'larını veya API sözleşmesini belirlemez.
- Uygulamalar arası oturum ve SSO davranışı backend kimlik sözleşmesiyle belirlenir. Alt alan adları
  arasında ortak cookie veya token varsayılmaz.

## Sonuçlar

- İki frontend ayrı bağımlılık, build ve dağıtım yaşam döngüsüne sahip olur.
- Ortak kimlik backend'i ilgili API sözleşmesinin sahibidir; frontend depoları kimlik iş kurallarını
  veya veri tabanını sahiplenmez.
- `huzstudio-auth` başlangıcı yalnızca Next.js ve Luma shadcn/ui temelini içerir; giriş, kayıt ve
  backend entegrasyonu bu kararla tamamlanmış sayılmaz.
- `huzstudio-account` ayrı proje olarak planlanır ve bu uygulama kapsamında oluşturulmaz.

## Açık kalanlar

- Hesap arayüzünün özellik ve API kapsamı.
- İki frontend'in SSO geçiş, callback ve çıkış akışları.
- Canlı dağıtım, alan adı DNS ve ortam yapılandırmaları.

Güncelleme: Ayrı account uygulamasına giriş sonrası geçiş ve korunan boş sayfa
[ADR-0029](0029-account-oidc-session.md) ile yetkilendirilmiştir.
