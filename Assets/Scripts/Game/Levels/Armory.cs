using System.Collections.Generic;
using UnityEngine;

public enum ArmoryCategory { Weapon, Scope, Equipment, Skill }

/// <summary>Silah tarzı: tüfeğin görünümünü (ekler) ve davranışını belirler.</summary>
public enum WeaponStyle { BoltAction, SemiAuto, Crossbow, HeavyPenetrator }

/// <summary>Cephanelikteki bir öğe (tüfek, dürbün, ekipman, yetenek).</summary>
public class ArmoryItem
{
    public string id;
    public string name;
    public string description;
    public ArmoryCategory category;
    public int cost;

    // ---- Tüfek ----
    public float muzzleVelocity = 520f;
    public float damage = 100f;
    public int magazine = 5;
    public int reserve = 25;
    public float reloadTime = 2.4f;
    public float fireCooldown = 0.8f;
    public bool boltAction = true;
    public float recoil = 1f;
    public float noise = 1f;
    public float windEffect = 1f;
    public Color tint = Color.white;
    public WeaponStyle style = WeaponStyle.BoltAction;
    /// <summary>Yerçekimi çarpanı (arbalet oku daha yavaş ama hafif).</summary>
    public float gravityScale = 1f;
    /// <summary>Delme gücü (metre). 0 = delmez.</summary>
    public float penetration = 0f;
    /// <summary>Kafa isabeti çarpanı. Tek atışlık tüfeklerde 1; gövdeye tek atmayan DMR'de kafaya öldürsün diye yüksek.</summary>
    public float headMultiplier = 1f;
    /// <summary>Sürgü hızı (1 = 0,6 sn'lik çevrim).</summary>
    public float boltRate = 1f;
    /// <summary>Dürbünüyle ağırlığı (kg): eldeyken yürüme ve koşma hızını belirler.</summary>
    public float weight = Armory.ReferenceWeight;

    /// <summary>Renk tonunun uygulanacağı malzemeler (kundak/gövde). Boşsa modelin kendi dokusu kalır.</summary>
    public string[] paint;
    /// <summary>Kalibre: Resources/Models/Ammo altındaki mermi modellerinin ön adı ("rifle_308" → rifle_308_bullet).</summary>
    public string ammo = "rifle_308";
    /// <summary>Yeni nesil modeller: Resources/Arsenal/Built altındaki prefabın adı. Boşsa WeaponModels'taki model.</summary>
    public string model;
    /// <summary>Dürbüne geçiş süresi (sn).</summary>
    public float ads = 0.18f;
    /// <summary>Denge: büyükse dürbün daha az sallanır ve daha çabuk oturur.</summary>
    public float stability = 1f;
    /// <summary>Peş peşe atışta her merminin eklediği sapma (derece).</summary>
    public float burstSpread;
    /// <summary>Susturucusu namluya gömülü: ayrıca susturucu takılmaz.</summary>
    public bool integralSuppressor;
    /// <summary>Kredi yetmez: son rütbe ve bitmiş hikâye de gerekir.</summary>
    public bool legendary;

    // ---- Dürbün ----
    public float[] magnifications;

    /// <summary>Takılıp çıkarılabilir mi (susturucu)? Değilse satın alınınca hep etkindir.</summary>
    public bool toggleable;
}

