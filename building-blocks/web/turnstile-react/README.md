# @huzstudio/turnstile-react 0.1.1

Huzstudio formları için tek React widget/loader uygulaması. Next.js, Kumo, BFF veya auth bağımlılığı yoktur.
React peer dependency'dir; uygulamanın React kopyası kullanılır. Registry yayını yapılmaz;
`npm pack` ile üretilen sürümlü paket tüketici vendor/npm dizininden yüklenir.

```tsx
<TurnstileWidget siteKey={publicSiteKey} action="example_submit" onToken={setToken}
  onError={handleError} revision={resetCounter} theme="auto" />
```

Callback'ler useCallback veya React state setter ile sabit olmalıdır. Token yalnız bellekte tutulur;
her gönderimden sonra revision artırılır. onToken(null) hazır değil/expired anlamındadır. Form token
olmadan gönderilmez; API ayrıca Siteverify doğrular. Uygulama config/erişilebilir hata/retry görünümünü
sağlar. Unmount widget'ı kaldırır, eşzamanlı widget'lar tek script yükler. CSP nonce taşınır;
script proxy/cache edilmez. Widget otomatik test sağlayıcısı veya prod bypass içermez.

Kontrol: npm ci, npm run check, npm test, npm audit. Gerçek paket tüketimi ve React lifecycle,
huzstudio-admin production build/browser testleriyle ayrıca doğrulanır.

Widget uses Cloudflare `size: flexible` and a full-width container for every form.
