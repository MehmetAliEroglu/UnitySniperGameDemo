# Ses lisansları – araçlar

Aşağıdaki kayıtların hepsinin lisansı **1 Ocak 2027**'de kendi sayfasında tek tek kontrol edildi: sayfada "Creative Commons 0" yazıyor ve
[CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) bağlantısı var. CC0 atıf istemez; yazarlar kaynağı izlenebilsin diye yazıldı.
CC-BY, CC-BY-NC, "royalty-free" ya da lisansı belirsiz hiçbir kayıt kullanılmadı.

Freesound'un orijinal WAV/FLAC dosyaları üyelik ister. Bu yüzden sayfaların herkese açık, yüksek kaliteli MP3 kopyaları indirildi
(`ArtSource/Drive/CC0/`). Oyundaki dosyalar bunlardan `python3 ArtSource/Drive/sounds.py` ile üretilir.
Orijinallerle yeniden üretmek istersen: 44,1 kHz mono WAV olarak `<numara>.wav` adıyla bir klasöre koy, `CC0_WAV` değişkenine o klasörü yazıp betiği çalıştır.

## Kaynak kayıtlar

| Dosya (`ArtSource/Drive/CC0/`) | Kayıt | Yazar | Bağlantı | Lisans | İndirme |
|---|---|---|---|---|---|
| `405322_tbsounddesigns.mp3` | Car Engine Start.wav | tbsounddesigns | https://freesound.org/people/tbsounddesigns/sounds/405322/ | CC0 1.0 | 2027-01-01 |
| `519577_jodybruchon.mp3` | Cars - truck interior while driving 2 (loud).wav | jodybruchon | https://freesound.org/people/jodybruchon/sounds/519577/ | CC0 1.0 | 2027-01-01 |
| `146832_Ears68.mp3` | Hot-Rod-V8-start-roughIdle-rev-DriveAway-xDR020.wav | Ears68 | https://freesound.org/people/Ears68/sounds/146832/ | CC0 1.0 | 2027-01-01 |
| `391671_romanholtwick.mp3` | Chevrolet Caprice (motor at different speeds & driving away) | romanholtwick | https://freesound.org/people/romanholtwick/sounds/391671/ | CC0 1.0 | 2027-01-01 |
| `510230_Singular_Estudio.mp3` | Exhaust of a Motorcycle_Yamaha_Tenere_250CC.wav | Singular_Estudio | https://freesound.org/people/Singular_Estudio/sounds/510230/ | CC0 1.0 | 2027-01-01 |
| `379914_Alex_hears_things.mp3` | 4WD Engine & Rev.wav (Toyota Hilux dizel) | Alex_hears_things | https://freesound.org/people/Alex_hears_things/sounds/379914/ | CC0 1.0 | 2027-01-01 |
| `448217_Evilmikie.mp3` | vw diesel engine.mp3 | Evilmikie | https://freesound.org/people/Evilmikie/sounds/448217/ | CC0 1.0 | 2027-01-01 |
| `379915_Alex_hears_things.mp3` | Quad Bike_ATV Engine.wav | Alex_hears_things | https://freesound.org/people/Alex_hears_things/sounds/379915/ | CC0 1.0 | 2027-01-01 |
| `419091_SomeoneCool15.mp3` | ATV Revving engine.mp3 | SomeoneCool15 | https://freesound.org/people/SomeoneCool15/sounds/419091/ | CC0 1.0 | 2027-01-01 |
| `450020_kyles.mp3` | motorcycle dirt bike motocross onboard idle start accelerate fast.wav | kyles | https://freesound.org/people/kyles/sounds/450020/ | CC0 1.0 | 2027-01-01 |
| `637514_kyles.mp3` | engine big truck diesel combine steady or idle.flac | kyles | https://freesound.org/people/kyles/sounds/637514/ | CC0 1.0 | 2027-01-01 |
| `104026_RutgerMuller.mp3` | Tires Squeaking.aif | RutgerMuller | https://freesound.org/people/RutgerMuller/sounds/104026/ | CC0 1.0 | 2027-01-01 |
| `675281_craigsmith.mp3` | S36-13 Car skids with heavy to medium motor noise; multiple.wav | craigsmith | https://freesound.org/people/craigsmith/sounds/675281/ | CC0 1.0 | 2027-01-01 |
| `237375_squareal.mp3` | Car Crash | squareal | https://freesound.org/people/squareal/sounds/237375/ | CC0 1.0 | 2027-01-01 |
| `332058_qubodup.mp3` | Collision | qubodup | https://freesound.org/people/qubodup/sounds/332058/ | CC0 1.0 | 2027-01-01 |

## Oyundaki dosyalar

Klasör: `Assets/_Game/Vehicles/Resources/Drive/Sounds/`. Sayılar yukarıdaki kayıt numaralarıdır.

| Araç | Tür | Çalıştırma `Start` | Rölanti `Idle` | Düşük devir `Low` | Yüksek devir `High` | Kapatma `Off` |
|---|---|---|---|---|---|---|
| `Ranger` | Hafif arazi aracı, benzinli V6 | 405322 | 405322 | 519577 | 519577 | 405322 |
| `Titan` | Ağır SUV, V8 (Chevrolet Caprice) | 146832 | 391671 | 391671 | 391671 | `Common` 405322 |
| `Nomad` | Pikap, 4 silindir dizel | 379914 | 379914 | 448217 | 448217 | 379914 |
| `Vortex` | ATV, tek silindir | 379915 | 379915 | 419091 | 419091 | 379915 |
| `Falcon` | Enduro motosiklet, tek silindir (Yamaha Ténéré 250) | 379915 | 510230 | 510230 + 450020 | 510230 + 450020 | 510230 |
| `Truck` | Konvoy ve baskın kamyonları (sürülemez) | – | 637514 | aynı döngü, perdesi değişir | aynı döngü | – |

| Ortak (`Common/`) | Kayıt |
|---|---|
| `Brake` fren | 104026 |
| `Skid` lastik kayması | 675281 |
| `ImpactHeavy` sert çarpma | 237375 |
| `ImpactLight` hafif çarpma | 332058 |
| `Off` kapatma | 405322 |

Falcon'un `Low` ve `High` döngüleri Ténéré'nin tek tek kaydedilmiş egzoz darbelerinin sıklaştırılmasıyla üretilir, tiz bölümü (380 Hz üstü) 450020'den gelir.

Projede zırhlı ya da sürülebilir kamyon yok, bu yüzden onlar için ses konmadı.

## Üçüncü taraf olmayan sesler

`Assets/_Game/Vehicles/Resources/Drive/*.wav` (korna, kapı, vites, rüzgâr, egzoz uğultusu, asfalt/çakıl/su, süspansiyon, cam, yedek motor sesleri)
ve insana çarpma tokluğu kayıt değildir. Projenin kendi kodu üretir: `ArtSource/Drive/audio.py` ve `Assets/Scripts/Game/Core/Sfx.cs`.
Bir CC0 dosyası silinirse oyun bunlara geri döner.
