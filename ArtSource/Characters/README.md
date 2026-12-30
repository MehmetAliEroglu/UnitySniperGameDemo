# Kuzgun · üretim notları

Unity kurulumu ve sınırlamalar proje kökündeki ENEMY_PROGRESS.md dosyasında. FBX sürümleri Assets/_Game/Characters altında. Buradaki kaynakları Unity Assets içine taşımayın.

## Blender'da inceleme

En hızlı önizleme için Studio.blend dosyasını Blender 4.3.2 ile açın. Master Sniper hazır ışıklar ve kamerayla sahnede. 36 hareket aynı dosyada. Action Editor ile klip değiştirirken zaman aralığını da hareketin süresine ayarlayın.

Her karakterin kendi .blend dosyasında doku atlasları paketli. Birim metre. Kestrel iskeletini seçin. Animasyon eklemek için File > Append ile Actions.blend içindeki Action klasöründen istenen hareketi seçin. Dope Sheet > Action Editor üzerinden hareketi Kestrel'e atayın. Kare aralığı 1 ile motion.json içindeki adım sayısının bir fazlası arasındadır. FPS 30. Grip kemiği, görsel tüfekle birlikte hareket eder.

Nişancıların düzenleme dosyalarında iki farklı gösterim aynı omuzlara bağlı. Yakın çekimde Scrim nesnesini gizleyip Fringe'i açık bırakın. Orta detayda tersini yapın. Oyun FBX'inde farklı LOD'lara zaten ayrılmışlar. Seasonal.blend tüm iklim parçalarını tek dosyada saklar. Görünüm başına yalnızca birini etkinleştirin. Tek tek modüller Equipment altındaki FBX'lerde. Bağlama pozu tüm sınıflarda aynı. Profil numaraları ve önerilen kombinasyonlar config.py ve Assets/_Game/Characters/LOD/Kuzgun.json içinde. Bütün parçalar serbestçe birlikte test edilmedi.

## Yeniden üretim

Blender 4.3.2, Python 3, NumPy, SciPy, Pillow, ImageMagick ve FFmpeg kullanıldı. Komutları bu klasörde çalıştırın. Üretim komutları aynı isimli kaynak ve oyun dosyalarını günceller. Mevcut .meta kimlikleri korunur.

```bash
python3 surfaces.py
bash batch.sh Rifleman Sniper Elite Heavy Scout Commander Operations EliteSniper MasterSniper
bash run.sh seasons
bash run.sh motion
bash run.sh studio MasterSniper
bash run.sh verify
python3 unity.py
python3 check_assets.py
bash run.sh photo Rifleman Front Rear Side Perspective Face Gear Wire T Walk Run Crouch Prone
bash run.sh photo Sniper Front Rear Side Perspective Face Gear Wire T Walk Run Crouch Prone
for name in Elite Heavy Scout Commander Operations EliteSniper MasterSniper
do
    bash run.sh photo "$name" Perspective Face Gear
done
bash run.sh ingame MasterSniper
bash review.sh
bash plates.sh
python3 gallery.py /tmp/Kuzgun.html
```

İlk iki fotoğraf komutu tüm açıları örnek iki karakter için üretir. Diğerleri için aynı açı parametreleri kullanılabilir. ingame.py oyun modelini ve hareket FBX'ini yeniden açarak Blender'da birleştirir. Denetimde *.audit.json ile inspection.json kullanılır. İkinci raporda medianStretch ve p95Stretch, yüzeydeki iki asal UV ölçeğinin oranlarıdır. Bir değerine yaklaşmak daha dengeli ölçek demektir. Aynı atlas hücresini farklı parçalar kullandığı için bu UV'ler benzersiz ışık haritası açılımı değildir.
