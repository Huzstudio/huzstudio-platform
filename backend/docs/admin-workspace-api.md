# Yönetici çalışma alanı API'si (ADR-0047)

Yeni uçlar mevcut admin oturumu, izin politikası, CSRF ve denetim kaydı kurallarını izler. Hassas
izinler yerleşik rollere eklenmez.

## AdminApi (`/admin/v1`, `/admin-auth/v1`)

| Uç | Açıklama |
| --- | --- |
| `GET /overview/platform` | Users/Dine/billing/mail/alerts/approvals/tickets bölümleri ve dikkat listesi; bölüm `available/unavailable/forbidden`. |
| `GET /search?q=` | İzinli dizinlerde en çok 5'er sonuç; arama metni loglanmaz. |
| `GET/POST /approvals`, `POST /approvals/{id}/approve|reject|cancel` | İkili onay. Karar If-Match (`version`) ve step-up ister; isteyen karar veremez; 72 saat. |
| `GET/POST /admin-auth/v1/step-up` | Parola (+TOTP/kurtarma) ile 10 dk yükseltilmiş oturum; `Sessions.ElevatedUntil`. |
| `GET /invitations`, `DELETE /invitations/{id}` | Hiç etkinleştirilmemiş yönetici hesaplarını listeleme/iptal (If-Match). |
| `GET /admin-sessions`, `DELETE /admin-sessions/{id}` | Tüm yönetici oturumları; root ve daha geniş yetkili yöneticinin oturumu kapatılamaz. |
| `GET /security/signals` | Admin ve public başarısız doğrulama/kilit özetleri (toplu sayı). |
| `GET /audit-events?actorId&targetType&targetId&event&outcome&from&to&order=desc` | Filtre cursor'a bağlanır. `GET /audit-events/export` aynı filtreyle en çok 10.000 satır CSV. |
| `GET/POST /tickets`, `POST /tickets/bulk`, `GET/PUT /tickets/{id}`, `POST /tickets/{id}/comments` | İç destek talepleri, SLA ve atama bildirimi. |
| `GET /notifications`, `POST /notifications/read` | Kendi panel bildirimleri (30 gün). |
| `GET/POST/DELETE /saved-views` | Ekran başına en çok 20 kişisel görünüm. |
| `GET/PUT /preferences` | Uyarı e-postası tercihi (`platform.operations.read` gerekir). |
| `GET /deployments` | Dağıtım geçmişi. `POST /internal/deployments/v1/events` yalnız `Deployments:IngestKey` HMAC'i ile, loopback/özel ağdan. |
| `GET /users/{id}/overview` | 360° görünüm (profil, güvenlik, üyelikler, Dine, mail, denetim, talepler). |
| `POST /users/{id}/deletion/cancel` | Planlı silmeyi iptal; silme planı yalnız onay akışıyla. |
| `GET/POST /mail/templates`, `GET/PUT/DELETE /mail/templates/{id}`, `GET /mail/preferences` | Şablon ve izin özeti (PublicApi sahibi). |
| `GET /mail/segments/{segment}`, `POST /mail/segment-messages` | Dine kitlesi önizleme/gönderim, ≤1000 alıcı. |
| `GET/POST /announcements`, `PUT/DELETE /announcements/{id}` | Bakım duyuruları (PlatformApi sahibi). |
| `GET/POST /feature-flags`, `GET/PUT/DELETE /feature-flags/{key}` | Özellik bayrakları (PlatformApi sahibi). |
| `GET /dine/stats`, `GET /dine/businesses/{id}/domain-health`, `POST .../domain-health/check` | Dine KPI ve canlı DNS/TLS. |
| `GET /dine/billing/reports|discounts|reconciliation`, `POST /dine/billing/discounts`, `POST /dine/billing/discounts/{id}/delete` | Gelir, indirim, mutabakat. |
| `GET/PUT /dine/billing/dunning`, `POST /dine/billing/dunning/run` | Ödeme hatırlatma ayarı (If-Match) ve elle çalıştırma. |
| `POST /dine/bulk/notes` | En çok 50 işletmeye imzalı destek notu. |

Arka plan işçileri: `AdminAlertNotificationWorker` (60 sn, Grafana kural durumu; okunamayan
telemetri değişiklik sayılmaz), `AdminDunningWorker` (günde bir, İstanbul saati), retention
(bildirim 30 gün, dağıtım 365 gün, sonuçlanmış onay 1 yıl).

## PublicApi (`/internal/admin/v1`, management assertion)

`users/stats` (`public-users.stats`), `security/signals` (`public-security.read`),
`users/{id}/deletion` (`public-users.delete`, schedule/cancel; schedule erişimi kapatır),
`users?state=&countryId=` filtreleri, `mail/messages?userId=`, `mail/templates` (`public-mail.templates`),
`mail/preferences`. Gönderim `audience=segment` (≤1000, yalnız admin host üretir), `templateId` ve
`category` alır; pazarlama yalnız `MailPreferences.MarketingOptIn` olanlara ve çıkma bağlantısıyla gider.
Hesap tarafı: `GET/PUT /auth/v1/mail/preferences`; `GET/POST /auth/v1/mail/unsubscribe?token=` (GET
yalnız onay formu gösterir).

## PlatformApi

`/internal/admin/v1/platform/announcements|feature-flags` (scope `platform-announcements.*`,
`platform-flags.*`), `organizations?search=`, `user-memberships/{userId}`. Herkese açık
`GET /announcements/v1/active?product=` (60 sn önbellek) ve ürün servis anahtarıyla
`GET /internal/products/v1/feature-flags?product=dine&organizationId=`.

## Migration ve doğrulama

`AddAdminWorkspace`, `AddMailTemplatesAndConsent`, `AddAnnouncementsAndFeatureFlags`. Snapshot'lar elle
güncellendi; bu dal oluşturulurken .NET SDK erişimi yoktu, bu yüzden `dotnet build`, `dotnet format`,
`dotnet test`, `scripts/verify-identity.py` ve `dotnet ef migrations has-pending-model-changes`
birleştirmeden önce çalıştırılmalıdır.
