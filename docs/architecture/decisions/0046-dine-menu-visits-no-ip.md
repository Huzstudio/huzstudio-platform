# ADR-0046: Menü ziyaretlerinde IP toplamama

Durum: Kabul edildi. Tarih: 26 Ekim 2026. ADR-0042'nin IP toplama bölümünü geçersiz
kılar; anonim ziyaret ayrıntıları ve kalıcı görüntülenme sayaçları kararını korur.

Menü ziyaretlerinde hiçbir ziyaretçinin IP adresi toplanmaz, imzalı olaya eklenmez,
veritabanında saklanmaz veya admin panelinde listelenmez. İstek IP'sinden admin
girişiyle ilişkilendirme yapılmaz; bu iki akış arasında güvenilir bir eşleştirme
yoktur. Aynı nedenle menü ziyaretlerinden tüm IP toplama kaldırılmıştır. Bu karar
admin paneline erişen kişilerin IP'lerinin menü analitiğine girmesini önler ve
müşteri ziyaretçilerinin IP'lerini de kapsam dışında tutar.

Dine web, `x-real-ip` veya `x-forwarded-for` başlıklarını okuma olayına kopyalamaz.
Backend giriş/yanıt sözleşmelerinde ve EF modelinde IP alanı bulunmaz. `RemoveMenuVisitIp`
migration'ı mevcut IP sütununu ve bu sütundaki geçmiş değerleri siler; migration
yalnızca normal, açık `--migrate` operatör adımıyla uygulanır. Uygulanana kadar
mevcut veritabanı sütunu ve geçmiş değerler yerinde kalır.

Anonim ziyaretçi kodu, işletme/menü kimliği, hostname, UTC zamanı ve sınıflandırılmış
cihaz/tarayıcı/işletim sistemi ayrıntıları mevcut 30 günlük saklama ve erişim
sınırlarıyla devam eder. Menü başına kalıcı toplamlar IP veya ziyaretçi kimliği
içermez. Uygulama kodu değişikliği IP alanını yeni olaylardan ve yanıtlardan hemen
çıkarır; migration uygulandığında geçmiş IP değerleri de şemadan kaldırılır.
