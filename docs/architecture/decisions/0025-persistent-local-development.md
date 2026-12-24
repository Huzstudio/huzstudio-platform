# ADR-0025 — Kalıcı yerel geliştirme ortamı

Durum: Kabul edildi. Tarih: 2026-10-24.

Platform deposu scripts/dev.py ile yerel API lifecycle'ının sahibidir. Üç PostgreSQL container'ı
ayrı named volume/runtime-owner rolleriyle kullanılır. API'ler native .NET, panel mevcut bağımsız
frontend checkout'unun standalone Node build'iyle çalışır. Bu araç frontend kaynağını sahiplenmez.
Kod depoları arası ProjectReference, DB credential'ını frontend'e verme veya kaynak kopyalama yoktur.

State ~/.local/share/huzstudio/development altında0700; ayar/log dosyaları0600 olur. DP/OIDC
anahtarları realm dizinlerinde kalıcıdır. Anahtarlar ve DB volume birlikte korunur. down silmez;
reset yalnız açık DELETE-LOCAL-DATA onayıyla bu ortama ait DB volume ve anahtarları kaldırır.
Bu yedekleme değildir; kullanıcı dış yedek hedefini ileride belirleyecektir.

Eski --serve/test kaynakları ve mevcut portlar devralınmaz/silinmez. Varsayılan API portları
5301(public),5302(platform),5303(admin); panel5304'tür. Süreç kimliği PID ve başlangıç
kimliğiyle eşleştirilir; PID yeniden kullanılmışsa sinyal gönderilmez. Container sahipliği özel label
ile doğrulanır. Eşzamanlı lifecycle komutları dosya kilidiyle engellenir.

Normal up kapalı servisi migrate edip başlatır; çalışan host'un şemasını değiştirmez. Migration
credential yalnız CLI alt sürecine verilir. Varsayılan dış e-posta/medya çağrısı yapılmaz, Turnstile
Development'ta kapalıdır; bunlar başarılı koruma/depolama gibi sunulmaz. Yerel email private mailbox'a
gider. Bootstrap ayrı, açık davet komutudur; parola seed edilmez.

İzole verify-identity.py CI testlerinin sahibi olmaya devam eder; kalıcı günlük DB'lerde test
çalıştırılmaz. Telemetri mevcut ortak local LGTM compose projesini kullanır ve down onu silmez.
