using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Hayatta kalma haritasının oyun açısından önemli noktaları (WorldBuilder doldurur).</summary>
public class SurvivalPlan
{
    /// <summary>Savunulan tepenin merkezi (zemin).</summary>
    public Vector3 center;
    /// <summary>Düşman bu yarıçapın içine girerse mevzi ihlali.</summary>
    public float breachRadius = 24f;
    /// <summary>Düşmanların doğduğu noktalar (dış halka).</summary>
    public readonly List<Vector3> spawns = new List<Vector3>();
    /// <summary>Keskin nişancıların yerleştiği yüksek noktalar.</summary>
    public readonly List<Vector3> perches = new List<Vector3>();
    /// <summary>Baskın kamyonlarının güzergâhları (başlangıç → indirme noktası).</summary>
    public readonly List<(Vector3 from, Vector3 to)> raidRoutes = new List<(Vector3, Vector3)>();
}

/// <summary>
/// Hayatta kalma modu: dalga dalga düşman. Her dalga 2-3 yönden gelir, askerler siperden sipere tepeye
/// ilerler. Dalgalar zorlaşır: keskin nişancılar (3+), zırhlı askerler (4+), asker taşıyan kamyonlar (çift dalgalar, 4+).
/// Tepenin dibine ulaşan asker mevziyi ihlal eder; 3 ihlal ya da ölüm oyunu bitirir.
/// </summary>
public class SurvivalDirector : MonoBehaviour
{
    public const int MaxBreaches = 3;
    const float FirstBreak = 14f, BreakTime = 20f;

    public static SurvivalDirector Instance { get; private set; }

    public int Wave { get; private set; }
    public int WavesCompleted { get; private set; }
    public int Breaches { get; private set; }
    public bool InBreak { get; private set; } = true;
    public float BreakRemaining => Mathf.Max(0f, breakTimer);
    public int EnemiesLeft => alive.Count + toSpawn + PendingRaidCrew;

    public Vector3 DefencePoint => plan.center;
    public float DefenceRadius => plan.breachRadius;
    SurvivalPlan plan;
    SoldierStyle style;
    Transform root;
    float sightRange;

    readonly List<SoldierBrain> alive = new List<SoldierBrain>();
    readonly List<RaidTruck> raids = new List<RaidTruck>();
    readonly List<Vector3> waveSpawns = new List<Vector3>();
    int toSpawn;
    float spawnTimer;
    float breakTimer = FirstBreak;
    float armoredChance;

    TextMeshProUGUI hudTop, hudSub;

