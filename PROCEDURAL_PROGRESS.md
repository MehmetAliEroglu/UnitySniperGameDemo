# Procedural Operations · V1

## 1 — Veri ve seed
Hikâye, poligon ve dalga modu LevelSession üzerinden GameScene kullanıyor. Yeni mod aynı sahnede ayrı oturum verisi taşıyor. LevelCatalog ve hikâye yıldız anahtarlarına yeni bölüm eklenmiyor. Üretici saf C# olarak ayrı derleniyor.

## 2 — Arazi ve biyomlar
1.000 m varsayılan düzen 96×96 hücre. Perlin, dört oktav, koordinat bükümü, sırt ve kıyı maskeleri aynı santimetre yükseklik dizisine yazılır. 500, 2.000 ve 4.000 m sürümleri de aynı üreticiyi kullanır. Erozyon yerine eğim sınırlaması var.

## 3 — Yerleşim ve yol
Önce kuru parseller, sonra ana akstan çok kaynaklı Dijkstra. Köprü geçişi ayrılır, binalar için düz temel ve açık yaklaşım hücresi bırakılır. Dokuz biyomun mimari ağırlığı, hava ve örtüsü ayrı. 

## 4–6 — Görevler, NPC ve doğrulama
Ana hedef ve 0–5 ek hedef Objective üzerinden izlenir. Tahliye ReachZoneObjective kullanır. Belge, konvoy ve NPC gereksinimleri uygunluk denetiminden geçer. NPC'ler SoldierFactory kullanır. Konvoyda araç ekibi ayarlanan muhafızlara eklenir. Koru ve mevzi görevleri zorunlu çatışmadır.

İlk testte beş parçalı paylaşım kodunun dört alan bekleyen okuyucusu düzeltildi. Dört boyut ve dokuz biyomda 1.000 seed tekrar üretildi. Veri testi fiziksel collider testi değildir.

## 7 — Menü ve önizleme

Ana menüde PROCEDURAL OPERATIONS açılır. +/- kontrolleri, seed veya OP-V1 kodu, rastgele ayarlar, panoya kopyalama, favoriler ve son oynananlar çalışacak şekilde bağlandı. İşlemci tarafındaki görev yalnızca saf C# çalıştırır. Generate Preview ile oluşturulan Land nesnesi doğrudan LevelSession.PlayOperation üzerinden GameScene'e aktarılır. Döndürme için sol tuş, yakınlaştırma için tekerlek kullanılır. Türler menüde Türkçe, biyom adları İngilizcedir.

Varsayılanlar 482951, 1.000 m, ılıman orman, engebe 5, dağ 4, orman 6, yapı 5, yol 5, su 4, yerel hava, öğle, normal, 12 muhafız, otomatik ana görev, iki yan görev ve kapalı hardcore seçeneğidir. Üç denemede geçerli arazi bulunamazsa hatalı düzen başlatılmaz. Menü güvenli varsayılana döner ve yeniden önizleme ister.

## 8 — Kayıt ve ekonomi

JSON dosyası persistentDataPath/operations-v1.json konumunda saklanır. 256 düzen ve en fazla 48 favori tutulur. Oyuncu aynı seed'in farklı kuralları için farklı rekor kaydedebilir. İlk başarılı bitiriş kredi ve XP verir. Ödeme kaydı doğrudan 64 bit seed üzerinden yapılır. Yeni ayar kombinasyonu ikinci ödül getirmez. Kayıt bozuksa veya ödeme listesi 100.000 farklı seed'e ulaştıysa ödeme durur. Yerel kaydı dışarıdan değiştirmeye karşı sunucu denetimi yoktur.

Bu mod hikâye yıldızlarına yazmaz. Kariyer görevlerinin tekrar ödül üretmemesi için ayrı ödemeyi Progression ve Career üzerinden yapar. Mevcut yıldız ve oyuncu kayıtları silinmez. M haritası operasyonda raster araziyi, hedef ve tahliyeyi gösterir. Haritaya tıklama ile ışınlanma operasyonlarda kapalıdır. Etkileşim için E kullanılır. Belge güneydeki açık girişten, fotoğraf işaret dürbünde ortalanarak alınır. NPC korumada kaynağın çevresinde kalan saldırganlar tehdit oluşturur. Mevzi savunması süreli bir görevdir.

