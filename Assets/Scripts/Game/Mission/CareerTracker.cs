using System.Collections.Generic;
using UnityEngine;

/// <summary>Görev sonunda kariyer ekranında gösterilenler.</summary>
public class CareerResult
{
    public int xpBefore, xpAfter, xpGained;
    public int levelBefore, levelAfter;
    public readonly List<(string label, int xp)> lines = new List<(string, int)>();
    public readonly List<ChallengeDef> challenges = new List<ChallengeDef>();
    public readonly List<string> records = new List<string>();
    public string weaponName;
    public int masteryBefore, masteryAfter;
    public int masteryPointsAfter;
    public string weaponId;
}

/// <summary>
/// Görev boyunca kariyer için olanları izler: öldürmeler, kafadan vuruşlar, mesafe, duruş, dürbünsüz
/// atışlar, konvoy araçları... Meydan okumalar anında tamamlanır ve duyurulur; XP, rütbe ve silah
/// ustalığı görev bitince hesaplanır (sonuç ekranı CareerTracker.LastResult'ı gösterir).
/// </summary>
public class CareerTracker : MonoBehaviour
{
    public static CareerResult LastResult { get; private set; }

    int killXp, headshotXp, distanceXp, vipXp, multiXp;
    int kills, headshots;
    int masteryPoints;
    /// <summary>Son atışın yapıldığı tüfek ve 3. yuvadaki tüfeğin topladığı ustalık.</summary>
    ArmoryItem shotRifle;
    string otherRifle;
    int otherMastery;
    int shots, hits;
    int headshotStreak;
    bool streakAwarded;
    bool lastShotScoped = true;
    bool finished;
    readonly List<(string label, int xp)> challengeLines = new List<(string, int)>();
    readonly List<ChallengeDef> completed = new List<ChallengeDef>();
    readonly List<string> records = new List<string>();

    SniperGunNew gun;
    bool lastShotSidearm;
    FixedControllerPro player;
    string weaponId;
    ArmoryItem weapon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => LastResult = null;

