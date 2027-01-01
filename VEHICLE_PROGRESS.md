# Araç ve sürüş sistemi

Hedef: Operations modundaki prosedürel haritalar. Konvoy, silah, karakter ve hikâye görevlerinin davranışına dokunulmadı.
**Unity Editor bu ortamda yok.** Aşağıda neyin ölçüldüğü ve neyin yalnızca yazıldığı ayrı ayrı belirtiliyor.

## 1 · Modeller (Blender 4.3.2, `ArtSource/Drive2`)
Beş araç ve bakım eşyaları sıfırdan, koddan üretildi. Önceki modellerin (`ArtSource/Drive`) yerine geçtiler.

| Araç | Hedef hız | LOD0 / 1 / 2 / 3 üçgen |
|---|---|---|
| Ranger 4×4 | 145 km/sa | 285.995 / 73.765 / 10.098 / 2.123 |
| Titan SUV | 165 km/sa | 260.594 / 69.036 / 9.415 / 2.068 |
| Nomad Pickup | 155 km/sa | 240.519 / 68.526 / 9.390 / 1.960 |
| Vortex ATV | 110 km/sa | 102.456 / 25.739 / 4.945 / 842 |
| Falcon Enduro | 175 km/sa | 62.530 / 16.334 / 2.272 / 419 |

- Ayrı parçalar kendi eksenlerinde döner: kapılar, tekerlekler, kaliperler, akslar, amortisör, direksiyon, pedallar, vites, el freni, silecekler, göstergeler, farlar, camlar.
- Her araçta dış ve iç için ayrı renk, normal ve maske dokusu var. Bakım istasyonu, bidon ve tamir çantası `Props.fbx` içinde.
- FBX dökümü: ölçeklenmiş veya döndürülmüş düğüm yok, tüm mesh'lerde UV var.

## 2 · Fizik (`DriveCar`, `Core/Powertrain`)
Tork eğrisi, otomatik ve manuel vites, motor freni, diferansiyel, viraj demiri, ABS, çekiş kontrolü. Asfalt, toprak, çimen, kum, çamur, kar, buz, kaya ve su için ayrı tutuş, ses ve iz. Falcon virajda yatar ve dengesini korur.

## 3 · Biniş ve kontroller
Kapı açılır, sürücü oturur, kapı kapanır, motor çalışır (1,55 sn; ATV ve motosiklette 0,95 sn). İnişte güvenli nokta aranır.

`E` bin/in · `W A S D` sür · `Boşluk` el freni · `V` kamera · `F` far · `H` korna · `I` kontak · `C` geri görüş · `J` otomatik/manuel · `Q R` vites · `G` yakıt · `T` tamir · `U` devrilen aracı düzelt. Oyun kolu da bağlı.

## 4 · Haritayla bütünleşme
Park planı tohumdan üretilir ve kaliteye bağlı değildir. Yakıt ve tamir binalardaki istasyonlardan veya taşınan bidon ve çantadan yapılır. Araçlar mini haritada ve büyük haritada görünür. Araç bozulursa görev yürüyerek tamamlanabilir.

## 5 · Doğrulama
| Kontrol | Sonuç |
|---|---|
| Park planı, 400 tohum | 6.505 araç, 5'ten az araçlı harita 0, ilk aracı 110 m'den uzak harita 0 |
| Güç aktarımı, 5 araç × 9 zemin (`ArtSource/Drive2/Checks`) | geçti. PhysX yerine boylamsal model kullanır |
| C# derleme denetimi (sahte Unity arayüzleriyle) | 0 hata |
| Render'lar (`ArtSource/Drive2/Renders`) | ön, arka, yan, perspektif, iç, sürücü, gece, arazi + hareket önizlemeleri |

Render incelemesinde bulunup düzeltilenler: önkol dirseğe yetişmiyordu (`DriveRig.Hands`), eller dış görünümlerde çiziliyordu, Nomad iç kamerası arka camın dışındaydı, önizlemede kapı içeri açılıyordu. Son üçü yalnızca render betiğindeydi.