    int PendingRaidCrew
    {
        get
        {
            int n = 0;
            foreach (RaidTruck r in raids) if (r && !r.CrewDeployed) n += r.crew;
            return n;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    public static SurvivalDirector Create(SurvivalPlan plan, SoldierStyle style, Transform root, float sightRange)
    {
        var go = new GameObject("SurvivalDirector");
        go.transform.SetParent(root, false);
        var d = go.AddComponent<SurvivalDirector>();
        d.plan = plan;
        d.style = style;
        d.root = root;
        d.sightRange = sightRange;
        Instance = d;
        d.BuildHud();
        return d;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // =====================================================================
    void Update()
    {
        MissionManager m = MissionManager.Instance;
        if (GameTime.Paused || (m && !m.IsPlaying)) { UpdateHud(); return; }
        float dt = Time.deltaTime;
        if (m && m.ElapsedTime < 0.5f) { UpdateHud(); return; }   // brifing açılırken

        alive.RemoveAll(s => !s || !s.isActiveAndEnabled || IsDead(s));
        raids.RemoveAll(r => !r);

        if (InBreak)
        {
            breakTimer -= dt;
            if (breakTimer <= 0f) StartWave(Wave + 1);
        }
        else
        {
            spawnTimer -= dt;
            if (toSpawn > 0 && spawnTimer <= 0f && alive.Count < MaxAlive)
            {
                SpawnAssaulter(PickSpawn(), Random.value < armoredChance);
                toSpawn--;
                spawnTimer = Random.Range(1.2f, 2.8f) / Mathf.Min(2f, 1f + Wave * 0.08f);
            }

            CheckBreaches();
            if (toSpawn == 0 && alive.Count == 0 && PendingRaidCrew == 0) EndWave();
        }
        UpdateHud();
    }

    int MaxAlive => Mathf.Min(8 + Wave * 2, 22);

    static bool IsDead(SoldierBrain s) => s.TryGetComponent(out EnemyHealth h) && h.IsDead;

    // =====================================================================
    void StartWave(int n)
    {
        Wave = n;
        InBreak = false;
        toSpawn = Mathf.Min(4 + n * 2, 34);
        spawnTimer = 0.5f;
        armoredChance = n >= 4 ? Mathf.Min(0.45f, 0.1f * (n - 3)) : 0f;

        // Bu dalganın geldiği yönler (2-3 sektör)
        waveSpawns.Clear();
        var pool = new List<Vector3>(plan.spawns);
        int sectors = n >= 5 ? 3 : 2;
        for (int i = 0; i < sectors && pool.Count > 0; i++)
        {
            int k = Random.Range(0, pool.Count);
            waveSpawns.Add(pool[k]);
            pool.RemoveAt(k);
        }

        // Keskin nişancılar (3. dalgadan itibaren)
        int snipers = n >= 3 ? Mathf.Min(3, 1 + (n - 3) / 3) : 0;
        var perches = new List<Vector3>(plan.perches);
        for (int i = 0; i < snipers && perches.Count > 0; i++)
        {
            int k = Random.Range(0, perches.Count);
            SpawnSniper(perches[k]);
            perches.RemoveAt(k);
        }

        // Baskın kamyonu (4. dalgadan itibaren çift dalgalarda)
        bool raid = n >= 4 && n % 2 == 0 && plan.raidRoutes.Count > 0;
        if (raid)
        {
            var route = plan.raidRoutes[Random.Range(0, plan.raidRoutes.Count)];
            RaidTruck truck = RaidTruck.Create(route.from, route.to, root, 3 + n / 4, this);
            raids.Add(truck);
        }

        string dirs = string.Join(" ve ", waveSpawns.ConvertAll(DirectionName));
        string extra = (snipers > 0 ? $"  ·  {snipers} keskin nişancı" : "") + (raid ? "  ·  ASKER KAMYONU" : "") +
                       (armoredChance > 0f ? "  ·  zırhlılar" : "");
        MissionUI.Announce($"<color=#FF5A4D>DALGA {n}</color>\n<size=22>{dirs} yönünden geliyorlar{extra}</size>");
        Sfx.Play2D(Sfx.Siren, 0.25f);
    }

    void EndWave()
    {
        WavesCompleted = Wave;
        InBreak = true;
        breakTimer = BreakTime;

        // İkmal: mermi + puan
        int ammo = 10 + Wave * 2;
        SniperGunNew gun = FindAnyObjectByType<SniperGunNew>();
        if (gun) gun.AddReserve(ammo);
        if (MissionManager.Instance) MissionManager.Instance.AwardBonus($"Dalga {Wave} atlatıldı", 200 + Wave * 100);
        MissionUI.Announce($"<color=#9BE36B>DALGA {Wave} ATLATILDI</color>\n<size=22>İkmal: +{ammo} mermi  ·  {BreakTime:0} saniye mola</size>");

        // Eski kamyon enkazları birikmesin (sonrakinin siperi olur, ama en fazla 2 tane)
        foreach (RaidTruck r in FindObjectsByType<RaidTruck>(FindObjectsSortMode.None))
            if (r.WaveSpawned < Wave - 1) Destroy(r.gameObject);
    }

    // =====================================================================
    Vector3 PickSpawn()
    {
        Vector3 basePos = waveSpawns.Count > 0 ? waveSpawns[Random.Range(0, waveSpawns.Count)] : plan.spawns[0];
        Vector2 j = Random.insideUnitCircle * 12f;
        return basePos + new Vector3(j.x, 0f, j.y);
    }

    /// <summary>Hücum eden bir asker doğurur (baskın kamyonu da kullanır).</summary>
    public void SpawnAssaulter(Vector3 position, bool armored)
    {
        Vector3 to = plan.center - position; to.y = 0f;
        var spawn = new SoldierSpawn
        {
            position = GroundAt(position),
            yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg,
            route = new[] { position }
        };
        SoldierBrain s = SoldierFactory.Create(spawn, style, root, sightRange, false, armored);
        if (!s) return;
        if (s.TryGetComponent(out EnemyHealth eh)) eh.destroyDelay = 40f;   // cesetler birikmesin
        if (armored)
        {
            if (s.TryGetComponent(out EnemyHealth h)) h.SetMaxHealth(180f);   // gövdeye tek atışta ölmez, kafaya ölür
            ModelLibrary.Tint(s.gameObject, new Color(0.16f, 0.17f, 0.18f), "Main", "DarkGreen");
            ModelLibrary.Tint(s.gameObject, new Color(0.1f, 0.1f, 0.1f), "Helmet");
            s.name = "Soldier_Armored";
        }
        FixedControllerPro player = FindAnyObjectByType<FixedControllerPro>();
        s.BeginAssault(plan.center, player ? player.transform.position : plan.center);
        alive.Add(s);
    }

    void SpawnSniper(Vector3 perch)
    {
        Vector3 to = plan.center - perch; to.y = 0f;
        var spawn = new SoldierSpawn { position = perch, yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, stationary = true, sniper = true };
        SoldierBrain s = SoldierFactory.Create(spawn, style, root, sightRange, false);
        if (!s) return;
        if (s.TryGetComponent(out EnemyHealth eh)) eh.destroyDelay = 40f;
        alive.Add(s);
    }

    static Vector3 GroundAt(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out RaycastHit hit, 120f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            p.y = hit.point.y;
        return p;
    }

    void CheckBreaches()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            SoldierBrain s = alive[i];
            if (s.IsSniper) continue;
            Vector3 d = s.transform.position - plan.center; d.y = 0f;
            if (d.magnitude > plan.breachRadius) continue;

            alive.RemoveAt(i);
            Destroy(s.gameObject);
            Breaches++;
            Sfx.Play2D(Sfx.Siren, 0.45f);
            if (Breaches >= MaxBreaches)
            {
                MissionUI.Announce("<color=#FF5A4D>MEVZİ DÜŞTÜ</color>");
                if (MissionManager.Instance) MissionManager.Instance.EndSurvival("Mevzi düştü");
                return;
            }
            MissionUI.Announce($"<color=#FF5A4D>MEVZİ İHLALİ!  {Breaches}/{MaxBreaches}</color>\n<size=22>Bir düşman tepenin dibine ulaştı</size>");
        }
    }

    static string DirectionName(Vector3 p)
    {
        float a = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360f);
        string[] names = { "kuzey", "kuzeydoğu", "doğu", "güneydoğu", "güney", "güneybatı", "batı", "kuzeybatı" };
        return names[Mathf.RoundToInt(a / 45f) % 8];
    }

