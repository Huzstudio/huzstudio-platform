# Ortak Turnstile tüketimi

Doğrulama kodunun sahibi Huzstudio.AspNetCore 0.3.1 paketidir. Bu depoda Siteverify kopyası yoktur.
AdminApi/PublicApi kendi ortam ayarlarıyla kaydeder; PlatformApi/makine API'leri etkilenmez.

Gerekli ortam değişkenleri:

```text
Turnstile__Enabled=true
Turnstile__SiteKey=<public-widget-key>
Turnstile__SecretKey=<backend-secret>
Turnstile__AllowedHostnames__0=admin.example.com
```

PublicApi için tarayıcı auth alan adı seçilir. Local widget hostname'i localhost veya 127.0.0.1'dir;
Cloudflare Dashboard widget hostname listesi de buna izin vermelidir. Secret yalnız backend'dedir.
Değerler Git'e, Docker build argümanına, query'ye ve loga girmez. Üretimde kapatmak veya ayarı
eksik bırakmak startup hatasıdır. Development'ta Enabled verilmezse mevcut izole testler dış servise
bağımlı olmadan çalışır; bu prod bypass değildir. Test/delivery/R2 modu seçimi bunu değiştirmez.

Admin action'ları: admin_login, admin_invitation_accept, admin_password_reset ve
admin_password_complete. Public action'ları public-auth-api.md'dedir. Config GET'leri
/admin-auth/v1/challenge ve /auth/v1/challenge; yalnız enabled/siteKey, özel cache yoktur.
Anonim korumalı POST için geçerli token gerekir. Token yok/yanlış/action-hostname uyumsuz/süresi
dolmuş ise400; Cloudflare hata/zaman aşımı ise503. Handler/e-posta/DB iş işlemi çalıştırılmaz.
Token tek kullanımlıdır; iş işlemi başarısız olsa bile yeni token alınır. CSRF/rate limit/auth korunur.

Yeni form API'si: endpoint kaydına `.RequireHuzstudioTurnstile("fixed_action")` ekleyin; form aynı
action ile ortak React paketini kullanır. cData/IP veya kişisel bilgi gönderilmez. Güvenlik ayarları
panelden değiştirilemez; capability envanterinde ortak koruma bulunur. Canlı ayarlarda hostnames
ve anahtar rotasyonunu deployment secret yönetimiyle yapın. Test anahtarlarını üretimde kullanmayın.

Ortak kaynak: [Building Blocks Turnstile](../../building-blocks/docs/turnstile.md). Public/admin veri, cookie ve assertion
sınırları ortak Turnstile kullanımıyla değişmez. Bu bot sinyalidir; kullanıcı kimliği kanıtı değildir.
