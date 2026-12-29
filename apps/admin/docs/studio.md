# Web sitesi

Dine yönetimiyle aynı paneldeki **Web sitesi** sayfası için `platform.studio.manage` yetkisi gerekir. Türkçe, İngilizce ve Rusça ayrı yayımlanır. Bölüm seçin veya metin arayın. **Değişiklikler** bölümünü gözden geçirip **Yayımla** ile onaylayın. Kaydedilmemiş düzenlemeler tarayıcıda tutulur ve sayfadan çıkınca kaybolur.

**Teknoloji kartları** bölümünde ad, açıklama, bağlantı ve görsel değişir. Görseller için herkese açık HTTPS adresi kullanın. **Varsayılana dön** ile yerleşik içeriği geri getirebilirsiniz.

**Yazı ekle** ve **Soru ekle** ile oluşturulan kayıtları Ek yazılar ve Ek sorular bölümlerinden düzenleyip kaldırabilirsiniz. Yerleşik kayıtların metinleri düzenlenebilir. Her dilde toplam 100 ek kayıt desteklenir. Bir ek kaydın başlığı en çok 160 karakterdir ve tüm alanları JSON biçiminde toplam 2000 karakterle sınırlıdır. Yazılar düz metindir. Dil başına en son üç yazı ana sayfadaki gelişmelerde görünür.

Panel GET ve PUT /admin/v1/studio/{language} kullanır. Aynı dilde başka bir yayın yapıldıysa sürüm denetimi eski düzenlemenin üzerine yazılmasını engeller. Metninizi kopyalayın, değişikliklerden vazgeçip son sürümü yükleyin ve tekrar düzenleyin.
