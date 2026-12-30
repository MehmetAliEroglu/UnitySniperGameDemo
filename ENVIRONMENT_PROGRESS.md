# Living World

## Poligon hata düzeltmesi

RangeDirector askerleri dünya kökünün altına ekliyor. HighlandsStream bu kökte LateUpdate ile ağaçları ve çalıları çiziyor. EnemyHealth ölümde üst nesnelerdeki MonoBehaviour ve NavMeshAgent bileşenlerini kapatıyordu. Üç SoldierFactory yolu da EnemyHealth'i askerin köküne koyuyor. Kapatma artık o aktörün kendi hiyerarşisiyle sınırlı. DeathIsolationTests, varsa gerçek HighlandsStream ve ayrıca başka bir üst nesne bileşeniyle bu sınırı denetliyor. Unity Play Mode bu ortamda yok.

## 1 · Arazi
Yeni dünya kodu V2. V1 için önceki arazi, içerik, kod ve görev kimliği korunuyor. 1 km sonbahar varsayılanı 482951. Alan bükme ve çok oktavlı gürültünün üzerine çok ölçekli sırtlar, yedi tur yüzey akışı ve talus taşınımı eklendi. İlk testte dikleşen yollar nedeniyle geçersiz dünyalar çıktı. Yerleşim ve yol ağı artık güvenli tabanda hesaplanıyor, aşınmış arazi bu ağdan uzaklaştıkça yumuşak biçimde geri geliyor. Son denemede öncelik erişim. Bu bir akış yaklaşımı, fiziksel akışkan simülasyonu değil.
13 zemin ve üç tarla/bitki yüzeyi ile renk ve lineer XY normal, yükseklik, parlaklık atlası üretildi.

## 2 · Bitki örtüsü
Grove ve Floor katalogları Blender 4.3.2 ile ayrı süreçlerde oluşturuluyor. Ağaç, çalı, kaya, kütük, çiçek, ot ve orman tabanı grupları için dört mesh seviyesi ve kesikli yaprak atlası kullanılıyor. Ecology.Growth meşcere yoğunluğu, bakı, nem, eğim, yükseklik ve biyomu kullanır. Yollarda, yapılarda ve ayrılmış görev hücrelerinde büyük bitki yoktur.

## 3 · Su
Su yalnızca yatağa komşu üçgenlerde çizilir. Köprü altındaki görsel yüzey alçaltıldı, oyuncu ve konvoyun kullandığı fizik yüzeyi korundu. Current.shader derinlik, dalga, yağmur, sığlık köpüğü ve adım halkası kullanır. Low ve Medium sis rengini, High ve Ultra ortam yansımasını kullanır. Uygun eğim bulunduğunda bir yamaç deresi eklenir. Bu sürümde gerçek düşey şelale, kaya etrafı akış simülasyonu ve bağımsız su birikintisi geometrisi yoktur. Islak düzlüklerde parlaklık maskesi vardır. Göl, ana yatağın genişleyen bölümüdür.

## 4 · Yapılar
Village grubunda House, Flats, Farm, Mill, Depot, Station, Hangar, Arch, Cave, Chapel, Ruin, Archive, Barn, Market, Pump ve Power bulunur. Köprü ve su kulesi Street grubunda. Ortak yapı modülleriyle çatı, oluk, kepenk, balkon, kiremit, duvar tamiri, kırık sıva, cephe, havalandırma ve baca üretildi. Tesis tankı ve çiftlik çalışma tezgâhı projedeki ModelLibrary modellerini kullanır. Arch ve Cave kayadan ek geometrilerdir. Her seed her bina tipini içermez.

## 5 · İç mekânlar
Office, Store, Kitchen, Bedroom, Bath ve Lounge şablonları binaya göre seçilir. 42 m içinde kurulur, 55 m dışında havuza döner. Ayrı kapı için K, görev için E kullanılır. Arşivde hareketli kapı yoktur. Giriş korunur. Kullanılabilir alan zemin katıdır. Üst katlara çıkış, bodrum ve çatı katı dolaşımı tamamlanmadı. Her yapı tam kat planlı değildir.

## 6 · Çevre
Bahçe kümeleri, direkler, sarkık hatlar, arka bahçe çamaşırları, posta kutuları, gider, afişler, ahşap paletler, bidonlar, çit, araç enkazı, yol aşınması ve işaretler parsel türüne bağlandı. Camlar, sokak lambaları ve bidonlar mevcut IDamageable yolunu kullanır. Fizik yalnızca isabet alan küçük eşya için etkinleşir. Kilitli dünya nesneleri için ek isabet kutusu üretilmez.

## 7 · İklim
Açık, sis, kar, kum fırtınası, parçalı bulut, çiseleme, kapalı, sağanak, gök gürültülü fırtına ve tipi seçenekleri bulunur. Başlangıç hava durumu seçilebilir. Geçişler ve 30 dakikalık gün döngüsü oyun zamanına bağlıdır. Wind okunur. WeatherFX parçacıkları, dinamik gökyüzü, gece ışıkları, URP Volume, ACES, Bloom, biyom filtresi, yükseklik sisi ve görüş açısıyla hafifleyen uzak sis uygulandı. Bulut gölgesi ve ışık huzmeleri shader yaklaşımıdır. Hacimsel ışık hesaplanmaz. AmbienceDirector üzerinde çalışacak dört yeni gürültü temelli ses dosyası üretildi. Var olan rüzgâr, kuş ve böcek sesleri korunur.

