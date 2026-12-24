# Huzstudio.AspNetCore 0.3.0 — Ortak Turnstile

Ürün bağımsız Minimal API koruması. Kullanıcı/rol/parola veya ürün bilgisi içermez.
Cloudflare doğrulaması sadece burada yapılır; uygulamalar HTTP kodunu kopyalamaz.

```csharp
builder.Services.AddHuzstudioTurnstile(builder.Configuration, builder.Environment);
app.MapPost("/example/v1/form", Handler).RequireHuzstudioTurnstile("example_submit");
app.MapGet("/example/v1/challenge", (HttpContext context) =>
    context.RequestServices.HuzstudioTurnstileConfiguration());
```

İşlem adı sabit, en fazla 32 ASCII harf/rakam/_/- karakteridir. İstemci token'ı
`X-Turnstile-Token` ile iletir. Yeni formlarda aynı extension ve ortak frontend widget'ı kullanılır.
Makine/servis API'leri ve OIDC token uçları otomatik korumaya alınmaz. Auth, CSRF, kotalar ve
izinler ayrıca gereklidir. Endpoint filter DTO binding sonrasında, handler çalışmadan önce doğrular.

Ortam değişkenleri:

- `Turnstile__Enabled=true`
- `Turnstile__SiteKey`: herkese açık widget anahtarı.
- `Turnstile__SecretKey`: yalnız backend secret; Git/build argümanı/NEXT_PUBLIC_ olmaz.
- `Turnstile__AllowedHostnames__0=admin.example.com` (widget'ın çalıştığı tarayıcı hostname'i;
  backend API adresi veya Origin başlığı değildir). Ek alan adları __1 vb.; wildcard/şema/port yoktur.

Kayıt yapılırsa varsayılan Development'ta kapalı, diğer ortamlarda zorunludur. Üretimde kapatma
ve eksik ayar startup hatasıdır. Public configuration yalnız enabled ve siteKey içerir.
Hassas ayarlar admin panelinden düzenlenmez; sunucu ortam ayarlarının sahibidir.

Sabit Siteverify HTTPS hedefi, yönlendirmesiz/cookie'siz istemci, üç saniye toplam bütçe ve 16KiB
yanıt sınırı kullanılır. Token en fazla 2048 karakterdir; action/hostname/challenge zamanı da
kontrol edilir. Sağlayıcı tek kullanımlılığı doğrular; otomatik retry yoktur. Geçersiz token 400,
kesinti/zaman aşımı/bozuk yanıt 503 olur. Gönderimden sonra, iş işlemi başarısız olsa bile widget
resetlenir; eski token yeniden kullanılmaz. İstek iptali korunur. Secret/token/provider gövdesi
loglanmaz. Uygulamanın kendi logger/APM yapılandırması da bu başlığı/gövdeyi kaydetmemelidir.
IP, cData, kullanıcı kimliği ve e-posta sağlayıcıya gönderilmez.

Otomatik testler sahte HttpMessageHandler ile action/hostname/expiry/replay/hata/kesinti/boyut
ve üretim yapılandırmasını sınar. Üretim kodunda test sağlayıcısı veya sihirli token bulunmaz.

Kaynaklar: [Siteverify](https://developers.cloudflare.com/turnstile/get-started/server-side-validation/),
[CSP](https://developers.cloudflare.com/turnstile/reference/content-security-policy/).

## Ortak React tüketicisi

`web/turnstile-react` paketini `npm pack` ile üretin. Uygulamanın vendor/npm dizinine alın;
`npm install ./vendor/npm/huzstudio-turnstile-react-0.1.0.tgz` ile kendi lock dosyasına ekleyin.
Paket yalnız React'e peer bağımlıdır. Yeni bir frontend wrapper'ı kendi config ve hata görünümünü
sağlar, widget/loader/reset/cleanup kodunu yeniden yazmaz. Registry yayını henüz yapılmaz.