## 9 — Optimizasyon, test ve kalan doğrulama

- Dört boyutta 1.000 farklı seed. Nihai turda sıfır hata, 70 ek deneme. Her testte ayarlar dosyaya yazıldı, okundu, dünya yeniden üretildi ve iki 64 bit düzen özeti karşılaştırıldı. Hatalı spawn ve kopya parsel enjekte edildi. Tools/Operations/Results.txt sonuçları gösterir.
- Sayısal seed, NFC UTF-8 metin, FNV-1a, SplitMix64 ve 9 ayrı akış kullanılır. Ayarların tümü sürüm ve hata kontrolüyle paylaşım koduna dahildir. Garanti edilen kapsam düzen verisidir. Unity fizik motoru ve hareketli AI kararları aynı kareleri tekrarlamaz.
- Paylaşılan yükseklik düğümleriyle 16×16 hücrelik sektörler, kamera uzaklığıyla çizim azaltma, tekrar kullanılan modeller ve iki seviyeli bitki/kaya LOD'ları vardır. Zemin ve çarpışma ağı, temel mimari ve muhafızlar sahne açılışında eşzamanlı oluşturulur. 260 m içindeki bitki/kaya ayrıntıları 0,15 saniyelik aralıklarla, tur başına en çok 32 örnek eklenerek yüklenir. Tüm 4 km dünyasının asenkron yüklendiği varsayılmamalı. Uzak bitki ve kaya collider'ları aktif değildir.
- Mantıksal erişim testi, paylaşılan ızgarada yolu ve geçilebilir hücreleri tarar. Fizik motoru kapsül testi yerine geçmez. Şehirler sınırlı sayıda modüler parselden oluşur. Köprüler geçilebilir tabliyedir. Tüneller ve mağaralar yerel çevre modelleridir. Bir yeraltı ağı, tren trafiği ve yüzme sistemi yoktur.
- Dokuz ayrı dışa aktarım ve 482951 için Blender 4.3.2 kuş bakışı üretildi. Blender kamera kompozisyonu ve dekoratif bitki dağılımı temsili, yükseklik, yollar ve bina merkezleri C# verisidir. Operasyonlar.html aynı verilerle çalışan çevrimdışı atlastır.
- Unity Editor, Play Mode, URP gölgeleri, aktör çarpışmaları, konvoy geçişi, NPC takibi, mobil performans ve GPU instancing sayıları bu ortamda ölçülmedi. Test Runner içinde Operations.Edit ve Debrief.Play kontrolleri bulunur.

## 10 — V2 yeniden doğrulama
- `Verify.cs` artık bağımsız parçalara bölünebiliyor ve iç mekânları ile şelaleleri de denetliyor. 1.000 tohum, dört boyut, dokuz biyom, 13 görev seçeneği: **0 hata**, 80 ek deneme, en uzun üretim 331 ms. 5.163 şelale düşüşünün hiçbiri havada bitmedi; suyu açık haritalardan 3'ünde uygun yamaç yok.
- V1 özeti `214EB9A6820C87C1` ve varsayılan V2 özeti `0E195C96407E5F8F` değişmedi. Eski paylaşım kodları aynı haritayı verir.
- `Tools/Operations/Operasyonlar.html` dokuz biyomun haritasını tek dosyada, çevrimdışı ve telefonda gösterir. `Export.cs` + `atlas.py` ile yeniden üretilir.
- Menü denetlendi: 15 dünya ayarı, tohum, başlangıç yakıtı ve çevre kalitesi; rastgele ayar, yapıştır, kopyala, favori ve son oynananlar bağlı.
- Kasabalar hâlâ iki ila dört binalık kümelerdir ve ara yollar ızgara köşeleriyle döner. Bunu değiştirmek var olan kodların haritasını değiştireceği için yeni bir üretici sürümü gerektirir.
