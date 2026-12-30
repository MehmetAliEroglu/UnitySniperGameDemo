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

## Unity'de test edilmedi
- Prefab kurulumu, gerçek PhysX sürüşü, ulaşılan hızlar ve devrilme davranışı
- Sürücü pozunun koltuğa ve gidona oturması
- Işıklar, aynalar, ses karışımı, oyun kolu ve kare hızı

## Kurulum
1. Projeyi Unity 6000.3.22f1 ile aç.
2. `Tools > Sniper Game > Setup Vehicles` çalıştır. Prefab'lar burada üretilir, tekrar çalıştırmak güvenlidir ve sonunda doğrulama yapar.
3. Procedural Operations'ta bir V2 haritası başlat ve en yakın araca git.
