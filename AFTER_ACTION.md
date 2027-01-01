# After Action Report ve Shot Replay

## Kullanım

GameScene görevleri bittikten sonra son mermi kamerası kapanır ve MissionManager zamanı durdurur. Başarılı bir atış varsa otomatik BEST SHOT açılır. ESC veya ATLA özete geçer. İsabet yoksa özet doğrudan açılır. Klasik düğmesi eski sonuç ekranını gösterir. Geçmişe ana menüden Kariyer → Görev Geçmişi üzerinden erişilir.

- Overview puanı, yıldızları ve hedefleri gösterir. Statistics hareketi, silah ustalığını ve atışları özetler. Rewards sekmesinde 12 özgün simge ve koşulları bulunur.
- Tactical Map üzerinde çizgiyi seçin, fare tekerleğiyle yaklaşın, sürükleyin. Mavi rota, yeşil isabet, kırmızı ıska, altın özel atış ve beyaz hedef bölgesidir. Operasyonlarda üretilmiş yükseklik ve yol katmanı vardır. Sabit hikâye bölümleri dünya koordinatlarına göre şematik çizilir.
- Shot Replay sekmesinde zaman çubuğu, ±0,1 saniye ve boşluk kullanılabilir. Hız düğmesi beş hız arasında geçer. Serbest kamerada sağ tuş, WASD, Q/E ve Shift kullanılır. Çoklu vuruşlarda Sonraki Temas ile her kayıt gezilebilir.

## Ölçüm ve kayıt

Mermi, gerçek konumları ve delme çıkışlarını kaydeder. Başarı mermi başına bir, hedef teması ayrı sayılır. Toplam hasar düşman ve araçların sıfırın üzerinde kaybettiği candır. Kafa oranı isabet başına, mesafe kat edilen yol boyunca, süre oyun saatiyle ölçülür. Mevcut kariyerin isabet sayacı düşman isabeti alan mermileri sayar. Alarm olayı mevcut GameEvents tasarımında bölüm başına bir kez yayınlanır. Tespit, bir askerin veya projektörün görsel farkındalığının dolması ya da eski AI'nin takibe geçmesidir.

Puan tavanları 350, 200, 200, 100, 100 ve 50. Puanlar hikâye yıldızlarından ayrıdır. Süre puanı referansa kadar tamdır ve iki katında sıfırlanır. Mevzi ve zorunlu çatışmada gizlilik yerine savunma ilerlemesi kullanılır. Madalyalar kozmetiktir. İlk açılma maskesi JSON'a kaydedilir ve yeniden ödül vermez.

persistentDataPath/after-action-v1.json 20 özet, genel rekorlar ve madalya maskesini tutar. Yazma başına en çok 256 KiB, geçici dosya ve yedek için de aynı üst sınır geçerlidir. Geçmişten uçuş oynatılamaz. Tekrarlar sadece görev sonu ekranında bellektedir. Son 96 kayıtta en iyi atış korunur. Her kayıtta 192 hareket örneği, 32 temas ve 6 hedef görseli sınırı vardır. Hareket rotası 2.048 noktada seyreltilir. Bozuk kayıtta geçerli yedek veya boş geçmiş kullanılır.

## Tekrarın kapsamı

Yeniden balistik hesaplanmaz. Oyundaki Bullet ve EnemyHealth örnekleri kopyalanmaz. Ayrı kamera ve render texture kullanılır. İsabet alan hedefin kök hareketi örneklenir, iskelet pozu isabet anında alınır. Tüm sahnenin zaman içindeki animasyonu, sesleri ve fizik sonrası ragdoll kaydedilmez. Dekor, rapor anındaki erişilebilir sabit meshlerden kurulur. Uzakta yükten çıkarılmış, özel instancing ile çizilmiş veya yok edilmiş bazı nesneler görünmeyebilir. Yetki alanı yalnızca kozmetiktir. Tekrarın XP ve hasarı etkilememesi için ReplayStage içinde görev olayı, hasar, fizik sorgusu veya kayıt yazımı bulunmaz.

## Doğrulama

Saf C# değerlendirme kodu Mono ile 21 kontrolü geçti. 100.000 atış ve 159.999 hedef isabetiyle sınır denendi. Bu testin kapsamı Tools/AfterAction/Verify.cs içindedir. Unity Test Runner için Debrief.Edit ve Debrief.Play ayrıca hazırlandı. JSON yedekleme, pause, oyun nesnesi temizleme ve URP sahne çizimi Unity içinde henüz çalıştırılmadı. Rapor.html örnek verili bir web önizlemesidir.
