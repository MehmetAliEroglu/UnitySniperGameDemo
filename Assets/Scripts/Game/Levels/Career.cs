using System.Collections.Generic;
using UnityEngine;

public enum SkillBranch { Marksman, Shadow, Tactician }

/// <summary>Yetenek ağacındaki bir yetenek. Aynı daldaki bir önceki yetenek açılmadan açılamaz.</summary>
public class SkillDef
{
    public string id, name, description;
    public SkillBranch branch;
    public int tier;     // 1-4
    public int cost = 1;
}

/// <summary>Meydan okuma: bir sayaç hedefe ulaşınca tamamlanır, ödül verir.</summary>
public class ChallengeDef
{
    public string id, name, description, counter;
    public int goal = 1;
    public int rewardXp, rewardCredits;
}

/// <summary>
/// Oyuncunun kariyeri (kalıcı): tecrübe puanı ve rütbe, yetenek puanları ve ağacı, silah ustalığı,
/// meydan okumalar ve kişisel rekorlar. Kredi ve satın almalar Progression'dadır.
/// </summary>
public static class Career
{
    const string Prefix = "career_";

    // =====================================================================
    #region Rütbe
    public static readonly string[] Ranks =
    {
        "Er", "Onbaşı", "Çavuş", "Uzman Çavuş", "Üstçavuş", "Başçavuş", "Astsubay", "Asteğmen",
        "Teğmen", "Üsteğmen", "Yüzbaşı", "Binbaşı", "Yarbay", "Albay", "Tuğgeneral"
    };

    public static int MaxLevel => Ranks.Length;

    /// <summary>Seviyeye (1'den başlar) ulaşmak için gereken toplam XP.</summary>
    public static int XpForLevel(int level)
    {
        int i = Mathf.Clamp(level, 1, MaxLevel) - 1;
        return 400 * i + 150 * i * i;
    }

    public static int Xp => PlayerPrefs.GetInt(Prefix + "xp", 0);

    public static int LevelFor(int xp)
    {
        int level = 1;
        while (level < MaxLevel && xp >= XpForLevel(level + 1)) level++;
        return level;
    }

    public static int Level => LevelFor(Xp);
    public static string RankName(int level) => Ranks[Mathf.Clamp(level, 1, MaxLevel) - 1];

    /// <summary>Bu seviyedeki ilerleme (0-1).</summary>
    public static float LevelProgress(int xp)
    {
        int level = LevelFor(xp);
        if (level >= MaxLevel) return 1f;
        int a = XpForLevel(level), b = XpForLevel(level + 1);
        return Mathf.Clamp01((xp - a) / (float)(b - a));
    }

    /// <summary>XP ekler; kaç seviye atlandığını döndürür (her seviye 1 yetenek puanı).</summary>
    public static int AddXp(int amount)
    {
        if (amount <= 0) return 0;
        int before = Level;
        PlayerPrefs.SetInt(Prefix + "xp", Xp + amount);
        PlayerPrefs.Save();
        return Level - before;
    }
    #endregion

    // =====================================================================
    #region Yetenek ağacı
    public static readonly IReadOnlyList<SkillDef> Skills = new List<SkillDef>
    {
        // ---- Nişancı ----
        new SkillDef { id = "mk_breath", branch = SkillBranch.Marksman, tier = 1, name = "Sakin Nefes",
            description = "Nefes tutma süresi %40 uzar." },
        new SkillDef { id = "mk_settle", branch = SkillBranch.Marksman, tier = 2, name = "Hızlı Odak",
            description = "Dürbün yarı sürede oturur, quickscope sapması yarıya iner." },
        new SkillDef { id = "mk_steady", branch = SkillBranch.Marksman, tier = 3, name = "Sağlam El",
            description = "Dürbün salınımı %30 azalır." },
        new SkillDef { id = "mk_bullettime", branch = SkillBranch.Marksman, tier = 4, cost = 2, name = "Mermi Zamanı",
            description = "Odaklanma (yavaş çekim) süresi %60 uzar, daha hızlı dolar." },

        // ---- Gölge ----
        new SkillDef { id = "sh_quiet", branch = SkillBranch.Shadow, tier = 1, name = "Sessiz Adım",
            description = "Düşmanlar seni %25 daha geç fark eder." },
        new SkillDef { id = "sh_jammer", branch = SkillBranch.Shadow, tier = 2, name = "Telsiz Bozucu",
            description = "Seni gören askerin telsizle alarm vermesi iki kat uzun sürer." },
        new SkillDef { id = "sh_camo", branch = SkillBranch.Shadow, tier = 3, name = "Toprak Kamuflaj",
            description = "Yüzüstü yatarken neredeyse görünmezsin (fark edilme %40 daha yavaş)." },
        new SkillDef { id = "sh_ghost", branch = SkillBranch.Shadow, tier = 4, cost = 2, name = "Hayalet",
            description = "Atışlarının duyulma mesafesi %40 kısalır." },

        // ---- Taktisyen ----
        new SkillDef { id = "tc_reload", branch = SkillBranch.Tactician, tier = 1, name = "Hızlı Şarjör",
            description = "Şarjör değiştirme %25 hızlanır." },
        new SkillDef { id = "tc_ammo", branch = SkillBranch.Tactician, tier = 2, name = "Mühimmat Kemeri",
            description = "Yedek mermi %50 artar." },
        new SkillDef { id = "tc_armor", branch = SkillBranch.Tactician, tier = 3, name = "Kevlar Astar",
            description = "Can +30." },
        new SkillDef { id = "tc_ap", branch = SkillBranch.Tactician, tier = 4, cost = 2, name = "Zırh Delici Uç",
            description = "Tüm tüfeklerin mermisi ince siperleri ve bir düşmanı delip geçer (+0,25 m delme)." },
    };

