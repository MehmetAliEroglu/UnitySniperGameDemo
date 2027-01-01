# Dünya Kurucu

Kendi dünyanı kurman için parça havuzu ve düzenleme araçları. Yolları uzatıp birleştirebilir, dağ ve ova yerleştirebilir, bina, siper, nişancı yuvası, araç ve asker koyup **Play**'e basarak oynayabilirsin.

## Başlangıç

1. Projeyi Unity'de aç ve içe aktarmanın bitmesini bekle. Parça havuzu ilk açılışta kendiliğinden üretilir (`Assets/_Game/WorldKit/Prefabs`). Üretilmezse: **Tools > Sniper Game > Dünya Kurucu > Parça havuzunu yeniden üret**.
2. **Tools > Sniper Game > Dünya Kurucu > Pencereyi aç** (Ctrl+Shift+K).
3. **Dünya** sekmesinde **Örnek dünya** ya da **Boş dünya** düğmesine bas, sahneye bir ad ver. Alışmak için örnek dünya ile başla; içindeki her şey değiştirilebilir.

## Parça koymak

- Parçaya tıkla, sonra sahneye tıkla. Sürükleyip bırakmak da olur.
- **Q / E** döndürür (Shift ile ince ayar), **Shift+tık** aynı parçadan koymaya devam eder, **Esc** bırakır.
- Parçalar araziye kendiliğinden oturur. Çatıya ya da havaya koymak için Inspector'da **Zemine Otur** seçeneğini kapat ya da **Yükseklik** ver.
- Evler altlarındaki zemini düzler. Kapıları **K** ile açılır, içlerine girilir.
- Kendi düzenini (örneğin dolu bir karakol) bir grupta topla, grubu seç, **Seçileni parça yap** de. "Benim parçalarım" bölümüne eklenir.

| Bölüm | İçinde ne var |
|---|---|
| Yol ve hat | asfalt, dört şeritli yol, parke, toprak yol, patika, demiryolu, nehir, siper, çit, duvar, bariyer, dikenli tel, kum torbası hattı, elektrik hattı |
| Arazi şekilleri | dağ, sıradağ, tepe, yayla, ova, vadi, göl yatağı, krater, uçurum, kumullar |
| Binalar | ev, çiftlik, apartman, dükkân, kilise, istasyon, depo, hangar, dağ evleri, yıkıklar |
| Cephe | kum torbası, mevzi, tahkimat, tank engeli, havan, top, çadır, projektör, mayın tabelası, moloz |
| Nişancı yuvaları | gizlenek, ağ örtülü yuva, kule, platform, çatı, enkaz, siper mazgalı, atış matı |
| Araçlar | **sürülebilir** Ranger, Titan, Nomad, Vortex ve Falcon; yakıt ve tamir noktası, bidon, tamir çantası; sahne aracı olarak kamyon, arızalı ve yanmış kamyon, tank, hurda, sökülmüş teker, kriko, fren izi, yağ, döküntü |
| Eşya ve tabela | üçgen, koni, trafik tabelaları, lamba, varil, bank, palet |
| Doğa | orman, çalılık ve kayalık alanları; tek tek ağaç, çam, kaya, kütük |
| Askerler | nöbetçi, devriye, keskin nişancı, komutan; tamir eden, gözeten, dürbünle bakan, oturan, konuşan |
| İşaretler | oyuncu başlangıcı, kaçış noktası, siper noktası, ateş, duman |
| Hazır sahneler | kaza ve araç tamiri, kontrol noktası, siper hattı, topçu ve havan mevzisi, nişancı pususu, köy devriyesi, savaş alanı |

## Yol çizmek, uzatmak, birleştirmek

- **Çizmek:** yol türünü seç, sahnede sırayla tıkla, **Enter** ile bitir. İlk noktaya dönersen halka olur.
- **Uzatmak:** yolu seç, ucundaki mavi oka tıkla ve çizmeye devam et. Aynı tür yolun ucundan çizmeye başlamak da onu uzatır.
- **Birleştirmek:** noktayı başka bir yola yaklaştır. Halka yeşil olunca yapışır ve kavşak kendiliğinden oluşur. Kesişen yollar da kavşak olur. **Ctrl** yapışmayı kapatır.
- **Düzenlemek:** sarı noktaları sürükle. **+** araya nokta ekler, **Delete** seçili noktayı siler. Gri küp bütün yolu taşır.
- **Köprü:** nehrin üstünden geçen yol köprü olur. Elle yapmak için noktayı seç, **Sonrası köprü** de. Yeşil ok noktanın yüksekliğini değiştirir.
- İki yolu seçip **tek hat yap**, seçili noktadan **böl** düğmeleri Inspector'dadır.