/// <summary>Cephanelik kataloğu.</summary>
public static class Armory
{
    public static readonly IReadOnlyList<ArmoryItem> Items = new List<ArmoryItem>
    {
        // ---------------- Tüfekler ----------------
        new ArmoryItem
        {
            id = "rifle_m40", name = "M40 Avcı", category = ArmoryCategory.Weapon, cost = 0,
            description = "Güvenilir sürgülü tüfek. Dengeli hasar, makul düşüş.",
            muzzleVelocity = 520f, damage = 100f, magazine = 5, reserve = 25, reloadTime = 2.4f, fireCooldown = 1f,
            recoil = 1f, noise = 1f, windEffect = 1f
        },
        new ArmoryItem
        {
            id = "rifle_dmr", name = "Yaban Kedisi DMR", category = ArmoryCategory.Weapon, cost = 2500, style = WeaponStyle.SemiAuto,
            description = "Yarı otomatik: hızlı takip atışları, 10'luk şarjör. Gövdeye tek atışta öldürmez, kafaya öldürür.",
            weight = 5.9f, muzzleVelocity = 600f, damage = 70f, headMultiplier = 1.5f, magazine = 10, reserve = 40, reloadTime = 2.2f, fireCooldown = 0.3f,
            boltAction = false, recoil = 0.6f, noise = 0.9f, windEffect = 1f, tint = new Color(0.42f, 0.37f, 0.27f)
        },
        new ArmoryItem
        {
            id = "rifle_338", ammo = "rifle_338", name = "Kartal .338", category = ArmoryCategory.Weapon, cost = 4500, style = WeaponStyle.HeavyPenetrator, penetration = 0.35f,
            description = "Hızlı mermi: uzakta çok daha az düşer, rüzgârdan az etkilenir. İnce siperleri ve bir düşmanı delip geçer.",
            weight = 7.4f, muzzleVelocity = 760f, damage = 150f, magazine = 5, reserve = 25, reloadTime = 2.8f, fireCooldown = 1.1f,
            recoil = 1.4f, noise = 1.2f, windEffect = 0.7f, tint = new Color(0.33f, 0.38f, 0.27f)
        },
        new ArmoryItem
        {
            id = "rifle_50", ammo = "rifle_50", name = "Titan .50", category = ArmoryCategory.Weapon, cost = 8000, style = WeaponStyle.HeavyPenetrator, penetration = 1.2f,
            description = "Devasa hasar, neredeyse dümdüz uçuş. Duvarları ve sıraya girmiş düşmanları delip geçer. Çok gürültülü.",
            weight = 13.5f, muzzleVelocity = 850f, damage = 250f, magazine = 3, reserve = 18, reloadTime = 3.4f, fireCooldown = 1.6f,
            recoil = 2f, noise = 1.6f, windEffect = 0.6f, tint = new Color(0.36f, 0.33f, 0.27f), boltRate = 0.85f
        },

        new ArmoryItem
        {
            id = "rifle_scout", name = "Çoban Keşif", category = ArmoryCategory.Weapon, cost = 1800,
            description = "Hafif ahşap tüfek: hızlı sürgü, az tepme, daha sessiz. Mermisi yavaş, uzakta çok düşer.",
            weight = 3.4f, muzzleVelocity = 430f, damage = 100f, magazine = 4, reserve = 28, reloadTime = 2f, fireCooldown = 0.75f,
            recoil = 0.75f, noise = 0.75f, windEffect = 1.15f, tint = new Color(0.42f, 0.27f, 0.16f), boltRate = 1.35f,
            paint = new[] { "DarkWood" }
        },
        new ArmoryItem
        {
            id = "rifle_300", ammo = "rifle_338", name = "Bozkurt .300", category = ArmoryCategory.Weapon, cost = 3600,
            description = "Uzun menzil tüfeği: hızlı mermi, 7'lik şarjör. Zırhlı gövdeyi yine tek atışta delemez.",
            weight = 6.2f, muzzleVelocity = 660f, damage = 120f, magazine = 7, reserve = 28, reloadTime = 2.7f, fireCooldown = 1.1f,
            recoil = 1.2f, noise = 1.1f, windEffect = 0.85f, tint = new Color(0.4f, 0.42f, 0.45f), boltRate = 0.95f,
            paint = new[] { "LightMetal" }
        },

        new ArmoryItem
        {
            id = "rifle_crossbow", name = "Sessiz Arbalet", category = ArmoryCategory.Weapon, cost = 3000, style = WeaponStyle.Crossbow,
            description = "Neredeyse sessiz (~10 m). Yavaş ve kavisli uçan oklar hedefe saplanır. Tek atış, susturucu gerekmez.",
            weight = 3.2f, muzzleVelocity = 150f, damage = 130f, magazine = 1, reserve = 20, reloadTime = 1.7f, fireCooldown = 0.2f,
            boltAction = false, recoil = 0.35f, noise = 0.06f, windEffect = 1.3f, gravityScale = 0.5f, tint = new Color(0.55f, 0.42f, 0.3f)
        },

        new ArmoryItem
        {
            id = "rifle_karakulak", model = "Karakulak", name = "KARAKULAK K-17", category = ArmoryCategory.Weapon, cost = 4200,
            description = "Yarı otomatik nişancı tüfeği. VIPER kadar hızlı değil ama daha dengeli: seri atışta az dağılır.",
            style = WeaponStyle.SemiAuto, boltAction = false, burstSpread = 0.2f, weight = 5.4f,
            muzzleVelocity = 660f, damage = 78f, headMultiplier = 1.4f, magazine = 10, reserve = 40, reloadTime = 2.4f, fireCooldown = 0.32f,
            recoil = 0.72f, noise = 0.95f, windEffect = 1.05f, stability = 1.1f, ads = 0.19f
        },
        new ArmoryItem
        {
            id = "rifle_viper", model = "Viper", name = "VIPER X7", category = ArmoryCategory.Weapon, cost = 5500,
            description = "Hızlı takip atışları için yarı otomatik. Peş peşe ateş ettikçe sapması artar.",
            style = WeaponStyle.SemiAuto, boltAction = false, burstSpread = 0.41f, weight = 5.6f,
            muzzleVelocity = 680f, damage = 85f, headMultiplier = 1.3f, magazine = 12, reserve = 36, reloadTime = 2.68f, fireCooldown = 0.265f,
            recoil = 0.88f, noise = 1.02f, windEffect = 1.15f, stability = 0.77f, ads = 0.175f
        },
        new ArmoryItem
        {
            id = "rifle_raven", model = "Raven", name = "RAVEN SCOUT", category = ArmoryCategory.Weapon, cost = 6500,
            description = "Kısa ve hafif: en hızlı nişan, hızlı koşu. Dürbünde daha çok sallanır.",
            weight = 3.6f, boltRate = 1.2f,
            muzzleVelocity = 720f, damage = 105f, magazine = 6, reserve = 24, reloadTime = 2.23f, fireCooldown = 0.73f,
            recoil = 1.06f, noise = 0.97f, windEffect = 1.03f, stability = 0.72f, ads = 0.115f
        },
        new ArmoryItem
        {
            id = "rifle_phantom", model = "Phantom", name = "PHANTOM S", category = ArmoryCategory.Weapon, cost = 7500,
            description = "Susturucusu namluya gömülü: atışı ~30 m'den duyulur, alev çıkarmaz. Mermisi rüzgâra duyarlı.",
            integralSuppressor = true, weight = 6f,
            muzzleVelocity = 590f, damage = 115f, magazine = 5, reserve = 25, reloadTime = 2.7f, fireCooldown = 0.94f,
            recoil = 0.76f, noise = 0.165f, windEffect = 1.24f, stability = 1.05f, ads = 0.21f
        },
        new ArmoryItem
        {
            id = "rifle_glacier", model = "Glacier", name = "GLACIER .338", category = ArmoryCategory.Weapon, cost = 11000,
            description = "Çok uzun menzil ve en az salınım. Nişan alması yavaş, taşıması ağır.",
            ammo = "rifle_338", style = WeaponStyle.HeavyPenetrator, penetration = 0.5f, weight = 7.9f, boltRate = 0.9f,
            muzzleVelocity = 820f, damage = 175f, magazine = 5, reserve = 20, reloadTime = 3.16f, fireCooldown = 1.29f,
            recoil = 1.42f, noise = 1.3f, windEffect = 0.49f, stability = 1.55f, ads = 0.29f
        },
        new ArmoryItem
        {
            id = "rifle_behemoth", model = "Behemoth", name = "BEHEMOTH .50", category = ArmoryCategory.Weapon, cost = 15000,
            description = "En yüksek tek atış hasarı, kalın duvarları deler. İki mermi, uzun doldurma, çok ağır.",
            ammo = "rifle_50", style = WeaponStyle.HeavyPenetrator, penetration = 1.35f, weight = 14.5f, boltRate = 0.8f,
            muzzleVelocity = 800f, damage = 310f, magazine = 2, reserve = 14, reloadTime = 4.6f, fireCooldown = 2.24f,
            recoil = 2.3f, noise = 1.85f, windEffect = 0.72f, stability = 0.92f, ads = 0.39f
        },
        new ArmoryItem
        {
            id = "rifle_eclipse", model = "Eclipse", name = "ECLIPSE X1", category = ArmoryCategory.Weapon, cost = 25000,
            description = "En hızlı mermi, kalan mermiyi gösteren ekran. Son rütbe ve bitmiş hikâye ister.",
            legendary = true, ammo = "rifle_338", style = WeaponStyle.HeavyPenetrator, penetration = 0.74f, weight = 9f, boltRate = 0.9f,
            muzzleVelocity = 950f, damage = 210f, magazine = 5, reserve = 20, reloadTime = 3.85f, fireCooldown = 1.48f,
            recoil = 1.57f, noise = 1.24f, windEffect = 0.43f, stability = 1.43f, ads = 0.32f
        },

        // ---------------- Dürbünler ----------------
        new ArmoryItem
        {
            id = "scope_std", name = "Standart 4-12x", category = ArmoryCategory.Scope, cost = 0,
            description = "Her işe yarayan dengeli büyütme.", magnifications = new[] { 4f, 6f, 8f, 12f }
        },
        new ArmoryItem
        {
            id = "scope_tac", name = "Taktik 2-8x", category = ArmoryCategory.Scope, cost = 1200,
            description = "Geniş görüş: yakın ve orta mesafede düşmanları bulmak çok daha kolay.", magnifications = new[] { 2f, 4f, 6f, 8f }
        },
        new ArmoryItem
        {
            id = "scope_long", name = "Uzun Menzil 6-20x", category = ArmoryCategory.Scope, cost = 2000,
            description = "Uzak hedefler için yüksek büyütme. Nefes salınımı daha belirgin.", magnifications = new[] { 6f, 10f, 14f, 20f }
        },

        // ---------------- Ekipman ----------------
        new ArmoryItem
        {
            id = "eq_suppressor", name = "Susturucu", category = ArmoryCategory.Equipment, cost = 1500, toggleable = true,
            description = "Atış sesi ~30 m'den duyulur. Mermi hızını %13 düşürür (biraz daha fazla düşüş)."
        },
        new ArmoryItem
        {
            id = "eq_extmag", name = "Geniş şarjör", category = ArmoryCategory.Equipment, cost = 1200,
            description = "Şarjör kapasitesi +2."
        },
        new ArmoryItem
        {
            id = "eq_ammo", name = "Ek fişeklik", category = ArmoryCategory.Equipment, cost = 800,
            description = "Yedek mermi +15."
        },

        // ---------------- Yetenekler ----------------
        new ArmoryItem
        {
            id = "sk_breath", name = "Derin nefes", category = ArmoryCategory.Skill, cost = 1000,
            description = "Nefesini %60 daha uzun tutarsın, daha hızlı toparlanırsın."
        },
        new ArmoryItem
        {
            id = "sk_focus", name = "Odak eğitimi", category = ArmoryCategory.Skill, cost = 1200,
            description = "Odak (ağır çekim) süresi %60 artar, daha hızlı dolar."
        },
        new ArmoryItem
        {
            id = "sk_armor", name = "Zırhlı yelek", category = ArmoryCategory.Skill, cost = 1600,
            description = "Can 100'den 140'a çıkar."
        },
    };

