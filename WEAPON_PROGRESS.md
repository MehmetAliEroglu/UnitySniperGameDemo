# Weapon Expansion

## 1 · Mevcut sistem ve denge
- work dalındaki 1f5b3b9 sürümünden feature/weapon-expansion açıldı. Silah çalışması iki harita dalından bağımsız.
- Armory, Progression, Loadout, Career ve CareerTracker silah kimliği ile çalışıyor. Beş kimlik ve tüm eski PlayerPrefs anahtarları korunacak. ECLIPSE kontrolünde LevelProgress.IsCompleted kullanılacak. UnlockAll tamamlanmış görev sayılmıyor.
- EnemyHealth 100 can, SurvivalDirector zırhlısı 180 can. Ayrı zırh azaltma katsayısı yok. Bullet kafada varsayılan 2×, delme sonrası 0,7× uygular. BulletCamera tahmini ilk temas ve son öldürme hesabını kullanır.
- Ustalık 2/3/4 kademeleri sırasıyla 0,9× doldurma, 0,85× tepme ve 1,1× hasar sağlıyor. Hızlı doldurma ile 0,675× mümkün. Ek şarjör +2. Başarılı görev ve hayatta kalma puanı krediye bire bir dönüşüyor. Başarısız görevde %25.
- SniperGunNew namlu, ADS, animasyon, atış ve doldurma akışını yönetiyor. WeaponAttachments mevcut M40 üzerine eklenti kuruyor. Yeni görseller ayrı çocuk katmanında çalışacak. GameHUD silah adı ve mermiyi doğrudan silahtan okuyor.
- MainMenu cephaneliği ve kariyer listesi, HUD, Loadout, GameScene silah referansları ve eski modelin materyalleri incelendi. Unity Editor bu bilgisayarda kurulu değil.

## 2 · ECLIPSE X1
- Blender 4.3.2 ile özgün dış model, 14 parça × 3 LOD ve 4096 px PBR atlas üretildi. İlk renderda dipçiğin ekranı örttüğü fark edildi. Gösterge yana alındı ve ayrı bağlantı noktası eklendi. Dürbünün iri ön halkası ve düşük LOD kavisleri düzeltildi.
- .blend tekrar açıldı ve FBX ayrı oturumda içe aktarıldı. Her ikisinde 45.724 / 15.812 / 4.244 üçgen, geçersiz normal veya UV ve sıfır alanlı üçgen yok. Rapor Eclipse/validation.json dosyasında.

## 3 · Diğer beş model
- Her model ayrı Blender sürecinde kendi dipçik, gövde, şarjör, dış kılıf ve optik profilleriyle üretildi. Aynı ürün ailesinin bağlantı, ayar düğmesi ve tetik parçaları ortak tasarlandı. M40 geometrisi kullanılmadı. 2048 px dokular ve doğrulama kayıtları ayrı tutuldu.

## 4 · Animasyon ve ses
- motion.py, model başına on normalleştirilmiş anahtar kare dizisi ile altı ayrı mono PCM efekt üretti. Doldurma süresi ve ADS doğrudan SniperGunNew üzerinden örnekleniyor. Hareket dosyaları Animations altındaki Actions.json dosyalarıdır. FBX içine gömülü klip yok.
- ArsenalRig üzerindeki Inspect (I), sprint, sürgü, tetik, şarjör ve ECLIPSE açılış göstergesi ana karakter animasyonundan ayrıldı. Sesler sentezle üretildi.

## 5 · Sistem entegrasyonu
- Altı yeni kayıt eklendi. Verilen hasar, hız, fiyat ve şarjör değerlerinin tümü korundu. Progression.Buy rütbe ve hikâye koşullarını denetliyor. CareerTracker, LevelDirector içerik temizliğinden korunuyor.
- FPS başlangıcında model, silah kamerası katmanı, nişangâh ve namlu noktaları atanıyor. Mevcut Bullet, BulletCamera, eski silahlar ve HUD akışı korunuyor. Sahne ve prefabların eski GUID değerleri değiştirilmedi.