Son görsel turda oyun kodunda düzeltilenler:
- **Sürücü kamerası (`DriveRig.Frame`)**: Falcon'da göstergeler ve gidon, Nomad'da eller kadrajın altında kalıyordu. Bakış açısı ve göz konumu artık aracın direksiyonundan hesaplanıyor. Koltuk başlığına girmemesi için otomobillerde geri kayma 5 cm ile sınırlı.
- **Direksiyondaki eller (`DriveRig.Controls`)**: tam kırılmış direksiyonda önkol göstergeleri kapatıyordu. Simit artık elin içinde kayıyor, eller en çok 46° dönüyor.

`Renders/Kapi_ve_Binis.mp4` bu iki düzeltmeden önce render edildi; son karesindeki kamera açısı oyundakinden biraz farklıdır.

## 6 · Harita ekranları ve mini harita
**Bulanıklık:** harita resminde arazi hücresi başına tek piksel vardı (7,8-15,6 m). Araç ekranı bunun yalnız 25×13 piksellik parçasını büyütüyordu. Ekranın malzemesi ayrıca karanlıktı ve üstünde sabit, sahte bir harita parlıyordu.

- `Cartography` (saf C#) haritayı vektör gibi çizer: yol, kıyı, bina, orman, tarla, kayalık, eşyükselti. 2048×2048, mipmap'li, görev başına bir kez ve arka planda.
- `NavMap` bu resmi tek kopya saklar. Sürüş haritası, gösterge ekranı, M haritası ve görev sonu haritası aynı resmi kullanır. 2 ve 4 km'lik haritalarda `NavSheet`, aracın çevresi için 0,625 m/piksel ek pafta çizer.
- `NavPanel` iki araç ekranının ortak sınıfıdır. Gösterge ekranı ölçüsünü aracın kendi camından alır, araca özel kod yoktur. Yalnız araçtayken, gösterge ekranı ayrıca yalnız iç kamerada güncellenir.

**Mini harita:** oyuncu işareti hiç yoktu. Ortadaki nokta, yukarıdan görünen silah modeliydi; dürbünde, araçta ve çatı altında bu yüzden kayboluyordu. Kamera oyuncuya bağlı olduğu için harita da dönüyordu.

- `MiniMap` kuzeyi yukarıda tutar, `MapMarker` ok ve görüş konisini her simgenin üstünde çizer. Yaya: ikisi de bakış yönü. Araçta: ok aracın, koni kameranın yönü.
- Araçtayken sahnedeki mini harita ve kamerası kapanır, yerini sürüş haritası alır.
- `FullMapView` aynı oku hikâye görevlerindeki M haritasına koyar. Kamera oyuncuyla dönmez, görüntü ekran oranında çizilir (önceden yatayda 1,78 kat uzuyordu) ve kamera yalnız harita açıkken çalışır.

Denetim: `dotnet run -c Release --project Tools/Navigation/Navigation.csproj -- <klasör>`. Çizilen okun ucunu ve koniyi beş yönde ölçer; yolları, suyu ve binaları dünya verisiyle karşılaştırır; örnek resimler yazar.

## 7 · Kamera hızı, insana çarpma, motor sesleri
Bütün eşikler tek dosyada: `Vehicles/Core/DriveTuning.cs` (`View`, `Steering`, `Hit`, `Crash`, `Sound`).

**Kamera ve direksiyon:** fare sabit 2,6 katla okunuyordu (yayada varsayılan 2) ve ayarlar etkisizdi. Kabinde direksiyon açısı bakışa ikinci kez ekleniyordu, tam kırma 0,32 sn sürüyordu, baş yayı kare hızına bağlıydı.
- Ayarlar'da "Araç kamera hassasiyeti" (0,1-4, varsayılan 1). Yaya ve dürbün değişmedi. "Fareyi ters çevir" artık araçta da geçerli.
- Kamera aracı yumuşak izler: dışarıda en çok 9°, kabinde en çok 4° geriden. Yumuşatmalar geçen sürenin tam çözümüdür (`Smooth`), kare hızından etkilenmez.
- Tam kırma dururken 0,5 sn, 120 km/h'te 0,87 sn. Ön teker açısı hızla eskisinden çok azalır (Ranger 120 km/h: 4,1° -> 2,9°).

**İnsana çarpma:** `OnCollisionEnter` neye çarptığına bakmadan yalnızca araca hasar yazıyordu. Yaşayan askerin vuruş kutuları kinematik olduğundan fizik onu sonsuz kütleli duvar sayıyordu.
- `DriveImpact` çarpışmayı her fizik adımında kendisi ölçer. İnsan ve araç ayrı katmanda (`People` 28, `Vehicle` 29), çözücüde çarpışmazlar; araç bu yüzden takılmaz ve zıplamaz.
- 11 km/h altı iter, 34 km/h'e kadar sendeletir ve yaralar, üstü öldürür. Hafif araçlarda sınır biraz yüksektir. Ragdoll aracın yönünde savrulur: ileri en çok 13 m/sn, yukarı 5,5 m/sn.
- Temas başına bir hasar. Araç hasar almaz, hızının en çok %5'ini kaybeder. Duvar, ağaç ve araç hasarı aynı.
- Öldürme oyuncuya yazılır (`KillInfo.vehicle`); kafadan vuruş serisi, mesafe rekoru ve silah ustalığı değişmez.
- Kurtarılacak sivil yalnızca kenara itilir: oyuncuyu izlediği için geri manevrada ölüp görevi bitirirdi.

**Ses:** `DriveSound` rölanti, düşük ve yüksek devir döngülerini eşit güçte geçirir; perde devir ve gazla değişir. Dışarıda 3D, kabinde alçak geçiren filtre. Kayıtlar CC0: `SES_LISANSLARI.md`, üretim betiği `ArtSource/Drive/sounds.py`.

Denetim: `dotnet run -c Release --project Tools/Driving`.

## 8 · Kendi dünyalarında araç
Araç sistemi artık prosedürel haritanın verisine doğrudan bağlı değil. Zemini `DriveField` verir: `OperationField` eski haritalar (davranış aynı), `KitField` Dünya Kurucu dünyaları.

- `KitCar` ve `KitSupply` düzenlerken önizleme gösterir, oyun başlayınca `KitPlay` onları `DriveSession` ile gerçek araca çevirir.
- `Kit.Core/Deck.Under` tekerin altını bulur (kaplama, toprak, çakıl, ahşap, su). Köprünün üstü asfalt, altı sudur.
- `Kit.Core/Chart` dünyayı araç ekranı için harita olarak çizer, ayrı iş parçacığında.

Denetim: `dotnet run -c Release --project Tools/WorldKit`; harita resmi için sonuna `-- <dosya> harita`.

## Unity'de test edilmedi
- Kamera hissi, askerin sendelemesi, ragdoll savrulması, tekerleklerin ceset üstünden geçmesi, seslerin kulakla dengesi
- Gösterge ekranının camın üstüne oturması, mini haritanın dürbün, araç ve duraklatma geçişleri
- Prefab kurulumu, gerçek PhysX sürüşü, ulaşılan hızlar ve devrilme davranışı
- Sürücü pozunun koltuğa ve gidona oturması
- Işıklar, aynalar, ses karışımı, oyun kolu ve kare hızı

## Kurulum
1. Projeyi Unity 6000.3.22f1 ile aç.
2. `Tools > Sniper Game > Setup Vehicles` çalıştır. Prefab'lar burada üretilir, tekrar çalıştırmak güvenlidir ve sonunda doğrulama yapar.
3. Procedural Operations'ta bir V2 haritası başlat ve en yakın araca git.
