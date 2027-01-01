# Living World

## Poligon hata düzeltmesi

RangeDirector askerleri dünya kökünün altına ekliyor. HighlandsStream bu kökte LateUpdate ile ağaçları ve çalıları çiziyor. EnemyHealth ölümde üst nesnelerdeki MonoBehaviour ve NavMeshAgent bileşenlerini kapatıyordu. Üç SoldierFactory yolu da EnemyHealth'i askerin köküne koyuyor. Kapatma artık o aktörün kendi hiyerarşisiyle sınırlı. DeathIsolationTests, varsa gerçek HighlandsStream ve ayrıca başka bir üst nesne bileşeniyle bu sınırı denetliyor. Unity Play Mode bu ortamda yok.

## 1 · Arazi
Yeni dünya kodu V2. V1 için önceki arazi, içerik, kod ve görev kimliği korunuyor. 1 km sonbahar varsayılanı 482951. Alan bükme ve çok oktavlı gürültünün üzerine çok ölçekli sırtlar, yedi tur yüzey akışı ve talus taşınımı eklendi. İlk testte dikleşen yollar nedeniyle geçersiz dünyalar çıktı. Yerleşim ve yol ağı artık güvenli tabanda hesaplanıyor, aşınmış arazi bu ağdan uzaklaştıkça yumuşak biçimde geri geliyor. Son denemede öncelik erişim. Bu bir akış yaklaşımı, fiziksel akışkan simülasyonu değil.
38 yüzey 1024 px döşenebilir doku olarak yeniden üretildi (renk + normal + yükseklik, `skins.py`). Oyun bunları açılışta iki Texture2DArray'e kopyalar. `Terrain.shader` biyoma göre dört zemin, kaya, tarla, çakıl, toprak yol ve asfaltı yükseklik karışımıyla birleştirir; High ve Ultra'da döşeme tekrarı iki kaydırılmış örnekle kırılır, uçurumlar üç eksenli izdüşüm ve eğik tabaka tonu alır, yağmurda çukurlarda su birikir. Eski tek atlaslar kaldırıldı.

## 2 · Bitki örtüsü
Bitki kataloğu yeniden modellendi: 15 ağaç, 12 çalı, 20 kaya, 15 ot, 10 çiçek, 8 devrik gövde, 8 kütük, mantar, sarmaşık, yosun, yaprak döküntüsü, dal ve çakıl. 4×4 yaprak atlası ışık geçirgenliği taşır. Uzak ağaçlar sekiz yönden boyanmış tek dörtgendir ve yönünü gölgelendirici seçer. `Ecology.Growth` yerleşimi değişmedi; kalite ayarı yalnızca aradaki görsel otun sıklığını değiştirir. Rüzgâr gövdeyi, dalı ve yaprağı ayrı büker, oyuncunun çevresindeki ot aralanır. Kayaların üstünü biyoma göre yosun kaplar.

## 3 · Su
Nehir yüzeyi yatağın köşelerini izler ve akış yönünü köşe renginde taşır. `Current.shader` derinliğe göre soğuran su rengi, kırılma, yansıma, kıyı ve taş köpüğü, yağmur ve adım halkaları hesaplar. Akıntı, kameraya en yakın 16 taşın çevresinden dolanır.

Yeni: `Land.Falls` nehir kıyısındaki dik bir yamaçta kademeli şelale kurar. Her düşüşün balistik eğrisi zemine değer, taşlar dudağı ve havuzu taşır. Hesap yalnızca tohuma bağlıdır. Denenen 13 haritanın hepsinde 2 ile 10 arası düşüş çıktı ve hiçbiri havada bitmedi.

## 4 · Yapılar
16 yapı ve 20 cadde parçası yeniden modellendi: gerçek duvar kalınlığı, açılı pencere boşlukları, katlar, merdivenler, bodrumlar, çatı katı, oluk, baca, kepenk ve cephe ayrıntıları. Her yapının dört ayrıntı seviyesi ve ayrı çarpışma mesh'i var. Bodrumlu yapıların altında arazi temel duvarının içine kadar kesilir.

## 5 · İç mekânlar
15 döşeli oda modülü var: iki salon-mutfak, dükkân, ofis, atölye, ibadethane, koğuş, santral, yatak odaları, banyo, üst ofis, depo, çatı katı, kiler, sığınak. `Land.Interior` her binanın her katına tohumdan bir oda seçer. Eşyanın duvar, kapı ve yürüme yoluyla çakışması üretim sırasında denetlenir: 0 sorun. `windows.py` her oda ile her binanın pencerelerini karşılaştırır; başta 30 çakışma çıktı, eşyalar taşındı, kalan üçü pencerenin altına en çok %22 giren tezgâh üstü ayrıntılardır. Odalar dürbünle bakıldığında da çizilir, çarpışmaları 42 m içinde açılır.