    /// <summary>Bu ağırlıkta (M40) hız değişmez; hafifi hızlandırır, ağırı yavaşlatır.</summary>
    public const float ReferenceWeight = 5.5f;
    public static float WalkFactor(float kg) => Mathf.Clamp(1f + (ReferenceWeight - kg) * 0.017f, 0.8f, 1.1f);
    public static float SprintFactor(float kg) => Mathf.Clamp(1f + (ReferenceWeight - kg) * 0.027f, 0.75f, 1.15f);

    public static ArmoryItem Get(string id)
    {
        foreach (ArmoryItem i in Items) if (i.id == id) return i;
        return null;
    }

    public static IEnumerable<ArmoryItem> InCategory(ArmoryCategory c)
    {
        foreach (ArmoryItem i in Items) if (i.category == c) yield return i;
    }

    public static string StyleName(WeaponStyle s) => s switch
    {
        WeaponStyle.SemiAuto => "Yarı otomatik",
        WeaponStyle.Crossbow => "Arbalet",
        WeaponStyle.HeavyPenetrator => "Ağır delici",
        _ => "Sürgülü"
    };

    public static string CategoryName(ArmoryCategory c) => c switch
    {
        ArmoryCategory.Weapon => "TÜFEKLER",
        ArmoryCategory.Scope => "DÜRBÜNLER",
        ArmoryCategory.Equipment => "EKİPMAN",
        _ => "YETENEKLER"
    };
}

