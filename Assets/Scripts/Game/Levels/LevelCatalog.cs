using System.Collections.Generic;
using UnityEngine;

/// <summary>Levelin dünyası. Training = elle yapılmış GameScene; diğerleri koddan inşa edilir.</summary>
public enum WorldTheme { Training, Desert, Snow, Harbor, NightBase, Canyon, Survival, Range, Frontier, SilentValley }

/// <summary>Bir levelin tüm tanımı: dünya, brifing ve görevler.</summary>
public class LevelInfo
{
    public string id;
    public string title;
    public string worldName;
    public string tagline;
    public string briefing;
    public WorldTheme theme;
    public int seed;
    /// <summary>Hayatta kalma modu (dalga dalga saldırı; görev listesinde yer almaz).</summary>
    public bool survival;
    /// <summary>Atış poligonu / serbest mod (görev yok, ayarlanabilir koşullar).</summary>
    public bool sandbox;
    /// <summary>Seed'den üretilen büyük açık arazi.</summary>
    public bool openWorld;
    /// <summary>Alarmın duyulduğu yarıçap (m). 0 = tüm harita.</summary>
    public float alarmRadius;

    // ---- Rüzgâr ----
    /// <summary>Ortalama rüzgâr hızı (m/s).</summary>
    public float windSpeed = 2f;
    /// <summary>Hamle (dalgalanma) miktarı 0-1.</summary>
    public float windGust = 0.3f;
    /// <summary>Rüzgârın estiği yön (derece; 90 = soldan sağa, 270 = sağdan sola, oyuncu kuzeye bakarken).</summary>
    public float windDirection = 90f;

    // ---- Düşman zorluğu ----
    /// <summary>Düşman isabet çarpanı.</summary>
    public float enemyAccuracy = 1f;
    /// <summary>Her askerin bilerek ıskaladığı ilk atış sayısı (oyuncuyu uyarır).</summary>
    public int enemyWarningShots;
    /// <summary>Çatışma temposu: düşman ne sıklıkta ve kaç kişiyle ilerler (0,5 sakin, 1 normal).</summary>
    public float pressure = 1f;
    /// <summary>Düşman yaklaşınca el bombası atar mı?</summary>
    public bool enemyGrenades = true;

    // ---- Görevler ----
    /// <summary>Tüm düşmanları temizle (zorunlu).</summary>
    public bool eliminateAll;
    /// <summary>VIP hedef sayısı (zorunlu "hedefi etkisiz hale getir").</summary>
    public int vipTargets;
    public string vipDescription = "Komutanı etkisiz hale getir";
    /// <summary>Kaçış noktasına ulaş (zorunlu, diğer hedefler bitince açılır).</summary>
    public bool extraction;
    /// <summary>Zorunlu süre sınırı (saniye, 0 = yok).</summary>
    public float requiredTimeLimit;

    // ---- Bonuslar (her biri +1 yıldız) ----
    public int bonusHeadshots;
    public bool bonusNoAlarm;
    public float bonusTimeLimit;

    /// <summary>Kart ve detay panelinde gösterilen kısa görev özeti.</summary>
    public IEnumerable<string> ObjectiveSummary()
    {
        if (vipTargets > 0) yield return vipTargets > 1 ? $"{vipTargets} hedefi etkisiz hale getir" : vipDescription;
        if (theme == WorldTheme.Canyon) yield return "Konvoy bölgeden çıkmadan vur";
        if (eliminateAll) yield return "Tüm düşmanları etkisiz hale getir";
        if (extraction) yield return "Kaçış noktasına ulaş";
        if (requiredTimeLimit > 0f) yield return $"Süre sınırı: {Mathf.FloorToInt(requiredTimeLimit / 60f)}:{Mathf.FloorToInt(requiredTimeLimit % 60f):00}";
        if (bonusHeadshots > 0) yield return $"BONUS: {bonusHeadshots} kafadan vuruş";
        if (bonusNoAlarm) yield return "BONUS: Alarm çalmasın";
        if (bonusTimeLimit > 0f) yield return $"BONUS: {Mathf.FloorToInt(bonusTimeLimit / 60f)}:{Mathf.FloorToInt(bonusTimeLimit % 60f):00} içinde bitir";
    }
}

