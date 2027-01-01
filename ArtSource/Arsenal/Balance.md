# Cephanelik denge testi

Otomatik doldurmada son atıştan sonra 0,8 sn beklenir. İlk isabet sıfırıncı saniyededir. DPS aralıksız tıklama üst sınırıdır. Sürdürülebilir DPS şarjör döngüsünü içerir. TTK gövdeye, 100 ve 180 can için hesaplandı. Bu hesap ıskalamayı, zamanı yavaşlatmayı ve mermi kamerasını içermez.

| Silah | DPS | Sürekli | Şarjör hasarı | TTK 100 / 180 sn | ADS ms | Hareket | Tam hasar | Örnek görev |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
|M40 Avcı|125.0|78.1|500|0.0 / 0.8|180|1|110.0|0|
|Yaban Kedisi DMR|233.3|122.8|700|0.3 / 0.6|180|1|77.0|1|
|Kartal .338|136.4|93.8|750|0.0 / 1.1|180|1|165.0|2|
|Titan .50|156.2|101.4|750|0.0 / 0.0|180|1|275.0|4|
|Sessiz Arbalet|650.0|52.0|130|0.0 / 2.5|180|1|143.0|2|
|VIPER X7|320.8|159.5|1020|0.265 / 0.53|175|1.0|93.5|3|
|PHANTOM S|122.3|79.2|575|0.0 / 0.94|210|0.96|126.5|3|
|RAVEN SCOUT|143.8|94.3|630|0.0 / 0.73|115|1.12|115.5|3|
|GLACIER .338|135.7|95.9|875|0.0 / 1.29|290|0.83|192.5|5|
|BEHEMOTH .50|138.4|81.2|620|0.0 / 0.0|390|0.65|341.0|6|
|ECLIPSE X1|141.9|99.3|1050|0.0 / 0.0|320|0.76|231.0|10|

Örnek kazanç 2625 kredi. Başarılı, alarmsız, %80+ isabetli, tek bonuslu, 100 m mesafede beş normal düşman ve iki kafa isabetli görev varsayımıdır. Meydan okumalar ve önceki alışverişler hariçtir. ECLIPSE ayrıca 35.000 XP ve tüm hikâye yıldız kayıtlarında en az bir yıldız ister.

## Yorum

VIPER kısa takip atışlarında güçlü. Her atış sapmayı 0,41 derece artırır ve saniyede 0,69 derece azalır. Eski DMR bu cezayı almaz ve 3.000 kredi daha ucuzdur. PHANTOM normal algı yarıçapını 29,7 metreye indirir. Arbalet 10,8 metreyle avantajını korur.
RAVEN en hızlı ADS değerini ve en yüksek hareket hızını alır. GLACIER daha dengeli ama Kartal daha hızlı nişan alır, daha hızlı doldurur ve daha ucuzdur. GLACIER zırhlı hedefi tam ustalıkta tek vuruşla düşürür.
ECLIPSE 800 m uçuşunu yaklaşık 0,84 saniyede tamamlar. BEHEMOTH tek vuruş ve delme gücünde, Titan ise BEHEMOTH karşısında şarjör ve sürekli hasarda öndedir. M40 başlangıçta ücretsizdir.

Balance.csv her silahı iki kez gösterir. maxCareer=1 tam ustalığı, ilgili yetenekleri ve geniş şarjörü içerir. Dürbün salınımı çarpandır. armorADS sütunları başlangıçtan vuruşa ADS ve doğrusal uçuş süresini ekler. drift sütunları 4 m/s çapraz oyun rüzgârında sapma tahminidir. Mesafeye bağlı doğrudan hasar kaybı yoktur. Oyuncu testi ve Play Mode ölçümü gereklidir.