Çit, siper, nehir ve elektrik hattı da aynı biçimde çizilir.

## Dağ, ova ve fırça

- Arazi şeklini koyduktan sonra küpler eni ve boyu, yeşil ok yüksekliği değiştirir. "Başka bir biçim dene" aynı boyda yeni bir dağ verir.
- **Arazi fırçası** sekmesi: yükselt, alçalt, düzle, yumuşat, çamur, tarla, toprak iz. `[` ve `]` yarıçapı, **Shift** ters yönü verir.

## Asker ve görev

- **Devriye:** askeri seç, **Rotaya nokta ekle** de, turuncu noktaları sürükle. Ctrl+tık siler.
- **Görevli** askerler (tamir, dürbün, sohbet) seni fark edene ya da alarm çalana kadar işini yapar, sonra savaşır.
- **Dünya** sekmesinde ad, görev hedefleri, iklim, saat ve hava ayarlanır. Hazır havalar: açık gün, gün batımı, gece, sis, fırtına, kar, çöl tozu. Eksik bir şey varsa aynı yerde uyarı çıkar.

## Sürülebilir araçlar

- **Parçalar > Araçlar** bölümünde "Sürülebilir ..." adlı beş araç var. Diğer parçalar gibi konur; yola ve eğime kendiliğinden oturur. Burnu ok yönüne bakar.
- Aracı seçince Inspector'da **Yakit** (%), **Sinirsiz Yakit** ve **Saglamlik** ayarlanır. Sağlamlığı 0 olan araç tamir edilmeden çalışmaz; kaza senaryosu için kullanılabilir.
- **Yakıt ve tamir noktası** yanında **T** tamir eder, **G** depoyu doldurur. Bidon ve tamir çantası yerden alınır.
- Binmek ve inmek **E**. Kapı kendiliğinden açılır. Diğer sürüş tuşları Procedural Operations ile aynıdır.
- Araç ekranında kendi dünyanın haritası görünür: yollar, nehir, evler, orman ve hedef. Hedef yoksa kaçış noktasını gösterir.
- Zemin sürüşü etkiler: asfalt tutar; toprak, çamur, kum ve kar kaydırır, karlı havada yağmur yolu buz yapar. Nehir aracı çok yavaşlatır, suyun içinde inilmez.
- Hangar içine ya da köprü altına koyarken **Zemine Otur** seçeneğini kapat.

## Oynamak

- Dünya sahnesi açıkken **Play**'e bas. Oyuncu, silahlar ve arayüz kendiliğinden yüklenir. GameScene'i ayrıca açma.
- **Ana menüye ekle** dersen dünya ana menüdeki **KENDİ DÜNYAM** düğmesinde görünür ve derlenen oyuna girer.
- Kendi dünyanda kredi ve kariyer puanı kazanılmaz.

## Sınırlar

- Kamyon, tank ve kazadaki araçlar sahne modelidir, sürülemez. Askerler araç kullanmaz. 12'den fazla sürülebilir araç oyunu yavaşlatabilir.
- Arazi en çok 1600 m. 60'tan fazla asker oyunu yavaşlatabilir. Bir orman alanı en çok 2500 bitki çizer.
- Parça havuzu yeniden üretilirse `Prefabs` klasöründeki parçaların üstüne yazılır. Değiştirdiğin parçayı "Benim parçalarım" bölümüne kaydet.

## Geliştirici notu

- `WorldKit/Core` Unity'siz hesap (arazi, yol ağı, hazır sahneler), `Scripts` sahne bileşenleri, `Editor` pencere ve parça üretimi.
- Hesabın denetimi: `dotnet run -c Release --project Tools/WorldKit`.
- Modeller: `ArtSource/WorldKit`, görev hareketleri: `ArtSource/Characters/tasks.py`. Hepsi bu proje için üretildi.