## 6 · Çevre
Bahçe kümeleri, direkler, sarkık hatlar, arka bahçe çamaşırları, posta kutuları, gider, afişler, ahşap paletler, bidonlar, çit, araç enkazı, yol aşınması ve işaretler parsel türüne bağlandı. Camlar, sokak lambaları ve bidonlar mevcut IDamageable yolunu kullanır. Fizik yalnızca isabet alan küçük eşya için etkinleşir. Kilitli dünya nesneleri için ek isabet kutusu üretilmez.

## 7 · İklim
Açık, sis, kar, kum fırtınası, parçalı bulut, çiseleme, kapalı, sağanak, gök gürültülü fırtına ve tipi seçenekleri bulunur. Başlangıç hava durumu seçilebilir. Geçişler ve 30 dakikalık gün döngüsü oyun zamanına bağlıdır. Wind okunur. WeatherFX parçacıkları, dinamik gökyüzü, gece ışıkları, URP Volume, ACES, Bloom, biyom filtresi, yükseklik sisi ve görüş açısıyla hafifleyen uzak sis uygulandı. Bulut gölgesi ve ışık huzmeleri shader yaklaşımıdır. Hacimsel ışık hesaplanmaz. AmbienceDirector üzerinde çalışacak dört yeni gürültü temelli ses dosyası üretildi. Var olan rüzgâr, kuş ve böcek sesleri korunur.

## 8 · Yaşam ve etkileşim
Wild kataloğunda geyik, tavşan, kuş, karga, kelebek, böcek ve balık var. Yaban hayatı dekoratiftir. Kanat ve bacak hareketleri verteks hareketine, dolaşma ve kısa ürkme davranışları konuma dayanır. İskelet animasyonu veya gelişmiş hayvan AI yoktur. Kuşların tüneme noktası ağaç, kelebeklerin odağı çiçektir. Kar ve ıslak toprak izleri 44 adetle sınırlıdır. Su halkası son adımı izler. Rüzgâr yaprak, çimen, bayrak, perde ve tabela hareketinde kullanılır.

## 9 · Seed ve görevler
V1 referansının özeti 214EB9A6820C87C1 olarak korundu. Varsayılan V2 dünyası OP-V2-482951-AQEFBAYFBQUAAQEIBQIA-B9123B5D, yerleşim özeti 0E195C96407E5F8F. Bu seed 1 km sonbahar ormanı, sekiz muhafız ve arşiv görevi kullanır. C# dışa aktarımı Reference.json içinde. Görev sistemi, roller, hasar, silah ve hikâye içerikleri korunur. Kalite seçimi seed verisine girmez.

## 10 · Doğrulama ve sınırlar
- Blender 4.3.2 ile altı kaynak grup üretildi. 154 katalog girdisi, 616 mesh ve ayrı çarpışma mesh'leri üretildi. Her grup için UV sınırları, sonlu koordinatlar, malzeme varlığı ve eksen işaretçileri kontrol edildi. Grup JSON dosyaları üçgen sayılarını içerir. Bazı küçük modeller aynı geometriyi birden çok seviyede kullanır.
- On bir Cycles görüntüsü alındı (ArtSource/LivingWorld/Renders). İlk orman kamerası, dürbün maskesi, kaya aralığı, cepheler ve tavandan görünen baca düzeltildi. Görseller C# yerleşimindeki meshlerden alınır. Kamera dışındaki ayrıntılar kırpılır. Işık, su ve zemin Blender'a özeldir. Unity sonucu değildir. Bazı yamaçlar sert, iç mekân aydınlatmasında örnekleme gürültüsü mevcut. Tüm birleşimlerde fiziksel çakışma ve animasyon kontrolü yapılmadı.
- Tools/Operations/Verify.cs, 1.000 seed ve her birinin ikinci üretiminde sıfır hata verdi. Toplam 80 ek geçiş kullanıldı. Ayrıntılar Seeds.txt içinde. Verify.cs ayrıca 13 çift dünyayı farklı hava ayarlarında kontrol etti. Tur başına 1.438.140 örnek ve aynı yerleşim sonuçları Scatter.txt içinde.
- 8 × 8 hücrelik bitki grupları arka planda hazırlanır. Ana iş parçacığında yakın çarpıştırıcılar, örneklenmiş çizim, ayrıntı mesafeleri ve 4x–20x FOV hesabı kullanılır. Temel arazi ağları 16 × 16 bölümler halinde ilk yüklemede kurulur ve mesafeye göre çizimden çıkarılır. Geometri ve fizik verisinin tamamı bellekten çıkarılmaz. Sadece yoğun çevre detayları ve iç mekânlar kademeli yüklenir. Dört grafik profili Operations ekranından seçilir.
- Gölgelendiricilerin 22 aşaması, URP işlevlerinin yerine konmuş karşılıklarıyla glslang üzerinden derlendi: 0 hata. Bu, söz dizimi ve tür denetimidir; Unity varyantlarının yerini tutmaz.
- Unity Editor ve hedef donanım yok. C# sahte Unity arayüzleriyle derlendi: 0 hata. Unity derlemesi, shader varyantları, Play Mode, kapı açılımı, fizik, ışıklar, dürbünde görüntü, poligon davranışı, kare süresi ve VRAM doğrulanmadı. 60 FPS garantisi verilmez.

