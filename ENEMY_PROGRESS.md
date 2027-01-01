# Kuzgun Birliği · düşman görselleri

## 1. Sistem incelemesi
Mevcut feature/weapon-expansion çalışma ağacı ve önceki değişiklikler korundu. Blender 4.3.2 ile üç eski FBX açıldı. ArtSource/Characters/legacy.json dosyasında kemik ağacı, mesh ve eylemler bulunuyor. Soldier_Male ve BlueSoldier_Male 1510, Suit_Male 3284 poligon. Hips, Abdomen, Torso, Neck, Head, UpperArm, LowerArm, Fist, UpperLeg, LowerLeg ve Foot adları Ragdoll ve SoldierFactory için önemli. Eski ayaklar ana kemiğin bağımsız çocukları. Yeni iskelette eklem zinciri ve parmaklar olacak.

SoldierAnimator mevcut grafikte Walk hızlandırıyor, Shoot_OneHanded ve SitDown kullanıyor. SoldierBrain.Tactics rolü çatışmada dinamik atıyor. Kozmetik izci bu atamayı değiştirmeyecek. EnemyHealth, baş etiketi ve Ragdoll'un 11 fizik parçası korunacak. ModelLibrary eski kaynakları yüklemeyi sürdürecek.

Sniper mevcut SoldierSpawn.sniper → Setup → MakeSniper → UpdateSniperCombat zincirinde. Çöl çatı (19, 5.1, 134), liman (5.3, 7.8, 131.2), gece doğu kulesi (42, topY, 93). SurvivalDirector üçüncü dalgadan itibaren en çok üç gözcü, RangeDirector seçime bağlı nişancı oluşturuyor. Diğer görevlerde yeni spawn eklenmedi. Özel görüntüler aynı IsSniper, ScopeGlint ve iki saniyelik nişan akışına bağlanacak. Mevcut 55 hasar, 320 m atış menzili ve 70 derece görüş açısı korunuyor.

## 2. Anatomik temel
Kuzgun için cm cinsinden T pozunda kesitler ve organa özgü yüzey halkaları oluşturuldu. Üst gövde, dirsek, diz, ayak bileği ve el bileğine ek halkalar yerleştirildi. Profil interpolasyonu, elmacık kemikleri, kaş, göz küreleri, kapaklar, burun, dudak, çene ve kulaklar Blender meshleri olarak üretildi. Her elde beş parmak ve 15 parmak kemiği var.

## 3. Rifleman
İlk T pozu ve yüz yakın çekimi incelendi. Kapak kenarları yüz profilinin derinliğine bağlandı. Yelek bağlantıları, çizme halkaları, taşıma kayışları ve dikişler eklendi. Kaynak modelde 38.062 üçgen var. Eski model geometrisi kullanılmadı.

## 4. Materyal ve donanım
Sekiz palet için ana kumaş ve ekipman renk atlasları, maskeler ve detay dokuları üretildi. Ana yüzey 2048², ekipman 1024², detay normali ve kesikli file 512². Atlas hücreleri birden çok parçada bilinçli olarak tekrar kullanılıyor.

## 5. İskelet ve deformasyon
53 kemikli ortak iskelet ve analitik iki segmentli IK kuruldu. Koşma, yürüme, yüzüstü ve çömelme denemeleri alındı. Denetim betiği pozu değiştirip seçilmiş yüzeylerde kenar uzama ve sıkışmasını ölçüyor. İlk testte sadeleştirilmiş modellerde FBX içe aktarıcısının elediği üst üste yüzler görüldü. Dışa aktarım öncesi temizlik eklendi.

## 6. Özel nişancı
Standart nişancının kapüşon açıklığı, yüz boyası, üç boyutlu parçalı kumaşı, ağ örgüsü, eldiveni, botu ve sarılı aksesuarları ortak gövde üzerinde üretildi. İlk ikilinin aynı ışık ve kamera açısıyla deneme renderları incelendi. Yüz açıklığı genişletildi ve omuzlardaki lif yoğunluğu artırıldı.

## 7. Animasyon
Actions.blend ve Kuzgun.fbx içinde 30 fps olarak örneklenmiş 36 hareket üretildi. Blender geri okumasında adları ve kare sayıları doğrulandı. Yürüme, koşu ve sprint ayrı hareketler. Nişancı için gözlem, yüzüstü, nişan, şarjör ve duruş hareketleri mevcut. EliteObservation ve MasterObservation varyantlara ait.

