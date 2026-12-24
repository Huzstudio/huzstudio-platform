# ADR-0015: Kimlik API veri temeli

Durum: Kabul edildi — API-only devam kapsamı. Tarih: 23 Ekim 2026.

## Karar

Kimlik veri katmanında PostgreSQL 18 ve EF Core/Npgsql 10 kullanılır. Identity/OpenIddict
şemaları host başına ayrı veritabanında tutulur. İlk yerel kapsam iki ayrı PostgreSQL container'ı,
her depoda ayrı owner/migration ve sınırlı runtime rolü ile izolasyonu kanıtlar.
Bu, üretimde iki ayrı sunucu kiralama kararı değildir.

Platform deposunda Huzstudio.Platform.Identity.PublicApi ve Huzstudio.Platform.Identity.AdminApi
ayrı çalışır; kendi kullanıcı tipi, DbContext ve migration geçmişine sahiptir.
Huzstudio.Platform.Identity.Hosting yalnızca ortak teknik host/DB sağlık yapılandırmasını taşır;
ortak kullanıcı entity'si, ortak parola deposu veya alanlar arası erişim içermez.
Frontend, Razor/MVC ekranları, ürün servisi ve gerçek e-posta gönderimi eklenmez.

## İlk uygulama sınırı

İlk adım veri temeli, migration, liveness/readiness ve entegrasyon testleridir.
Sadece OpenIddict core storage kaydı yapılır; login/authorize/token/refresh uçları henüz açılmaz.
Bu nedenle bu teslim SSO veya hesap yaşam döngüsünün tamamlandığı anlamına gelmez.
Protokol sunucusu ve PKCE testleri bir sonraki küçük adımdır; frontend gerektirmez.

## Gerekçe ve alternatifler

PostgreSQL proje sahibinin önceki veri motoru yönelimiyle uyumludur; EF Identity/OpenIddict
modelleri için migration desteği sağlar. Bellek/SQLite testi DB erişim izolasyonunu kanıtlamaz.
Ayrı container'lar yerel negatif bağlantı testlerini sadeleştirir. Runtime rolü şema değiştiremez;
migration HTTP startup'ında otomatik çalışmaz, açık bir yönetim komutuyla uygulanır.
Yerel parolalar çalışma sırasında üretilir, Git'e veya loglara yazılmaz.
Npgsql havuzu host başına 10, bağlantı/komut süreleri 3/5 saniye başlangıç sınırıdır.
Bunlar kapasite garantisi değildir; üretim DB ağı/TLS/sırlar/backup ayrıca tasarlanır.

## Kabul

Migration uygulanmadan readiness 503; uygulanınca 200. DB kesintisinde live 200/ready 503.
Runtime DDL ve diğer alanın DB erişimi reddedilmeli. İki model aynı e-postayı bağımsız tutabilmeli.
Kayıt/login/token uçları 404 kalmalı; hiçbir frontend route/asset oluşturulmamalı.
