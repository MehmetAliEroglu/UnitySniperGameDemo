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
    public string model;
    public bool legendary;
    public float mobility = 1f, stability = 1f, ads = 0.18f, burstSpread;
    public Color tint = Color.white;
    public WeaponStyle style = WeaponStyle.BoltAction;
    /// <summary>Yerçekimi çarpanı (arbalet oku daha yavaş ama hafif).</summary>
    public float gravityScale = 1f;
    /// <summary>Delme gücü (metre). 0 = delmez.</summary>
    public float penetration = 0f;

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
            muzzleVelocity = 520f, damage = 100f, magazine = 5, reserve = 25, reloadTime = 2.4f, fireCooldown = 0.8f,
            recoil = 1f, noise = 1f, windEffect = 1f
        },
        new ArmoryItem
        {
            id = "rifle_dmr", name = "Yaban Kedisi DMR", category = ArmoryCategory.Weapon, cost = 2500, style = WeaponStyle.SemiAuto,
            description = "Yarı otomatik: hızlı takip atışları, 10'luk şarjör. Gövdeye tek atışta öldürmez, kafaya öldürür.",
            muzzleVelocity = 600f, damage = 70f, magazine = 10, reserve = 40, reloadTime = 2.2f, fireCooldown = 0.3f,
            boltAction = false, recoil = 0.6f, noise = 0.9f, windEffect = 1f, tint = new Color(0.85f, 0.78f, 0.62f)
        },
        new ArmoryItem
        {
            id = "rifle_338", name = "Kartal .338", category = ArmoryCategory.Weapon, cost = 4500, style = WeaponStyle.HeavyPenetrator, penetration = 0.35f,
            description = "Hızlı mermi: uzakta çok daha az düşer, rüzgârdan az etkilenir. İnce siperleri ve bir düşmanı delip geçer.",
            muzzleVelocity = 760f, damage = 150f, magazine = 5, reserve = 25, reloadTime = 2.8f, fireCooldown = 1.1f,
            recoil = 1.4f, noise = 1.2f, windEffect = 0.7f, tint = new Color(0.55f, 0.6f, 0.65f)
        },
        new ArmoryItem
        {
            id = "rifle_50", name = "Titan .50", category = ArmoryCategory.Weapon, cost = 8000, style = WeaponStyle.HeavyPenetrator, penetration = 1.2f,
            description = "Devasa hasar, neredeyse dümdüz uçuş. Duvarları ve sıraya girmiş düşmanları delip geçer. Çok gürültülü.",
            muzzleVelocity = 850f, damage = 250f, magazine = 3, reserve = 18, reloadTime = 3.4f, fireCooldown = 1.6f,
            recoil = 2f, noise = 1.6f, windEffect = 0.6f, tint = new Color(0.35f, 0.35f, 0.38f)
        },

        new ArmoryItem
        {
            id = "rifle_crossbow", name = "Sessiz Arbalet", category = ArmoryCategory.Weapon, cost = 3000, style = WeaponStyle.Crossbow,
            description = "Neredeyse sessiz (~10 m). Yavaş ve kavisli uçan oklar hedefe saplanır. Tek atış, susturucu gerekmez.",
            muzzleVelocity = 150f, damage = 130f, magazine = 1, reserve = 20, reloadTime = 1.7f, fireCooldown = 0.2f,
            boltAction = false, recoil = 0.35f, noise = 0.06f, windEffect = 1.3f, gravityScale = 0.5f, tint = new Color(0.55f, 0.42f, 0.3f)
        },

        new ArmoryItem
        {
            id = "rifle_viper", name = "VIPER X7", category = ArmoryCategory.Weapon, cost = 5500,
            model = "Viper", style = WeaponStyle.SemiAuto, description = "Yarı otomatik DMR. Hızlı takip atışları sapmayı artırır.",
            muzzleVelocity = 680f, damage = 85f, magazine = 12, reserve = 36, reloadTime = 2.68f, fireCooldown = 0.265f,
            recoil = 0.88f, noise = 1.02f, windEffect = 1.15f, penetration = 0f,
            mobility = 1f, stability = 0.77f, ads = 0.175f, boltAction = false, burstSpread = 0.41f
        },
        new ArmoryItem
        {
            id = "rifle_phantom", name = "PHANTOM S", category = ArmoryCategory.Weapon, cost = 7500,
            model = "Phantom", style = WeaponStyle.BoltAction, description = "Sessiz atış. Uzakta rüzgâra daha duyarlı.",
            muzzleVelocity = 590f, damage = 115f, magazine = 5, reserve = 25, reloadTime = 2.7f, fireCooldown = 0.94f,
            recoil = 0.76f, noise = 0.165f, windEffect = 1.24f, penetration = 0f,
            mobility = 0.96f, stability = 1.05f, ads = 0.21f,
        },
        new ArmoryItem
        {
            id = "rifle_raven", name = "RAVEN SCOUT", category = ArmoryCategory.Weapon, cost = 6500,
            model = "Raven", style = WeaponStyle.BoltAction, description = "Hafif gövde ve hızlı nişan. Düşük denge.",
            muzzleVelocity = 720f, damage = 105f, magazine = 6, reserve = 24, reloadTime = 2.23f, fireCooldown = 0.73f,
            recoil = 1.06f, noise = 0.97f, windEffect = 1.03f, penetration = 0f,
            mobility = 1.12f, stability = 0.72f, ads = 0.115f,
        },
        new ArmoryItem
        {
            id = "rifle_glacier", name = "GLACIER .338", category = ArmoryCategory.Weapon, cost = 11000,
            model = "Glacier", style = WeaponStyle.HeavyPenetrator, description = "Uzun menzil ve düşük salınım. Yavaş nişan.",
            muzzleVelocity = 820f, damage = 175f, magazine = 5, reserve = 20, reloadTime = 3.16f, fireCooldown = 1.29f,
            recoil = 1.42f, noise = 1.3f, windEffect = 0.49f, penetration = 0.5f,
            mobility = 0.83f, stability = 1.55f, ads = 0.29f,
        },
        new ArmoryItem
        {
            id = "rifle_behemoth", name = "BEHEMOTH .50", category = ArmoryCategory.Weapon, cost = 15000,
            model = "Behemoth", style = WeaponStyle.HeavyPenetrator, description = "En yüksek tek atış hasarı. İki atış ve uzun doldurma.",
            muzzleVelocity = 800f, damage = 310f, magazine = 2, reserve = 14, reloadTime = 4.6f, fireCooldown = 2.24f,
            recoil = 2.3f, noise = 1.85f, windEffect = 0.72f, penetration = 1.35f,
            mobility = 0.65f, stability = 0.92f, ads = 0.39f,
        },
        new ArmoryItem
        {
            id = "rifle_eclipse", name = "ECLIPSE X1", category = ArmoryCategory.Weapon, cost = 25000,
            model = "Eclipse", style = WeaponStyle.HeavyPenetrator, description = "Titanyum ve karbon. Yüksek hız, ağır gövde ve uzun doldurma.",
            muzzleVelocity = 950f, damage = 210f, magazine = 5, reserve = 20, reloadTime = 3.85f, fireCooldown = 1.48f,
            recoil = 1.57f, noise = 1.24f, windEffect = 0.43f, penetration = 0.74f,
            mobility = 0.76f, stability = 1.43f, ads = 0.32f, legendary = true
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

    /// <summary>Satın alır (kredi yetmiyorsa false).</summary>
    public static bool Eligible(ArmoryItem item)
    {
        if (item == null) return false;
        if (!item.legendary) return true;
        if (Career.Level < Career.MaxLevel) return false;
        foreach (var level in LevelCatalog.Levels)
            if (!LevelProgress.IsCompleted(level.id)) return false;
        return true;
    }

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
        l.swayMultiplier /= l.weapon.stability;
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