/// <summary>Bir görev için seçilmiş donanım.</summary>
public struct Loadout
{
    public ArmoryItem weapon;
    public ArmoryItem scope;
    public bool suppressor;
    public int extraMagazine;
    public int extraReserve;
    public float breathMultiplier;
    public float focusMultiplier;
    public float maxHealth;

    // ---- Kariyer (yetenek ağacı + silah ustalığı) ----
    public float settleMultiplier;     // dürbün oturma süresi ve quickscope sapması
    public float swayMultiplier;       // dürbün salınımı
    public float noiseMultiplier;      // atışın duyulma mesafesi
    public float reloadMultiplier;     // şarjör değiştirme süresi
    public float reserveMultiplier;    // yedek mermi
    public float recoilMultiplier;     // tepme
    public float damageMultiplier;     // hasar
    public float penetrationBonus;     // ek delme (metre)
    public Color? tintOverride;        // ustalık kaplaması
}

/// <summary>Kredi, satın alınanlar ve seçili donanım (kalıcı).</summary>
public static class Progression
{
    const string CreditsKey = "prog_credits";
    const string OwnedPrefix = "prog_owned_";
    const string WeaponKey = "prog_weapon";
    const string ScopeKey = "prog_scope";
    const string SuppressorKey = "loadout_suppressor";

