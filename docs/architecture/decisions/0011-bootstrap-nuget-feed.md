# ADR-0011: İlk tüketici için sınırlı NuGet kaynağı

Durum: Kabul edildi. Tarih: 23 Ekim 2026.

## Bağlam

Ortak paketler registry'de değil. İlk platform host'u temiz klon, CI ve tek Docker context ile
çalışmalı; private kardeş depoya erişim için CI token'ı veya kaynak kopyalama gerektirmemeli.

## Karar

İlk tüketici deposunda vendor/nuget altında yalnızca Huzstudio.AspNetCore 0.2.0 ve
Huzstudio.Observability 0.1.0 nupkg dosyaları tutulur. Paketler Building Blocks commit
31354d99c3b3372cacc57251a352ed483143b779 kaynağından üretilir. Manifest sürüm, kaynak ve
SHA-512 içerir; CI hash ve NuGet lock doğrulaması yapar. Huzstudio.* yalnızca bu feed'den,
dış bağımlılıklar NuGet.org'dan çözülür. Kaynak veya sır pakete eklenmez.

## Alternatifler ve sonuçlar

Git dışında yerel feed CI/Docker'a ayrıca artifact aktarımı gerektirir. Private kaynak repoyu
CI'da çekmek ek erişim yetkisi ister. Kalıcı registry yayını bu aşamada seçilmediğinden iki küçük
sürümlü paketi tüketiciyle saklamak ilk iskelet için sınırlı bir istisnadır. Bu genel binary arşivi değildir.
Kaynak commit'i ve hash tek başına imzalı build attestasyonu değildir; üretim yayın zinciri kurulmuş sayılmaz.

Sorumlu platform repo sahibidir. İstisna kalıcı registry kurulurken veya ilk üretim yayını öncesi,
hangisi önceyse kaldırılacak/değerlendirilecektir. Aynı paket sürümü değiştirilmez; güncelleme yeni
sürüm, manifest, lock ve kontrollerle birlikte yapılır. Otomatik yayın veya registry kimliği eklenmez.
Bu karar ADR-0010'daki geçici yerel feed beklentisini bağımsız dağıtılabilir depo için somutlaştırır.