## 8. Optimizasyon
Dokuz donanımın her biri tek tek üretildi. Scout ve Commander için ek kumaş ve ekipman ayrıntıları işlendi. Dört seviye de geri aktarıldı. Ayrı modüller Equipment ve Heads altında, oyun sürümleri Enemies altında. Seasonal.fbx içindeki sekiz farklı ek süs kontrol edildi. Sadece en yüksek nişancı seviyesine haritaya bağlı olarak 300–1400 üçgen ekleniyor. Orta seviyede Scrim alfa kesimi var.

## 9. Unity bütünleştirmesi

- SoldierFactory, kuruluysa Resources/Kuzgun/Built altındaki hazır görünümü alıyor. Görsel algoritma rastgele sayı üreticisi kullanmıyor. Sniper dalına yalnızca spawn.sniper ile giriliyor. Çöldeki çatı Standard, limandaki konteyner Elite, gece kulesi Master olarak eşleniyor. Diğer nişancılarda konuma göre seçim var. Gece ve limanda tema önceliği var. VIP için Commander, hayatta kalma hücumunun zırhlı askeri için Heavy kullanılıyor. Scout ve Elite kozmetik seçimler. Flanker taktiği oyun sırasında değişebildiği için sınıfa sabitlenmedi.
- Kod, mevcut Ragdoll.Build ile iki kutu, baş küresi ve sekiz uzuv kapsülü kuruyor. Baş boyutu Head ve Head_end kemiklerinden hesaplanıyor. Hiçbir yaprak, telsiz veya çantaya isabet kutusu eklenmiyor. Eski karakterlerin baş uyarlaması korunuyor. Eski ve yeni vücut oranları farklı olduğu için hacimlerin ve göz noktasının bire bir eşleştiği varsayılmamalı.
- Playables grafiği yeni modellerde en çok iki hareketi karıştırıyor. Koşu, sprint ve çömelme ayrı klipler. Hareket, siper, alarm, isabet ve ateş mevcut durumlarla tetikleniyor. Nişancı AI normalde sabit ve ayakta. Yüzüstü hareketi, şarjör değişimi ve özel geçişler için SoldierAnimator.PlayVisual kullanılabilir. Yeni oynanış kararı veya bekleme süresi eklenmedi. DeathToRagdoll klibi sunum için mevcut. Normal ölümde fizik hemen başlıyor.
- Generic klipler, bağımsız Grip kemik izini koruyor. Kurulum aracı ayrıca Humanoid Avatar oluşturmayı deniyor. Başarısız olursa konsolda uyarı veriyor. Kumaş şeritleri kemiklere bağlı, canlı bez simülasyonu yok.
- LODGroup normal görüşte kamera izdüşümüne göre seçim yapıyor. Ana kamera 32 derecenin altındayken karakterin kadrajdaki yüksekliği ayrıca hesaplanıyor. Ekranın yaklaşık %4,5'ini kaplayan hedef LOD0, %1,8'ini kaplayan hedef LOD1 kullanıyor. Geri dönüş eşikleri geçiş titreşimini azaltıyor. Canlı isabet kutularının güncellenmesi için animator kamera dışındayken de çalışıyor. Bu CPU maliyeti Unity Profiler'da kontrol edilmeli.

### Unity 6 kurulumu

1. Projeyi açıp FBX ve URP materyallerinin içe aktarılmasını bekle. Play Mode kapalıyken **Tools > Sniper Game > Setup Enemy Characters** komutunu çalıştır.
2. Kurulum, kliplerin kemik yollarını, rol eşleştirmesini, sekiz materyal setini, poz yüksekliklerini ve geçici kopyadaki 11 collider ile 10 eklemi denetleyecek. Prefablar Assets/_Game/Characters/Prefabs/Resources/Kuzgun/Built içine yazılacak. Sahneye elle asker eklemek gerekmiyor. Mevcut fabrika görev başında üretecek.
3. Eski kayıtla çöl, liman, gece, hayatta kalma ve poligon modlarında test et. Baş etiketini, görüş hattını, namlu konumunu, dürbün LOD geçişlerini, cesetten ayrılan silahı ve görev hedef sayısını eski modelle karşılaştır. Menü önizlemesini de kontrol et.
4. Editor oturumunda eski görünüme dönmek için **Tools > Sniper Game > Use Legacy Enemies** seçeneğini açıp görevi yeniden başlat. Koddan bir sonraki oluşturma öncesi `KuzgunVisual.UseLegacy = true;` ayarlanabilir. Hazır prefab yoksa eski model yolu otomatik kullanılıyor.