## 11 · Hikâye haritaları: Kar Vadisi
Eski haritalar tek tek yeni görünüme taşınıyor. İlki Kar Vadisi (`level_3`); diğerleri eski görünümünde.

- Yerleşim kodu aynı: `WorldBuilder.Snow` aynı tohumla aynı sayıları çeker, asker, devriye, siper ve nişan noktaları değişmez. `WorldKit` parçaları `LivingStage` katmanına verir, o da yeni modeli aynı yere koyar.
- Arazi: `StageLand.cs` kar, patika, donmuş dere ve oyun alanını çevreleyen gerçek dağları üretir. Dere eski ağaçların ve kayaların arasından geçecek biçimde çizildi.
- Modeller (`alpine.py`, 185 mesh): yedi kütük ev ve iç mekânları, karlı köknarlar, kayalar, kum torbası siperi, kızak, köprü, telsiz direği, kamp ateşi. Evlerin kapısı K ile açılır.
- Hava: kar yağışı, ufka karışan sis (yoğunluk 0,0055 yerine 0,0042, yani biraz daha uzak görüş) ve hafif rüzgâr. Evin içinde kar durur.
- Bu haritada araç yok; alan araç için dar.
- Yeni görünüm kurulurken hata çıkarsa aynı harita eski parçalarla kurulur ve oturum boyunca öyle kalır.

Denetim: `Tools/Stage` gerçek harita kodunu Unity olmadan iki kez, eski ve yeni görünümle çalıştırır ve karşılaştırır.
`blender -b --python Tools/Stage/dump.py -- models.json`, ardından `dotnet run -c Release --project Tools/Stage/Stage.csproj -- models.json <çıktı> 3`
Sonuç: 228 parça aynı sırada ve yatayda 0,0000 m kaymayla; 3.660 görüş ışınının %98,2'si aynı, 4'ü kapandı (bir köknar), 63'ü açıldı; rota zeminleri −0,07 ile +0,10 m arasında farklı; 307 noktada asker kapsülüne yer var ya da eskisiyle aynı. Kamera başına 284 bin ile 868 bin üçgen; en yükseği dürbün.
Önce/sonra görüntüleri `stage.py` ile, oyun kodunun yazdığı çizim listesinden Cycles'ta alındı. Işık ve sis Blender'ındır.
Sınır: Unity Editor'da açılmadı. Gölgelendirici derlemesi, Play Mode, kapı etkileşimi, asker davranışı ve kare süresi denenmedi.

## Kurulum ve yerel kabul testi
Tam proje paketini ayrı bir klasöre açın. Operations tam sürümüne zaten sahipseniz güncelleme paketini aynı proje klasörüyle birleştirebilirsiniz. Mevcut yerel düzenlemelerinizi önce karşılaştırın. Poligon düzeltmesi iki pakette de bulunur.
1. Unity 6000.3.22f1 ile açın. Tools > Sniper Game > Validate Living World ile 616 mesh, yüzey, ses, lens ve seed kontrollerini çalıştırın. Materyaller çalışma anında bağlanır.
2. Test Runner içinde Edit Mode EcologyTests ve LayoutTests, Play Mode DeathIsolationTests çalıştırın. Poligonda ilk askeri ve art arda birkaç askeri vurduktan sonra HighlandsStream bileşeninin etkin kaldığını ve bitkilerin çizildiğini kontrol edin.
3. Procedural Operations ekranında yukarıdaki V2 kodunu yapıştırıp önizleme üretin. Arşiv ve tahliye rotasını deneyin. Aynı kodu farklı kalite profillerinde ve 4x, 8x, 12x, 20x büyütmede karşılaştırın.
4. Dört kilometrelik haritada Unity Profiler ile CPU, GPU, GC, VRAM ve ilk yükleme süresini ölçün. C# seed üretim süresi kare süresi değildir.