## 8 · Yaşam ve etkileşim
Wild kataloğunda geyik, tavşan, kuş, karga, kelebek, böcek ve balık var. Yaban hayatı dekoratiftir. Kanat ve bacak hareketleri verteks hareketine, dolaşma ve kısa ürkme davranışları konuma dayanır. İskelet animasyonu veya gelişmiş hayvan AI yoktur. Kuşların tüneme noktası ağaç, kelebeklerin odağı çiçektir. Kar ve ıslak toprak izleri 44 adetle sınırlıdır. Su halkası son adımı izler. Rüzgâr yaprak, çimen, bayrak, perde ve tabela hareketinde kullanılır.

## 9 · Seed ve görevler
V1 referansının özeti 214EB9A6820C87C1 olarak korundu. Varsayılan V2 dünyası OP-V2-482951-AQEFBAYFBQUAAQEIBQIA-B9123B5D, yerleşim özeti 0E195C96407E5F8F. Bu seed 1 km sonbahar ormanı, sekiz muhafız ve arşiv görevi kullanır. C# dışa aktarımı Reference.json içinde. Görev sistemi, roller, hasar, silah ve hikâye içerikleri korunur. Kalite seçimi seed verisine girmez.

## 10 · Doğrulama ve sınırlar
- Blender 4.3.2 ile altı kaynak grup üretildi. 139 katalog girdisinin 556 mesh nesnesi FBX'ten yeniden açıldı. Her grup için UV sınırları, sonlu koordinatlar, malzeme varlığı ve eksen işaretçileri kontrol edildi. Grup JSON dosyaları üçgen sayılarını içerir. Bazı küçük modeller aynı geometriyi birden çok seviyede kullanır.
- On Cycles görüntüsü alındı. İlk orman kamerası, dürbün maskesi, kaya aralığı, cepheler ve tavandan görünen baca düzeltildi. Görseller C# yerleşimindeki meshlerden alınır. Kamera dışındaki ayrıntılar kırpılır. Işık, su ve zemin Blender'a özeldir. Unity sonucu değildir. Bazı yamaçlar sert, iç mekân aydınlatmasında örnekleme gürültüsü mevcut. Tüm birleşimlerde fiziksel çakışma ve animasyon kontrolü yapılmadı.
- Tools/Operations/Verify.cs, 1.000 seed ve her birinin ikinci üretiminde sıfır hata verdi. Toplam 80 ek geçiş kullanıldı. Ayrıntılar Seeds.txt içinde. Verify.cs ayrıca 13 çift dünyayı farklı hava ayarlarında kontrol etti. Tur başına 1.438.140 örnek ve aynı yerleşim sonuçları Scatter.txt içinde.
- 8 × 8 hücrelik bitki grupları arka planda hazırlanır. Ana iş parçacığında yakın çarpıştırıcılar, örneklenmiş çizim, ayrıntı mesafeleri ve 4x–20x FOV hesabı kullanılır. Temel arazi ağları 16 × 16 bölümler halinde ilk yüklemede kurulur ve mesafeye göre çizimden çıkarılır. Geometri ve fizik verisinin tamamı bellekten çıkarılmaz. Sadece yoğun çevre detayları ve iç mekânlar kademeli yüklenir. Dört grafik profili Operations ekranından seçilir.
- Unity Editor ve hedef donanım yok. C# söz dizimi tarandı. Unity derlemesi, shader varyantları, Play Mode, kapı açılımı, fizik, ışıklar, dürbünde görüntü, poligon davranışı, kare süresi ve VRAM doğrulanmadı. 60 FPS garantisi verilmez.

## Kurulum ve yerel kabul testi
Tam proje paketini ayrı bir klasöre açın. Operations tam sürümüne zaten sahipseniz güncelleme paketini aynı proje klasörüyle birleştirebilirsiniz. Mevcut yerel düzenlemelerinizi önce karşılaştırın. Poligon düzeltmesi iki pakette de bulunur.
1. Unity 6000.3.22f1 ile açın. Tools > Sniper Game > Validate Living World ile 556 mesh, yüzey, ses, lens ve seed kontrollerini çalıştırın. Materyaller çalışma anında bağlanır.
2. Test Runner içinde Edit Mode EcologyTests ve LayoutTests, Play Mode DeathIsolationTests çalıştırın. Poligonda ilk askeri ve art arda birkaç askeri vurduktan sonra HighlandsStream bileşeninin etkin kaldığını ve bitkilerin çizildiğini kontrol edin.
3. Procedural Operations ekranında yukarıdaki V2 kodunu yapıştırıp önizleme üretin. Arşiv ve tahliye rotasını deneyin. Aynı kodu farklı kalite profillerinde ve 4x, 8x, 12x, 20x büyütmede karşılaştırın.
4. Dört kilometrelik haritada Unity Profiler ile CPU, GPU, GC, VRAM ve ilk yükleme süresini ölçün. C# seed üretim süresi kare süresi değildir.