    public static CareerTracker Create()
    {
        foreach (CareerTracker old in FindObjectsByType<CareerTracker>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        LastResult = null;
        return new GameObject("CareerTracker").AddComponent<CareerTracker>();
    }

    void OnEnable()
    {
        GameEvents.KillConfirmed += OnKill;
        GameEvents.ShotFired += OnShot;
        GameEvents.ShotHit += OnHit;
    }

    void OnDisable()
    {
        GameEvents.KillConfirmed -= OnKill;
        GameEvents.ShotFired -= OnShot;
        GameEvents.ShotHit -= OnHit;
        if (MissionManager.Instance) MissionManager.Instance.MissionFinished -= OnMissionFinished;
    }

    void Start()
    {
        gun = FindAnyObjectByType<SniperGunNew>();
        player = FindAnyObjectByType<FixedControllerPro>();
        weaponId = Progression.EquippedWeaponId;
        weapon = Armory.Get(weaponId);
        if (MissionManager.Instance) MissionManager.Instance.MissionFinished += OnMissionFinished;
        if (Convoy.Instance)
            foreach (ConvoyVehicle v in Convoy.Instance.Vehicles) v.VehicleDisabled += OnVehicleDisabled;
    }

    // =====================================================================
    void OnShot(Vector3 position)
    {
        shots++;
        lastShotScoped = gun && gun.IsScoped;
        lastShotSidearm = gun && gun.SidearmDrawn;
        if (gun && !lastShotSidearm) shotRifle = Armory.Get(gun.RifleId);
    }

    void OnHit(bool enemy)
    {
        if (enemy) hits++;
    }

    void OnVehicleDisabled(ConvoyVehicle v) => Count("vehicles");

    void OnKill(KillInfo k)
    {
        if (finished) return;
        kills++;
        killXp += 50;
        int mastery = 1;
        Count("kills");

        if (k.headshot)
        {
            headshots++;
            headshotXp += 40;
            mastery++;
            Count("headshots");
            headshotStreak++;
            if (headshotStreak >= 5 && !streakAwarded)
            {
                streakAwarded = true;
                Count("streak5");
            }
            Career.SubmitRecord("best_streak", headshotStreak);
        }
        else headshotStreak = 0;

        if (k.distance > 100f) distanceXp += Mathf.RoundToInt((k.distance - 100f) * 0.4f);
        if (k.distance >= 200f) mastery++;
        if (k.distance >= 250f) Count("kill250");
        if (k.headshot && k.distance >= 400f) Count("head400");
        if (k.isVip)
        {
            vipXp += 150;
            if (Convoy.Instance && k.enemy == Convoy.Instance.Vip) Count("convoy_vip");
        }
        if (k.multiKill == 2) { multiXp += 100; Count("multikill"); }
        else if (k.multiKill > 2) multiXp += 100;

        if (!lastShotSidearm && shotRifle != null && shotRifle.style == WeaponStyle.Crossbow) Count("crossbow_kills");
        if (player && player.IsProne) Count("prone_kills");
        // Tabanca öldürmeleri dürbünsüz meydan okumasına ve tüfek ustalığına sayılmaz
        if (!lastShotScoped && !lastShotSidearm) Count("noscope_kills");

        if (!lastShotSidearm)
        {
            if (shotRifle == null || shotRifle.id == weaponId) masteryPoints += mastery;
            else { otherRifle = shotRifle.id; otherMastery += mastery; }
        }

        if (Career.SubmitRecord("longest_kill", k.distance))
            NoteRecord($"En uzun öldürme: {Mathf.RoundToInt(k.distance)} m");
        if (k.headshot && Career.SubmitRecord("longest_headshot", k.distance))
            NoteRecord($"En uzun kafadan vuruş: {Mathf.RoundToInt(k.distance)} m");
    }

    void NoteRecord(string text)
    {
        records.RemoveAll(r => r.Split(':')[0] == text.Split(':')[0]);   // aynı rekorun son hâli kalsın
        records.Add(text);
    }

    /// <summary>Sayaç artırır; tamamlanan meydan okumaları anında duyurur ve kredisini verir.</summary>
    void Count(string key, int amount = 1)
    {
        foreach (ChallengeDef c in Career.Increment(key, amount))
        {
            completed.Add(c);
            challengeLines.Add(($"Meydan okuma: {c.name}", c.rewardXp));
            if (c.rewardCredits > 0) Progression.AddCredits(c.rewardCredits);
            string reward = $"+{c.rewardXp} XP" + (c.rewardCredits > 0 ? $"  ·  +{c.rewardCredits:N0} kredi" : "");
            MissionUI.Announce($"<color=#FFC74D>MEYDAN OKUMA: {c.name.ToUpperInvariant()}</color>\n<size=22>{c.description}  ·  {reward}</size>");
        }
    }

    // =====================================================================
    void OnMissionFinished()
    {
        if (finished) return;
        finished = true;
        MissionManager m = MissionManager.Instance;
        bool success = m && m.State == MissionManager.MissionState.Success;

        var r = new CareerResult
        {
            xpBefore = Career.Xp,
            levelBefore = Career.Level,
            weaponId = weaponId,
            weaponName = weapon != null ? weapon.name : "",
            masteryBefore = Career.MasteryLevel(weaponId)
        };

        // Sayaçlar ve görev meydan okumaları
        Career.SetCounter("shots", Career.Counter("shots") + shots);
        Career.SetCounter("hits", Career.Counter("hits") + hits);
        Count("missions_played");
        // Hayatta kalma: atlatılan dalgalar
        bool survival = m && m.survivalMode;
        int waves = survival && SurvivalDirector.Instance ? SurvivalDirector.Instance.WavesCompleted : 0;
        if (survival)
        {
            if (Career.SubmitRecord("best_wave", waves)) NoteRecord($"En çok dalga: {waves}");
            if (waves >= 5 && Career.Counter("survival5") == 0) Count("survival5");
            if (waves >= 10 && Career.Counter("survival10") == 0) Count("survival10");
            if (Career.SubmitRecord("best_score", m.Score)) NoteRecord($"En yüksek puan: {m.Score:N0}");
        }
        if (success)
        {
            Count("missions_won");
            if (!GameEvents.AlarmEverRaised) Count("ghost_missions");
            if (m.Stars >= 3) Count("perfect");
            if (Career.SubmitRecord("best_score", m.Score)) NoteRecord($"En yüksek puan: {m.Score:N0}");
        }

        // Silah ustalığı
        if (otherRifle != null) Career.AddMastery(otherRifle, otherMastery);
        int newMastery = Career.AddMastery(weaponId, masteryPoints);
        if (newMastery >= Career.MasteryThresholds.Length && r.masteryBefore < Career.MasteryThresholds.Length) Count("mastery_max");
        r.masteryAfter = newMastery;
        r.masteryPointsAfter = Career.MasteryPoints(weaponId);

        // XP dökümü
        if (kills > 0) r.lines.Add(($"Etkisiz hale getirme ×{kills}", killXp));
        if (headshots > 0) r.lines.Add(($"Kafadan vuruş ×{headshots}", headshotXp));
        if (distanceXp > 0) r.lines.Add(("Uzun mesafe", distanceXp));
        if (vipXp > 0) r.lines.Add(("Hedef vuruldu", vipXp));
        if (multiXp > 0) r.lines.Add(("Delip geçen atış", multiXp));
        if (success)
        {
            r.lines.Add(("Görev tamamlandı", 300));
            r.lines.Add(($"Yıldızlar ({m.Stars})", m.Stars * 100));
            if (!GameEvents.AlarmEverRaised) r.lines.Add(("Hayalet", 150));
        }
        if (survival && waves > 0) r.lines.Add(($"Atlatılan dalga ×{waves}", waves * 150 + waves * waves * 10));
        r.lines.AddRange(challengeLines);

        int total = 0;
        foreach (var (_, xp) in r.lines) total += xp;
        if (!success && !survival) total = Mathf.RoundToInt(total * 0.6f);   // başarısız görevde XP azalır
        if (!success && !survival && total > 0) r.lines.Add(("Görev başarısız (×0,6)", 0));

        Career.AddXp(total);
        r.xpGained = total;
        r.xpAfter = Career.Xp;
        r.levelAfter = Career.Level;
        r.challenges.AddRange(completed);
        r.records.AddRange(records);
        LastResult = r;
    }
}