    // =====================================================================
    void BuildHud()
    {
        var host = new GameObject("SurvivalHUD");
        host.transform.SetParent(transform, false);
        UIKit.CreateCanvas(host, 6);
        hudTop = UIKit.Text(host.transform, "", 30f, Color.white, TextAlignmentOptions.Center, true);
        RectTransform rt = hudTop.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -24f);
        rt.sizeDelta = new Vector2(900f, 40f);
        hudTop.outlineWidth = 0.15f;
        hudTop.outlineColor = new Color32(0, 0, 0, 200);

        hudSub = UIKit.Text(host.transform, "", 19f, UIKit.TextDim, TextAlignmentOptions.Center);
        RectTransform rs = hudSub.rectTransform;
        rs.anchorMin = rs.anchorMax = new Vector2(0.5f, 1f);
        rs.pivot = new Vector2(0.5f, 1f);
        rs.anchoredPosition = new Vector2(0f, -64f);
        rs.sizeDelta = new Vector2(900f, 30f);
    }

    void UpdateHud()
    {
        if (!hudTop) return;
        string breaches = "";
        for (int i = 0; i < MaxBreaches; i++) breaches += i < Breaches ? "<color=#FF5A4D>■</color>" : "<color=#FFFFFF55>□</color>";
        if (InBreak)
        {
            hudTop.text = Wave == 0 ? "HAZIRLAN" : $"DALGA {Wave} ATLATILDI";
            hudSub.text = $"Sonraki dalga: <color=#FFC74D>{Mathf.CeilToInt(BreakRemaining)}</color> sn   ·   mevzi {breaches}";
        }
        else
        {
            hudTop.text = $"DALGA {Wave}";
            hudSub.text = $"Kalan düşman: <color=#FFC74D>{EnemiesLeft}</color>   ·   mevzi {breaches}";
        }
    }
}
