# ADR-0029: Account erişimi ve auth sonrası OIDC geçişi

- Durum: Kabul edildi — kullanıcı girişten sonra ayrı account uygulamasına geçiş ve yalnız girişli erişim istedi.
- Tarih: 24 Ekim 2026
- Önceki sınır: ADR-0028

`auth.huzstudio.com` merkezi giriş arayüzüdür; `account.huzstudio.com` ayrı korunan uygulamadır.
Mevcut OpenIddict Authorization Code + S256 PKCE akışı kullanılır. Account, `openid-client` ile
state, nonce, issuer, audience ve ID token imzasını doğrular; parola veya özel token protokolü eklenmez.
Auth üzerindeki dar `/authorize` köprüsü yalnız açık account client/redirect/scope eşleşmesini kabul eder
ve backend'in oturum/istemci kontrollerini korur. Hesap uygulaması, kayıtlı exact callback ile açık
operatör komutuyla provision edilir; HTTP dynamic client registration yoktur.

Cookie'ler host-only, HttpOnly ve canlıda Secure'dür; `.huzstudio.com` domain cookie'si kullanılmaz.
Account korelasyon ve erişim bilgisi `iron-session` ile ayrı server-only anahtarla şifrelenir.
Anahtarlar uygulamalar arasında paylaşılmaz. Parola, access token veya refresh token tarayıcı JS'ine,
localStorage'a ya da URL'ye yazılmaz. URL'deki tek kullanımlık kod PKCE ile bağlanır; protokol query'leri
request/referrer loglarına alınmaz. Auth'un bekleyen yetkilendirme isteği de ayrı kısa ömürlü
HttpOnly şifreli cookie'de tutulur; açık returnUrl veya redirect parametresi kabul edilmez.

Account bu aşamada offline_access istemez veya refresh token saklamaz. En çok beş dakikalık token
süresi sonunda mevcut merkezi auth oturumu üzerinden tekrar kod akışı yapılır. Her korunan sunucu
render'ında public profil API'si token/hesap/stamp/oturum durumunu doğrular; backend kesintisi erişim
başarısı sayılmaz. İptal edilmiş oturum sonraki kontrolde reddedilir. Yeni API'ler aynı sunucu guard'ını
kullanmak zorundadır; yalnız middleware veya istemci yönlendirmesi güvenlik sınırı değildir.

Account içerik/tasarım kapsamı hâlâ boştur; yalnız korunan boş giriş sayfası ve protokol route'ları eklenir.
Yerel origin'ler auth 127.0.0.1:3000, account 127.0.0.1:3002; HTTP istisnası sadece explicit loopback
ayarlarıyla mümkündür. Gerçek DNS/TLS veya sunucu kurulumu bu kararla tamamlanmış sayılmaz.

Doğrulama: anonim erişim, başarılı giriş sonrası account geçişi, mevcut oturumla SSO, callback
state/PKCE/nonce kontrolleri, izinsiz redirect/client reddi, cookie kurcalama ve backend oturum iptali
iki ayrı frontend origin'i ve izole gerçek kimlik backend'iyle sınanır.

Kaynaklar: [openid-client](https://github.com/panva/openid-client),
[iron-session](https://github.com/vvo/iron-session).

## Hesap yönetimi ekranları — 24 Ekim 2026

Kullanıcının sonraki talebiyle boş account sayfası; ortak komponentli profil/fotoğraf/e-posta,
parola ve etkin oturum yönetimi arayüzüne dönüşmüştür. Mevcut API kapsamları
`openid huzstudio.profile huzstudio.account` olarak istenir. Önceki profile-only account
cookie sürümü yeniden yetkilendirilir. BFF yalnız bu işlemleri açar; exact Origin, özel header,
JSON ve boyut/zaman limitleri ile cookie tabanlı tarayıcı yazmalarını korur. Backend'e yalnız
sunucudaki bearer token gider; HttpOnly auth cookie'leri paylaşılmaz. ETag/If-Match korunur.
Hesap dondurma/silme veya cookie-only MFA yönetimi için desteklenmeyen uç eklenmez.