/// <summary>Oyundaki tüm leveller (sırayla açılır).</summary>
public static class LevelCatalog
{
    public static readonly IReadOnlyList<LevelInfo> Levels = new List<LevelInfo>
    {
        new LevelInfo
        {
            id = "level_1", title = "İlk Işık", worldName = "Eğitim Sahası", theme = WorldTheme.Training, seed = 1,
            tagline = "Temel eğitim. Nişan al, nefesini tut, tetiği yavaşça çek.",
            briefing = "Düşman devriyeleri bölgeyi tuttu. Tüm düşmanları etkisiz hale getir. Seni fark ederlerse önce uyarı ateşi açar, sonra yaklaşırlar.\n" +
                       "[Sağ tık|{LT}]: dürbün   [Tekerlek|Yön yukarı/aşağı]: yakınlaştırma   [Q/E|Yön sol/sağ]: sıfırlama   [Shift|{LB}]: nefes tut   [F|{RB}]: odaklan   [R|{X}]: şarjör   [1 tüfek, 2 tabanca, 3 boş el (hızlı koşu) ya da tekerlek|{Y}: silah değiştir, basılı tut: boş el (hızlı koşu)]   [B|Yön sol]: mermi kamerası\n" +
                       "[T|Dürbünde {R3}]: işaretle. Mermi uzakta düşer, rüzgârla sürüklenir. Gürültü olaylarında (SES MASKESİ) ateş edersen duyulmazsın.",
            eliminateAll = true, bonusHeadshots = 3, bonusTimeLimit = 180f,
            enemyAccuracy = 0.4f, enemyWarningShots = 3, pressure = 0.5f, enemyGrenades = false,
            windSpeed = 2f, windGust = 0.3f, windDirection = 90f
        },
        new LevelInfo
        {
            id = "level_2", title = "Kum Fırtınası", worldName = "Çöl Karakolu", theme = WorldTheme.Desert, seed = 42,
            tagline = "Kızgın güneşin altında, uzak bir karakol.",
            briefing = "Kayalık sırttan karakolu gözetle. Gözcü kulelerindeki nöbetçilere dikkat: seni görürlerse alarm verirler.\n" +
                       "Eğilerek ([C|{B}]) siperin arkasında saklanabilirsin. Dikkat: bir çatıda keskin nişancı var, dürbününün parlamasını ara.",
            eliminateAll = true, bonusHeadshots = 4, bonusNoAlarm = true,
            windSpeed = 5f, windGust = 0.6f, windDirection = 250f
        },
        new LevelInfo
        {
            id = "level_3", title = "Beyaz Sessizlik", worldName = "Kar Vadisi", theme = WorldTheme.Snow, seed = 7,
            tagline = "Kar, sesleri yutar. Ama seni değil.",
            briefing = "Kırmızı bereli komutan köyde koruma altında. Onu etkisiz hale getir ve tepenin arkasındaki kaçış noktasına ulaş.\n" +
                       "Sis mesafeyi aldatır: dürbünle iyi gözlem yap.",
            vipTargets = 1, vipDescription = "Komutanı etkisiz hale getir", extraction = true,
            bonusNoAlarm = true, bonusTimeLimit = 240f,
            windSpeed = 3f, windGust = 0.4f, windDirection = 100f
        },
        new LevelInfo
        {
            id = "level_4", title = "Paslı Liman", worldName = "Liman", theme = WorldTheme.Harbor, seed = 1337,
            tagline = "Gün batarken konteynerlerin arasında gölgeler dolaşıyor.",
            briefing = "Depo çatısından konteyner sahasını temizle. Konteynerlerin üstündeki gözcüleri öncelikle hallet.\n" +
                       "Konteyner yığınlarından birinin tepesinde bir keskin nişancı bekliyor. Parlama görürsen eğil.",
            eliminateAll = true, bonusHeadshots = 5, bonusNoAlarm = true,
            windSpeed = 6.5f, windGust = 0.5f, windDirection = 275f
        },
        new LevelInfo
        {
            id = "level_5", title = "Gece Yarısı", worldName = "Dağ Üssü", theme = WorldTheme.NightBase, seed = 99,
            tagline = "Projektörler dönüyor. Zaman daralıyor.",
            briefing = "Üsteki iki subayı 5 dakika içinde etkisiz hale getir ve kaçış noktasına ulaş.\n" +
                       "Projektör ışığına yakalanma: ışık seni görürse alarm çalar. Kulelerden birinde keskin nişancı var.",
            vipTargets = 2, extraction = true, requiredTimeLimit = 300f,
            bonusNoAlarm = true, bonusHeadshots = 3,
            windSpeed = 2.5f, windGust = 0.3f, windDirection = 60f
        },
        new LevelInfo
        {
            id = "level_6", title = "Kanyon Yolu", worldName = "Kanyon Geçidi", theme = WorldTheme.Canyon, seed = 2024,
            tagline = "Konvoy durmaz. Senin mermin de durmamalı.",
            briefing = "Komutan, ortadaki açık kasalı kamyonda konvoyla kanyondan geçecek. Konvoy bölgeden çıkmadan onu vur.\n" +
                       "Hareket eden hedefin önüne nişan al: mermi 200 m'yi yaklaşık 0,4 saniyede alır. Konvoy kontrol noktasında kısa süre durur.\n" +
                       "Alarm çalarsa konvoy hızlanıp kaçar. Öndeki aracın motorunu ağır tüfekle parçalarsan konvoy yolda sıkışır. " +
                       "[Z|{B} basılı tut]: yüzüstü yat (ağır tüfeklerde iki ayak açılır).",
            vipTargets = 1, vipDescription = "Konvoydaki komutanı vur",
            bonusNoAlarm = true, bonusHeadshots = 1,
            windSpeed = 4f, windGust = 0.5f, windDirection = 275f
        },
        new LevelInfo
        {
            id = "level_7", title = "Son Tren", worldName = "Sessiz Vadi", theme = WorldTheme.SilentValley, seed = 349, alarmRadius = 300f,
            tagline = "Son tren kalkmadan vadiyi geç.",
            briefing = "Kuzeybatıdaki ormandasın. Köy meydanındaki subayla kuzeydoğu karakolundaki komutanı etkisiz hale getir.\n" +
                       "Vadi 2 km: silahını ona göre seç. İki hedef düşünce tren istasyonunda tahliye ol.\n" +
                       "[M|{VIEW}]: harita. Kırmızı halka hedef, yeşil bayrak tahliye.",
            vipTargets = 2, extraction = true, bonusHeadshots = 3, bonusNoAlarm = true,
            windSpeed = 2.7f, windGust = 0.38f, windDirection = 245f
        },
    };