    public static int Credits => PlayerPrefs.GetInt(CreditsKey, 0);

    public static void AddCredits(int amount)
    {
        PlayerPrefs.SetInt(CreditsKey, Mathf.Max(0, Credits + amount));
        PlayerPrefs.Save();
    }

    public static bool Owns(string id)
    {
        ArmoryItem item = Armory.Get(id);
        return item != null && (item.cost == 0 || PlayerPrefs.GetInt(OwnedPrefix + id, 0) == 1);
    }

    /// <summary>Kredi dışındaki şartlar tamam mı? (Efsanevi silah: son rütbe + bitmiş hikâye.)</summary>
    public static bool Eligible(ArmoryItem item)
    {
        if (item == null) return false;
        if (!item.legendary) return true;
        return Career.Level >= Career.MaxLevel && StoryDone() == LevelCatalog.Count;
    }

    /// <summary>Kaç hikâye bölümü gerçekten bitirildi?</summary>
    public static int StoryDone()
    {
        int done = 0;
        foreach (LevelInfo level in LevelCatalog.Levels) if (LevelProgress.IsCompleted(level.id)) done++;
        return done;
    }

    /// <summary>Satın alır (kredi yetmiyorsa ya da kilitliyse false).</summary>
    public static bool Buy(string id)
    {
        ArmoryItem item = Armory.Get(id);
        if (!Eligible(item) || Owns(id) || Credits < item.cost) return false;
        PlayerPrefs.SetInt(CreditsKey, Credits - item.cost);
        PlayerPrefs.SetInt(OwnedPrefix + id, 1);
        // Yeni alınan tüfek/dürbün otomatik seçilir, susturucu takılır
        if (item.category == ArmoryCategory.Weapon) PlayerPrefs.SetString(WeaponKey, id);
        if (item.category == ArmoryCategory.Scope) PlayerPrefs.SetString(ScopeKey, id);
        if (item.toggleable) PlayerPrefs.SetInt(SuppressorKey, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static string EquippedWeaponId
    {
        get { string id = PlayerPrefs.GetString(WeaponKey, "rifle_m40"); return Owns(id) ? id : "rifle_m40"; }
        set { if (Owns(value)) { PlayerPrefs.SetString(WeaponKey, value); PlayerPrefs.Save(); } }
    }

    public static string EquippedScopeId
    {
        get { string id = PlayerPrefs.GetString(ScopeKey, "scope_std"); return Owns(id) ? id : "scope_std"; }
        set { if (Owns(value)) { PlayerPrefs.SetString(ScopeKey, value); PlayerPrefs.Save(); } }
    }

    /// <summary>Susturucu takılı mı (sahip olmak gerekir).</summary>
    public static bool SuppressorEquipped
    {
        get => Owns("eq_suppressor") && PlayerPrefs.GetInt(SuppressorKey, 0) == 1;
        set { PlayerPrefs.SetInt(SuppressorKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool IsEquipped(ArmoryItem item)
    {
        switch (item.category)
        {
            case ArmoryCategory.Weapon: return EquippedWeaponId == item.id;
            case ArmoryCategory.Scope: return EquippedScopeId == item.id;
            default: return item.toggleable ? SuppressorEquipped : Owns(item.id);
        }
    }

    public static Loadout Current()
    {
        var l = new Loadout
        {
            weapon = Armory.Get(EquippedWeaponId),
            scope = Armory.Get(EquippedScopeId),
            suppressor = SuppressorEquipped,
            extraMagazine = Owns("eq_extmag") ? 2 : 0,
            extraReserve = Owns("eq_ammo") ? 15 : 0,
            breathMultiplier = Owns("sk_breath") ? 1.6f : 1f,
            focusMultiplier = Owns("sk_focus") ? 1.6f : 1f,
            maxHealth = Owns("sk_armor") ? 140f : 100f,
            settleMultiplier = 1f,
            swayMultiplier = 1f,
            noiseMultiplier = 1f,
            reloadMultiplier = 1f,
            reserveMultiplier = 1f,
            recoilMultiplier = 1f,
            damageMultiplier = 1f
        };
        if (l.weapon != null) l.swayMultiplier /= l.weapon.stability;
        Career.ApplyTo(ref l);
        return l;
    }

    /// <summary>Tüm satın almaları ve krediyi sıfırlar.</summary>
    public static void Reset()
    {
        PlayerPrefs.DeleteKey(CreditsKey);
        foreach (ArmoryItem i in Armory.Items) PlayerPrefs.DeleteKey(OwnedPrefix + i.id);
        PlayerPrefs.DeleteKey(WeaponKey);
        PlayerPrefs.DeleteKey(ScopeKey);
        PlayerPrefs.DeleteKey(SuppressorKey);
        PlayerPrefs.Save();
    }
}