## 6 · Cephanelik
- Kart gövdesiyle inceleme, sürükleme, tekerlekle zoom, karşılaştırma ve ustalık bilgisi eklendi. Mağaza ve kariyerdeki ustalık listesi kaydırılabiliyor. ECLIPSE için altın çerçeve ve satın alma ekranı eklendi.
- Unity Editor içindeki Tools > Arsenal > Kurulum, materyalleri, hareket verisini, sesleri, LOD gruplarını ve prefabları bağlar. İlk açılışta eksik prefab varsa aynı işlemi başlatır.

## 7 · Denge
- balance.py çalıştırıldı. 11 temel ve 11 tam bonus profili Balance.csv içinde yer alıyor. Hasar eşiği, hareket, algı, ADS, TTK, şarjör ve fiyat sonuçları Balance.md içinde açıklandı.

## 8 · Görsel kontrol ve optimizasyon

Blender 4.3.2, her kaynak dosyasını yeniden açtı. Her FBX boş bir sahneye aktarıldı. Her detay seviyesinde 14 ayrı mesh, tetik, sürgü, şarjör ve dört referans noktası denetlendi. İçe aktarılan üçgen sayıları kaynak dosyalarla eşleşti. Geçersiz normal, UV veya sıfır alanlı üçgen bulunmadı.

| Model | LOD0 | LOD1 | LOD2 | Atlas |
|---|---:|---:|---:|---:|
| ECLIPSE X1 | 45.724 | 15.812 | 4.244 | 4096 |
| VIPER X7 | 34.308 | 13.532 | 3.320 | 2048 |
| PHANTOM S | 33.364 | 13.228 | 3.340 | 2048 |
| RAVEN SCOUT | 31.612 | 12.476 | 3.120 | 2048 |
| GLACIER .338 | 34.416 | 13.856 | 3.412 | 2048 |
| BEHEMOTH .50 | 37.664 | 14.904 | 3.456 | 2048 |

- Altı açı ve toplu görünümle 37 PNG kontrol edildi. ECLIPSE sayaç rakamı atlas üzerinden kaldırıldı. Yeni FPS ve detay görüntüleri alındı. Blender renderında örnek değer 05. Oyunda TextMeshPro sayacı gerçek mermiyi okur.
- audit.py ile 36 özgün PCM sesinin birbirinden farklı olduğu, 60 hareketin zaman sırası, harita çözünürlükleri, metalik ve düzgünlük kanallarının eşleşmesi ve denge tablosunun 22 satırı doğrulandı. Silahlar için yeniden üretim betiği ortaktır.
- Elde bir silah bulunduğu için FPS kamerasında en yüksek ayrıntı sabit tutulur. Üç kademe prefabda hazırdır. Bu dalda altı hikâye görevi bulunur. ECLIPSE, kayıtlı tüm hikâye görevlerini ve 15. rütbeyi gerektirir. VIPER'ın sürekli hasarı yüksek olduğundan gerçek isabet ve seri atış dağılımı Play Mode'da tekrar ölçülmelidir.

## Kurulum ve tekrar üretim

Bu arşiv, 1f5b3b9 sürümü üzerine uygulanacak dosya farklarını içerir. Diğer dallardan bağımsızdır. Unity 6000.3.22f1 içinde Tools > Arsenal > Kurulum, ardından Tools > Arsenal > Bağlantıları doğrula kullanılabilir. İlk giriş eksik prefabları üretmeyi dener. Modeli incelemek için kartın gövdesini seç, sürükle ve fare tekerleğini kullan. Oyun sırasında I ile incele. Susturucu ve optik seçimleri mevcut kayıt sistemini kullanır.

ArtSource/Arsenal içinde Blender'ın Python ortamı NumPy, SciPy ve Pillow ile çalıştırıldı. DejaVu Sans Bold fontu gerekir.

    bash batch.sh Eclipse Viper Phantom Raven Glacier Behemoth
    python3 motion.py
    python3 materials.py
    python3 balance.py
    blender -b --factory-startup -t 2 -P lineup.py
    python3 audit.py

C# söz dizimi tarandı. Bu bilgisayarda Unity Editor ve C# derleyicisi yok. Kurulum menüsü, prefab üretimi, sahne geçişleri, kayıt taşıma, mağaza düzeni, ses miksajı, parçacık görünümleri ve animasyon geçişleri henüz Play Mode'da sınanmadı. Özellikle eski bir kayıt kopyasıyla satın alma, yeniden başlatma, düşük rütbe kilidi, tam şarjör ve boş şarjör testleri bekliyor.