    /// <summary>Hayatta kalma modu: tepe mevzisini dalga dalga gelen düşmana karşı savun.</summary>
    public static readonly LevelInfo Survival = new LevelInfo
    {
        id = "survival", title = "Son Mevzi", worldName = "Hayatta Kalma", theme = WorldTheme.Survival, seed = 777, survival = true,
        tagline = "Dalgalar bitmez. Sen ne kadar dayanırsın?",
        briefing = "Tepe mevzisini savun. Düşman dalga dalga, farklı yönlerden hücum edecek; siperden sipere ilerleyerek tepeye yaklaşırlar.\n" +
                   "Tepenin dibine ulaşan her asker mevziyi ihlal eder: 3 ihlal ya da ölüm oyunu bitirir. Dalgalar arasında mermi ikmali gelir.\n" +
                   "Uzak kayalıklardaki keskin nişancılara, zırhlı askerlere ve asker taşıyan kamyonlara dikkat. Kamyonu vurup durdurabilirsin.",
        windSpeed = 3f, windGust = 0.45f, windDirection = 120f
    };

    /// <summary>Açık arazi: seed'den üretilen ~1 km'lik savaş artığı bölge. Güneyden kuzeye geçilir.</summary>
    public static LevelInfo Frontier(int seed) => new LevelInfo
    {
        id = "frontier", title = "Cephenin Ötesi", worldName = $"Açık Arazi · Harita {seed}", theme = WorldTheme.Frontier, seed = seed, openWorld = true, alarmRadius = 140f,
        tagline = "Savaş geçti. Onlar kaldı.",
        briefing = "Aracın vuruldu, yaya kaldın. Yol seni kuzeydeki çıkışa götürür ama arada bir zamanlar cephe olan 1 km'lik düşman bölgesi var.\n" +
                   "Tek bir doğru yer yok: sırtlardaki eski nişancı yuvalarını, çan kulesini, harabeleri kullan. Boş yuvalarda mühimmat bulursun, bazılarında ise biri bekliyor.\n" +
                   "Silah sesi yalnızca yakındakileri uyarır. İzini kaybettirirsen işlerine dönerler. Hepsini etkisiz hale getir, sonra çıkışa ulaş.",
        eliminateAll = true, extraction = true, bonusHeadshots = 12, bonusTimeLimit = 2400f,
        windSpeed = 3.5f, windGust = 0.5f, windDirection = 250f
    };

    /// <summary>Denenmiş, sabit harita ("Cephenin Ötesi" düğmesi hep bunu açar).</summary>
    public const int FrontierSeed = 3;

    /// <summary>Atış poligonu: 100-1000 m çelik hedefler, hareketli hedefler, ayarlanabilir rüzgâr/saat/sis, düşman ekleme.</summary>
    public static readonly LevelInfo Range = new LevelInfo
    {
        id = "range", title = "Atış Poligonu", worldName = "Serbest Mod", theme = WorldTheme.Range, seed = 31, sandbox = true,
        tagline = "Rüzgârı sen seç. Mesafeyi sen seç.",
        briefing = "Atış poligonu: 100 m'den 1000 m'ye çelik hedefler ve hareketli hedefler. Vurduğun her hedefin mesafesi ve isabet noktası ekranda yazar.\n" +
                   "[TAB|Yön sağ]: ayar paneli (rüzgâr, günün saati, sis, hareketli hedef hızı, düşman ekleme, sınırsız mermi, ölümsüzlük).\n" +
                   "Sağdaki alanda pasif ya da gerçek düşman ekleyip kendi senaryonu kurabilirsin.",
        windSpeed = 2f, windGust = 0.2f, windDirection = 90f
    };

    public static int Count => Levels.Count;
    public static LevelInfo Get(int index) => Levels[Mathf.Clamp(index, 0, Levels.Count - 1)];

    public static int IndexOf(string id)
    {
        for (int i = 0; i < Levels.Count; i++) if (Levels[i].id == id) return i;
        return -1;
    }
}