## 10. Doğrulama

Bütün karakterler Blender'da sırayla açıldı. Komutan ve izcide kullanılmayan dirsek ve bağlantı parçaları ile nişancıların boş kask düğümleri kaldırıldı. FBX kontrolünde 53 kemikli bağlama pozu, skinned mesh, UV, normal, materyal ve ağırlıklar incelendi. Dokuz oyun modelinde eksik veya normalleştirilmemiş ağırlık, sıfır alanlı üçgen ya da çökmüş UV üçgeni bulunmadı. Deformasyon verileri *.audit.json dosyalarında. Özellikle omuz ve dirsekte hızlı poz değişimlerinde kumaş sıkışması görülebilir.

Kadro tablolarında silah uçlarını kesen kadraj ve ilk eski model karşılaştırması düzeltildi. Eski model Quaternius Soldier_Male, CC0. Yeni geometri bağımsız üretildi. Eldeki gerçek Blender çıktılarından iki kısa H.264 video hazırlandı. Bunlar 12 kare/sn önizleme, oyun performansı ölçümü değil. Kaynak poz renderları ve videoların bir bölümü son UV düzeltmesinden önce alındı. Yeniden alınan sınıf karşılaştırmaları ve Master Sniper oyun FBX'i son geometriyi gösteriyor.

### Sınırlar

Bulutta Unity Editor ve C# derleyicisi bulunmuyor. C# sözdizimi denetlendi. Prefab, Humanoid doğrulaması, gerçek Play Mode, URP görüntüsü, yapay zekâ görüşü, fizik, çatışma dengesi, performans ve farklı donanım kombinasyonlarının bütün hareketlerdeki kesişmeleri test edilmedi. Bu paket profesyonel sanat ve animasyon incelemesinin yerine geçmez. Özellikle gözler, parmak teması, bez deformasyonu ve zemin teması yakından incelenmeli.

### Son ölçümler

Oyun FBX'lerinde LOD0 yüzeyinin iki asal UV ölçeği arasında 10 kattan büyük fark olan üçgen sayısı 54217 iken düzeltmelerden sonra 5938 oldu. Ara sürümde 1.215 üçgen eşiği aşıyordu. Ancak 27 mesh için hesaplanan UV gerilme medyanlarının ortanca değeri 3,97 idi. Son sürümde doğru hücre en-boy oranıyla bu değer 1,04 oldu. 1 değeri iki yönde eşit ölçeği gösterir. Genel doku ölçeğini iyileştiren son sürüm tercih edildi. Kapaklarda, küçük bileşenlerde ve kumaş uçlarında kalan gerilmeler olabilir.

| Donanım | LOD0 | LOD1 | LOD2 | LOD3 |
| --- | ---: | ---: | ---: | ---: |
| Rifleman | 38062 | 20567 | 7888 | 2102 |
| Sniper | 44568 | 22977 | 9109 | 2459 |
| Elite | 40448 | 20566 | 7885 | 2080 |
| Heavy | 41504 | 20557 | 7829 | 2055 |
| Scout | 37534 | 20576 | 7899 | 2152 |
| Commander | 36126 | 20635 | 7976 | 2209 |
| Operations | 40816 | 20566 | 7883 | 2074 |
| EliteSniper | 48316 | 22978 | 9093 | 2458 |
| MasterSniper | 50696 | 22977 | 9102 | 2453 |

Bu sayılar silahı içeriyor. Nişancıların LOD0 iklim parçası ayrıca ekleniyor. En yüksek toplam Master Sniper ve sonbahar parçasıyla 52.096 üçgen.

Blender'da 29 model dosyasının tamamı ve hareket FBX'i yeniden açıldı. Master Sniper üzerinde hareket dosyasının bağlama matrisi karşılaştırıldı ve 36 hareketin her birinden örnek alındı. Yeni Studio.blend dosyası kaydedilip yeniden açılarak 36 hareket, etkin SniperAim ve paketli dokular kontrol edildi. Tekrar üretim komutları ArtSource/Characters/README.md içinde.

Unity tarafındaki C# sözdizimi, yeni GUID'lerin benzersizliği, URP doku bağlantıları ve klip listeleri dosya düzeyinde denetlendi. Kurulum aracının içindeki testler ancak Unity'de çalıştırılabilir.