    public static SkillDef GetSkill(string id)
    {
        foreach (SkillDef s in Skills) if (s.id == id) return s;
        return null;
    }

    public static bool HasSkill(string id) => PlayerPrefs.GetInt(Prefix + "skill_" + id, 0) == 1;

    /// <summary>Kazanılan toplam yetenek puanı: ikinci rütbeden itibaren her rütbe 1 puan.</summary>
    public static int SkillPointsEarned => Level - 1;

    public static int SkillPointsSpent
    {
        get
        {
            int spent = 0;
            foreach (SkillDef s in Skills) if (HasSkill(s.id)) spent += s.cost;
            return spent;
        }
    }

    public static int SkillPoints => Mathf.Max(0, SkillPointsEarned - SkillPointsSpent);

    /// <summary>Aynı daldaki bir önceki yetenek açık mı?</summary>
    public static bool IsSkillAvailable(SkillDef s)
    {
        if (s.tier <= 1) return true;
        foreach (SkillDef o in Skills)
            if (o.branch == s.branch && o.tier == s.tier - 1) return HasSkill(o.id);
        return true;
    }

    public static bool UnlockSkill(string id)
    {
        SkillDef s = GetSkill(id);
        if (s == null || HasSkill(id) || !IsSkillAvailable(s) || SkillPoints < s.cost) return false;
        PlayerPrefs.SetInt(Prefix + "skill_" + id, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static string BranchName(SkillBranch b) => b switch
    {
        SkillBranch.Marksman => "NİŞANCI",
        SkillBranch.Shadow => "GÖLGE",
        _ => "TAKTİSYEN"
    };
    #endregion

    // =====================================================================
    #region Silah ustalığı
    /// <summary>Ustalık seviyeleri için gereken puan (öldürme 1, kafadan +1, 200 m üstü +1).</summary>
    public static readonly int[] MasteryThresholds = { 6, 18, 36, 60 };
    public static readonly string[] MasteryRewards =
    {
        "Çöl kaplaması",
        "Şarjör değiştirme %10 hızlı",
        "Orman kaplaması + tepme %15 az",
        "Altın kaplama + hasar %10 fazla"
    };
    public static readonly string[] CamoNames = { "Standart", "Çöl", "Orman", "Altın" };
    static readonly Color[] CamoColors =
    {
        Color.white, new Color(0.86f, 0.72f, 0.5f), new Color(0.42f, 0.5f, 0.32f), new Color(1f, 0.8f, 0.35f)
    };

    public static int MasteryPoints(string weaponId) => PlayerPrefs.GetInt(Prefix + "mastery_" + weaponId, 0);

    public static int MasteryLevel(int points)
    {
        int level = 0;
        while (level < MasteryThresholds.Length && points >= MasteryThresholds[level]) level++;
        return level;
    }

    public static int MasteryLevel(string weaponId) => MasteryLevel(MasteryPoints(weaponId));

    /// <summary>Ustalık puanı ekler; yeni seviyeyi döndürür.</summary>
    public static int AddMastery(string weaponId, int points)
    {
        if (string.IsNullOrEmpty(weaponId) || points <= 0) return MasteryLevel(weaponId);
        PlayerPrefs.SetInt(Prefix + "mastery_" + weaponId, MasteryPoints(weaponId) + points);
        PlayerPrefs.Save();
        return MasteryLevel(weaponId);
    }

    /// <summary>Açılmış kaplamalar: 0 standart, 1 çöl (usta 1), 2 orman (usta 3), 3 altın (usta 4).</summary>
    public static bool IsCamoUnlocked(string weaponId, int camo)
    {
        int m = MasteryLevel(weaponId);
        return camo switch { 0 => true, 1 => m >= 1, 2 => m >= 3, 3 => m >= 4, _ => false };
    }

    public static int SelectedCamo(string weaponId)
    {
        int c = PlayerPrefs.GetInt(Prefix + "camo_" + weaponId, 0);
        return IsCamoUnlocked(weaponId, c) ? c : 0;
    }

    /// <summary>Sıradaki açık kaplamaya geçer.</summary>
    public static void CycleCamo(string weaponId)
    {
        int c = SelectedCamo(weaponId);
        for (int i = 1; i <= CamoNames.Length; i++)
        {
            int next = (c + i) % CamoNames.Length;
            if (!IsCamoUnlocked(weaponId, next)) continue;
            PlayerPrefs.SetInt(Prefix + "camo_" + weaponId, next);
            PlayerPrefs.Save();
            return;
        }
    }

    public static Color? CamoColor(string weaponId)
    {
        int c = SelectedCamo(weaponId);
        return c == 0 ? (Color?)null : CamoColors[c];
    }
    #endregion

    // =====================================================================
    #region Meydan okumalar ve sayaçlar
    public static readonly IReadOnlyList<ChallengeDef> Challenges = new List<ChallengeDef>
    {
        new ChallengeDef { id = "first_blood", name = "İlk Kan", description = "İlk düşmanını etkisiz hale getir.", counter = "kills", goal = 1, rewardXp = 100 },
        new ChallengeDef { id = "headhunter", name = "Kafa Avcısı", description = "Toplam 25 kafadan vuruş.", counter = "headshots", goal = 25, rewardXp = 500, rewardCredits = 1000 },
        new ChallengeDef { id = "long_range", name = "Uzun Menzil", description = "250 m'den uzak bir düşmanı vur.", counter = "kill250", goal = 1, rewardXp = 300 },
        new ChallengeDef { id = "legend", name = "Efsane Atış", description = "400 m'den uzak kafadan vuruş.", counter = "head400", goal = 1, rewardXp = 1000, rewardCredits = 3000 },
        new ChallengeDef { id = "pierce", name = "Delip Geç", description = "Tek mermiyle iki düşman.", counter = "multikill", goal = 1, rewardXp = 400 },
        new ChallengeDef { id = "ghost", name = "Görünmez", description = "Üç görevi alarm çalmadan bitir.", counter = "ghost_missions", goal = 3, rewardXp = 600, rewardCredits = 1500 },
        new ChallengeDef { id = "perfect", name = "Kusursuz", description = "Bir görevi 3 yıldızla bitir.", counter = "perfect", goal = 1, rewardXp = 400 },
        new ChallengeDef { id = "moving_target", name = "Hareketli Hedef", description = "Konvoydaki komutanı vur.", counter = "convoy_vip", goal = 1, rewardXp = 500 },
        new ChallengeDef { id = "engine_kill", name = "Motor Durdu", description = "Bir konvoy aracını durdur.", counter = "vehicles", goal = 1, rewardXp = 300 },
        new ChallengeDef { id = "silent_bolt", name = "Sessiz Ok", description = "Arbaletle 10 düşman.", counter = "crossbow_kills", goal = 10, rewardXp = 500 },
        new ChallengeDef { id = "prone", name = "Toprağın Sesi", description = "Yüzüstü yatarken 20 düşman.", counter = "prone_kills", goal = 20, rewardXp = 400 },
        new ChallengeDef { id = "noscope", name = "Kör Atış", description = "Dürbünsüz bir öldürme.", counter = "noscope_kills", goal = 1, rewardXp = 500 },
        new ChallengeDef { id = "streak", name = "Seri", description = "Tek görevde art arda 5 kafadan vuruş.", counter = "streak5", goal = 1, rewardXp = 600 },
        new ChallengeDef { id = "survivor", name = "Son Mevzi", description = "Hayatta kalmada 5 dalga atlat.", counter = "survival5", goal = 1, rewardXp = 500, rewardCredits = 1000 },
        new ChallengeDef { id = "unbreakable", name = "Yıkılmaz", description = "Hayatta kalmada 10 dalga atlat.", counter = "survival10", goal = 1, rewardXp = 1200, rewardCredits = 3000 },
        new ChallengeDef { id = "steel_rain", name = "Çelik Yağmuru", description = "Poligonda 50 çelik isabeti.", counter = "steel_hits", goal = 50, rewardXp = 300 },
        new ChallengeDef { id = "kilometer", name = "Bir Kilometre", description = "Poligonda 1000 m hedefini vur.", counter = "steel1000", goal = 1, rewardXp = 800, rewardCredits = 2000 },
        new ChallengeDef { id = "master", name = "Usta", description = "Bir silahta en yüksek ustalığa ulaş.", counter = "mastery_max", goal = 1, rewardXp = 1000, rewardCredits = 2500 },
    };

    public static int Counter(string key) => PlayerPrefs.GetInt(Prefix + "count_" + key, 0);

    public static void SetCounter(string key, int value)
    {
        PlayerPrefs.SetInt(Prefix + "count_" + key, value);
        PlayerPrefs.Save();
    }

    public static bool IsChallengeDone(string id) => PlayerPrefs.GetInt(Prefix + "chal_" + id, 0) == 1;

    /// <summary>Sayaç artırır ve bu sayaçla yeni tamamlanan meydan okumaları döndürür (ödülleri henüz verilmez).</summary>
    public static List<ChallengeDef> Increment(string key, int amount = 1)
    {
        var done = new List<ChallengeDef>();
        if (amount <= 0) return done;
        int value = Counter(key) + amount;
        SetCounter(key, value);
        foreach (ChallengeDef c in Challenges)
        {
            if (c.counter != key || IsChallengeDone(c.id) || value < c.goal) continue;
            PlayerPrefs.SetInt(Prefix + "chal_" + c.id, 1);
            done.Add(c);
        }
        PlayerPrefs.Save();
        return done;
    }

    public static int ChallengesDone
    {
        get
        {
            int n = 0;
            foreach (ChallengeDef c in Challenges) if (IsChallengeDone(c.id)) n++;
            return n;
        }
    }
    #endregion

    // =====================================================================
    #region Kayıtlar
    public static float Record(string key) => PlayerPrefs.GetFloat(Prefix + "rec_" + key, 0f);

    /// <summary>Rekoru günceller; kırıldıysa true.</summary>
    public static bool SubmitRecord(string key, float value)
    {
        if (value <= Record(key)) return false;
        PlayerPrefs.SetFloat(Prefix + "rec_" + key, value);
        PlayerPrefs.Save();
        return true;
    }
    #endregion

    // =====================================================================
    /// <summary>Yeteneklerin ve ustalığın donanıma etkileri (Progression.Current bunu kullanır).</summary>
    public static void ApplyTo(ref Loadout l)
    {
        if (HasSkill("mk_breath")) l.breathMultiplier *= 1.4f;
        if (HasSkill("mk_settle")) l.settleMultiplier *= 0.5f;
        if (HasSkill("mk_steady")) l.swayMultiplier *= 0.7f;
        if (HasSkill("mk_bullettime")) l.focusMultiplier *= 1.6f;
        if (HasSkill("sh_ghost")) l.noiseMultiplier *= 0.6f;
        if (HasSkill("tc_reload")) l.reloadMultiplier *= 0.75f;
        if (HasSkill("tc_ammo")) l.reserveMultiplier *= 1.5f;
        if (HasSkill("tc_armor")) l.maxHealth += 30f;
        if (HasSkill("tc_ap")) l.penetrationBonus += 0.25f;

        if (l.weapon != null)
        {
            int m = MasteryLevel(l.weapon.id);
            if (m >= 2) l.reloadMultiplier *= 0.9f;
            if (m >= 3) l.recoilMultiplier *= 0.85f;
            if (m >= 4) l.damageMultiplier *= 1.1f;
            l.tintOverride = CamoColor(l.weapon.id);
        }
    }

    /// <summary>Gizlilik yetenekleri (düşman algısı): LevelDirector her görevde uygular.</summary>
    public static float DetectionMultiplier => HasSkill("sh_quiet") ? 0.75f : 1f;
    public static float AlarmDelayMultiplier => HasSkill("sh_jammer") ? 2f : 1f;
    public static float ProneDetectionMultiplier => HasSkill("sh_camo") ? 0.6f : 1f;

    /// <summary>Tüm kariyeri sıfırlar.</summary>
    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Prefix + "xp");
        foreach (SkillDef s in Skills) PlayerPrefs.DeleteKey(Prefix + "skill_" + s.id);
        foreach (ArmoryItem i in Armory.Items)
        {
            PlayerPrefs.DeleteKey(Prefix + "mastery_" + i.id);
            PlayerPrefs.DeleteKey(Prefix + "camo_" + i.id);
        }
        foreach (ChallengeDef c in Challenges)
        {
            PlayerPrefs.DeleteKey(Prefix + "chal_" + c.id);
            PlayerPrefs.DeleteKey(Prefix + "count_" + c.counter);
        }
        foreach (string r in new[] { "longest_kill", "longest_headshot", "best_score", "best_streak", "best_wave", "longest_steel" }) PlayerPrefs.DeleteKey(Prefix + "rec_" + r);
        foreach (string k in new[] { "shots", "hits", "missions_won", "missions_played" }) PlayerPrefs.DeleteKey(Prefix + "count_" + k);
        PlayerPrefs.Save();
    }
}
