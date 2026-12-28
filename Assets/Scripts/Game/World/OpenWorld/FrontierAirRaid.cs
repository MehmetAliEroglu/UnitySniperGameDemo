using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Hava saldırısı: arada bir haritada kırmızı bir alan belirir, siren çalar, ardından savaş uçakları alçaktan
/// geçip alanı bombalar. Bombalar oyuncuya da düşmana da zarar verir; sağlam bir duvarın arkası korur.
/// Bombardıman sürerken silah sesi duyulmaz (SoundMasking). Bombasız alçak geçişler de olur.
/// </summary>
public class FrontierAirRaid : MonoBehaviour
{
    const float Warning = 14f;          // kırmızı alan belirince ilk bombaya kalan süre
    const float Speed = 185f;           // uçağın hızı (m/sn)
    const float RunIn = 1500f;          // uçağın belirdiği uzaklık
    const float FallTime = 2.1f;
    const float Lethal = 7f, Reach = 19f, Damage = 140f;

    /// <summary>Kırmızı alan haritada görünüyor mu?</summary>
    public static bool ZoneActive { get; private set; }
    public static Vector3 ZoneCenter { get; private set; }
    public static float ZoneRadius { get; private set; }
    /// <summary>İlk bombaya kalan süre (0: bombalar düşüyor).</summary>
    public static float TimeLeft { get; private set; }

    /// <summary>Havadaki uçaklar (haritada gösterilir).</summary>
    public static readonly List<Transform> Jets = new List<Transform>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { ZoneActive = false; Jets.Clear(); }

    public static bool Inside(Vector3 p)
    {
        float x = p.x - ZoneCenter.x, z = p.z - ZoneCenter.z;
        return ZoneActive && x * x + z * z < ZoneRadius * ZoneRadius;
    }

    class Jet { public Transform body; public Vector3 from, dir; public float at, bank; public List<Drop> drops; }
    class Drop { public Vector3 target; public float hitAt; public bool released; public Transform bomb; public Vector3 from; }

    FrontierPlan plan;
    PlayerHealth player;
    CameraRecoil recoil;
    readonly List<Jet> jets = new List<Jet>();
    float clock, nextRaid, nextPass, zoneEnd, firstHit;
    bool jetsSent, wasInside;
    Vector3 heading;
    ExplosionFX fx;

    public static void Create(FrontierPlan plan, Transform parent)
    {
        var go = new GameObject("FrontierAirRaid");
        go.transform.SetParent(parent, false);
        go.AddComponent<FrontierAirRaid>().plan = plan;
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        recoil = FindAnyObjectByType<CameraRecoil>();
        fx = new ExplosionFX(transform, plan);
        nextPass = Random.Range(12f, 20f);
        nextRaid = Random.Range(50f, 75f);
        ZoneActive = false;
        Jets.Clear();
    }

    void OnDestroy()
    {
        ZoneActive = false;
        Jets.Clear();
    }

    void Update()
    {
        if (GameTime.Paused || !player) return;
        clock += Time.deltaTime;

        if (!ZoneActive)
        {
            if (clock >= nextRaid) BeginRaid();
            else if (clock >= nextPass && nextRaid - clock > 14f)
            {
                nextPass = clock + Random.Range(38f, 70f);
                Vector3 over = player.transform.position + Flat(Random.Range(0f, 360f)) * Random.Range(20f, 130f);
                Launch(over, Flat(Random.Range(0f, 360f)), Random.Range(1, 3), clock + RunIn / Speed, null);
            }
        }
        else UpdateRaid();

        for (int i = jets.Count - 1; i >= 0; i--) if (!Fly(jets[i])) jets.RemoveAt(i);
        fx.Tick();
    }

    // =====================================================================
    #region Kırmızı alan
    void BeginRaid()
    {
        if (!PickZone(out Vector3 center, out float radius)) { nextRaid = clock + 15f; return; }
        ZoneCenter = center;
        ZoneRadius = radius;
        ZoneActive = true;
        jetsSent = wasInside = false;
        heading = Flat(Random.Range(0f, 360f));
        firstHit = clock + Warning;
        zoneEnd = firstHit + 9f;
        TimeLeft = Warning;
        Sfx.PlayUI(Sfx.AirRaid, 0.4f);
        MissionUI.Announce("<color=#FF5A4A>HAVA SALDIRISI</color>\n<size=22>Haritadaki kırmızı alandan uzak dur</size>");
    }

    /// <summary>Oyuncunun görebileceği uzaklıkta bir yer; başlangıç ve çıkış noktası bombalanmaz.</summary>
    bool PickZone(out Vector3 center, out float radius)
    {
        Vector3 me = player.transform.position;
        for (int i = 0; i < 40; i++)
        {
            radius = Random.Range(48f, 68f);
            Vector3 c = me + Flat(Random.Range(0f, 360f)) * Random.Range(40f, 270f);
            if (Mathf.Abs(c.x) > FrontierPlan.Size * 0.5f - 60f || c.z < 60f || c.z > FrontierPlan.Size - 60f) continue;
            if (Distance(c, plan.start) < radius + 45f || Distance(c, plan.exit) < radius + 45f) continue;
            center = plan.Ground(c.x, c.z);
            return true;
        }
        center = Vector3.zero;
        radius = 0f;
        return false;
    }

    void UpdateRaid()
    {
        TimeLeft = Mathf.Max(0f, firstHit - clock);
        bool inside = Inside(player.transform.position);
        if (inside && !wasInside && TimeLeft > 0f) Sfx.PlayUI(Sfx.DangerZone, 0.5f);
        wasInside = inside;

        if (!jetsSent && TimeLeft <= RunIn / Speed + 0.5f)
        {
            jetsSent = true;
            Launch(ZoneCenter, heading, 3, firstHit, BombLine);
            SoundMasking.Trigger("Hava saldırısı", TimeLeft + 5f);
        }
        if (clock < zoneEnd) return;
        ZoneActive = false;
        nextRaid = clock + Random.Range(70f, 120f);
        nextPass = clock + Random.Range(20f, 35f);
    }

    /// <summary>Her uçak alanın içinde kendi hattı boyunca bomba bırakır.</summary>
    List<Drop> BombLine(int index, float overCenter)
    {
        var drops = new List<Drop>();
        Vector3 side = new Vector3(heading.z, 0f, -heading.x);
        float lane = (index - 1) * ZoneRadius * 0.55f;
        const int count = 5;
        for (int i = 0; i < count; i++)
        {
            float along = Mathf.Lerp(-0.72f, 0.72f, i / (count - 1f)) * ZoneRadius + Random.Range(-7f, 7f);
            Vector3 p = ZoneCenter + heading * along + side * (lane + Random.Range(-8f, 8f));
            if (Distance(p, ZoneCenter) > ZoneRadius * 0.95f) continue;
            drops.Add(new Drop { target = plan.Ground(p.x, p.z), hitAt = overCenter + index * 0.3f + (along + ZoneRadius) / Speed * 1.3f });
        }
        return drops;
    }
    #endregion

    // =====================================================================
    #region Uçaklar
    void Launch(Vector3 over, Vector3 dir, int count, float overAt, System.Func<int, float, List<Drop>> bombs)
    {
        Vector3 side = new Vector3(dir.z, 0f, -dir.x);
        float ground = 0f;
        for (float d = -400f; d <= 400f; d += 40f)
        {
            Vector3 p = over + dir * d;
            ground = Mathf.Max(ground, plan.Height(p.x, p.z));
        }
        float height = ground + Random.Range(62f, 82f);
        for (int i = 0; i < count; i++)
        {
            Transform body = Model("Air/jet", transform);
            if (!body) return;
            Vector3 mid = over + side * ((i - (count - 1) * 0.5f) * 34f);
            mid.y = height + i * 5f;
            float at = overAt + Mathf.Abs(i - (count - 1) * 0.5f) * 0.22f;
            var jet = new Jet { body = body, dir = dir, from = mid - dir * Speed * (at - clock), at = clock, bank = Random.Range(-14f, 14f), drops = bombs?.Invoke(i, overAt) };
            Trail(body);
            jets.Add(jet);
            Jets.Add(body);
        }
        // Ses, uçak tepeden geçerken en yüksek olsun (klibin %45'i)
        Vector3 me = player.transform.position;
        float closest = Vector3.Dot(me - over, dir) / Speed;
        jetSoundAt = overAt + closest - Sfx.JetFlyover.length * 0.45f;
        jetSoundVolume = Mathf.Lerp(1f, 0.35f, Mathf.Abs(Vector3.Dot(me - over, side)) / 350f);
    }
    float jetSoundAt = -1f, jetSoundVolume;

    bool Fly(Jet j)
    {
        if (jetSoundAt >= 0f && clock >= jetSoundAt)
        {
            Sfx.Play2D(Sfx.JetFlyover, jetSoundVolume, 1.05f);
            jetSoundAt = -1f;
        }
        float t = clock - j.at;
        Vector3 pos = j.from + j.dir * (Speed * t);
        j.body.SetPositionAndRotation(pos, Quaternion.LookRotation(j.dir) * Quaternion.Euler(-1.5f, 0f, j.bank * Mathf.Sin(t * 0.7f)));

        bool busy = false;
        if (j.drops != null)
            foreach (Drop d in j.drops)
            {
                if (d.hitAt < 0f) continue;
                busy = true;
                if (!d.released && clock >= d.hitAt - FallTime)
                {
                    d.released = true;
                    d.from = pos - Vector3.up * 1.2f;
                    d.bomb = Model("Air/bomb", transform);
                }
                if (d.released && d.bomb)
                {
                    float f = Mathf.Clamp01(1f - (d.hitAt - clock) / FallTime);
                    Vector3 p = Vector3.Lerp(d.from, d.target, f);
                    p.y = Mathf.Lerp(d.from.y, d.target.y, f * f);
                    Vector3 v = (d.target - d.from) / FallTime;
                    v.y = 2f * (d.target.y - d.from.y) * f / FallTime;
                    d.bomb.SetPositionAndRotation(p, v.sqrMagnitude > 0.01f ? Quaternion.LookRotation(v) : Quaternion.identity);
                }
                if (clock < d.hitAt) continue;
                d.hitAt = -1f;
                if (d.bomb) Destroy(d.bomb.gameObject);
                Explode(d.target);
            }

        if (busy || Speed * t < RunIn * 2.4f) return true;
        Jets.Remove(j.body);
        Destroy(j.body.gameObject);
        return false;
    }

    static readonly Dictionary<string, Color> paint = new Dictionary<string, Color>
    {
        ["jetTop"] = new Color(0.36f, 0.39f, 0.40f), ["jetSide"] = new Color(0.45f, 0.48f, 0.49f), ["jetDark"] = new Color(0.12f, 0.12f, 0.13f),
        ["jetGlass"] = new Color(0.10f, 0.14f, 0.17f), ["jetBomb"] = new Color(0.27f, 0.30f, 0.19f), ["jetMark"] = new Color(0.66f, 0.20f, 0.14f),
    };

    static Transform Model(string path, Transform parent)
    {
        GameObject prefab = ModelLibrary.Load(path);
        if (!prefab) return null;
        Transform holder = new GameObject(path).transform;
        holder.SetParent(parent, false);
        GameObject body = Instantiate(prefab, holder);
        foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] ? mats[i].name : "";
                mats[i] = n.StartsWith("jetFire") ? WorldKit.Mat(new Color(1f, 0.55f, 0.2f), 0f, 0f, new Color(5f, 2.1f, 0.6f))
                        : WorldKit.Mat(paint.TryGetValue(n, out Color c) ? c : Color.gray, n == "jetGlass" ? 0.85f : 0.35f);
            }
            r.sharedMaterials = mats;
        }
        return holder;
    }

    static void Trail(Transform jet)
    {
        foreach (float x in new[] { -5.7f, 5.7f })
        {
            var go = new GameObject("Trail");
            go.transform.SetParent(jet, false);
            go.transform.localPosition = new Vector3(x, -0.1f, -4.6f);
            var t = go.AddComponent<TrailRenderer>();
            t.time = 1.1f;
            t.startWidth = 0.35f;
            t.endWidth = 1.3f;
            t.minVertexDistance = 6f;
            t.startColor = new Color(1f, 1f, 1f, 0.45f);
            t.endColor = new Color(1f, 1f, 1f, 0f);
            t.sharedMaterial = WeatherFX.GetMaterial();
            t.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
    #endregion

    // =====================================================================
    #region Patlama
    void Explode(Vector3 at)
    {
        fx.Burst(at);
        Vector3 me = player.transform.position;
        float dist = Vector3.Distance(at, me);
        Sfx.Play3DDelayed(Sfx.Explosion, at + Vector3.up, dist / 343f, 1f, 45f, 900f);
        if (recoil) recoil.AddShake(Mathf.Clamp01(1.15f - dist / 170f) * 0.75f);

        float hurt = player.IsDead ? 0f : DamageAt(at, me + Vector3.up * 0.9f, player.transform);
        if (hurt > 1f) player.TakeDamage(hurt, at);
        // Liste vurulan ölünce değişebilir
        foreach (SoldierBrain s in SoldierBrain.All.ToArray())
        {
            if (!s || !s.isActiveAndEnabled || (s.transform.position - at).sqrMagnitude > Reach * Reach) continue;
            if (!s.TryGetComponent(out EnemyHealth health) || health.IsDead) continue;
            Vector3 chest = s.transform.position + Vector3.up * 1.1f;
            float amount = DamageAt(at, chest, s.transform);
            if (amount > 1f) health.TakeDamage(amount, chest, (chest - at).normalized + Vector3.up * 0.6f);
        }
    }

    readonly RaycastHit[] hits = new RaycastHit[16];

    /// <summary>Uzaklığa göre azalan hasar; arada duvar ya da toprak varsa büyük ölçüde korur.</summary>
    float DamageAt(Vector3 at, Vector3 chest, Transform victim)
    {
        Vector3 from = at + Vector3.up * 1.6f, d = chest - from;
        float dist = d.magnitude;
        if (dist > Reach) return 0f;
        float amount = Damage * Mathf.Clamp01(1f - (dist - Lethal) / (Reach - Lethal));
        int n = Physics.RaycastNonAlloc(from, d / Mathf.Max(0.01f, dist), hits, dist, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Transform t = hits[i].transform;
            if (t.IsChildOf(victim) || t.GetComponentInParent<SoldierBrain>()) continue;
            return amount * 0.2f;
        }
        return amount;
    }
    #endregion

    static Vector3 Flat(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

    static float Distance(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x, z = a.z - b.z;
        return Mathf.Sqrt(x * x + z * z);
    }
}

/// <summary>Bomba patlaması: parlama, ateş topu, fışkıran toprak, kalkan toz ve yerde yanık izi.</summary>
class ExplosionFX
{
    const int MaxMarks = 40;

    readonly ParticleSystem fire, core, smoke, dirt, dust, sparks;
    readonly Light flash;
    readonly Transform root;
    readonly FrontierPlan plan;
    readonly Queue<GameObject> marks = new Queue<GameObject>();
    float flashPower;

    public ExplosionFX(Transform parent, FrontierPlan plan)
    {
        this.plan = plan;
        root = new GameObject("Explosions").transform;
        root.SetParent(parent, false);
        dust = Make("Dust", new Color(0.62f, 0.54f, 0.42f, 0.75f), 3f, 6f, 12f, 30f, 7f, 12f, 0f, 86f, 2.2f);
        smoke = Make("Smoke", new Color(0.13f, 0.115f, 0.10f, 0.95f), 5f, 9f, 8f, 30f, 8f, 14f, -0.02f, 24f, 2.3f);
        dirt = Make("Dirt", new Color(0.23f, 0.18f, 0.13f, 1f), 1.4f, 2.8f, 16f, 38f, 2f, 6f, 1.5f, 23f, 1.6f);
        fire = Make("Fire", new Color(1f, 0.54f, 0.16f, 1f), 0.45f, 1.1f, 10f, 30f, 8f, 15f, -0.02f, 63f, 1.6f);
        core = Make("Core", new Color(1f, 0.85f, 0.54f, 1f), 0.25f, 0.5f, 3f, 12f, 9f, 14f, 0f, 70f, 1.4f);
        sparks = Make("Sparks", new Color(1f, 0.8f, 0.45f, 1f), 0.6f, 1.7f, 24f, 58f, 0.3f, 0.7f, 1.2f, 63f, 0.4f);

        var go = new GameObject("Flash");
        go.transform.SetParent(root, false);
        flash = go.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.68f, 0.35f);
        flash.range = 90f;
        flash.shadows = LightShadows.None;
        flash.enabled = false;
    }

    ParticleSystem Make(string name, Color color, float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, float angle, float grow)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);     // koni yukarı bakar
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.maxParticles = 700;
        var emission = ps.emission;
        emission.enabled = false;           // yalnızca Emit ile
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = 1.4f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, grow));
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        // Alev sönerken kızıla, sonra ise döner
        bool burning = name == "Fire" || name == "Core";
        g.SetKeys(burning ? new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.66f, 0.5f), 0.4f), new GradientColorKey(new Color(0.3f, 0.16f, 0.12f), 1f) }
                          : new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = gravity <= 0f;
        drag.dampen = 0.14f;
        drag.limit = 1.5f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Puff(name == "Fire" || name == "Core" || name == "Sparks");
        r.sortingFudge = order--;            // ateş dumanın önünde çizilsin
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.maxParticleSize = 3f;
        ps.Play();
        return ps;
    }

    float order;
    static Material puff, glow;

    /// <summary>Topak topak duman lekesi (kodla üretilir).</summary>
    static Material Puff(bool hot)
    {
        if (puff) return hot ? glow : puff;
        const int n = 128;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (n - 1f) * 2f - 1f, v = y / (n - 1f) * 2f - 1f, r = Mathf.Sqrt(u * u + v * v);
                float f = Mathf.PerlinNoise(x / 22f + 3f, y / 22f) * 0.6f + Mathf.PerlinNoise(x / 9f, y / 9f + 7f) * 0.4f;
                float a = Mathf.Clamp01((0.88f - r - (f - 0.5f) * 0.75f) / 0.42f) * Mathf.Clamp01((1f - r) / 0.15f);
                byte l = (byte)(205f + 50f * Mathf.Clamp01(f * 1.3f + v * 0.35f));
                px[y * n + x] = new Color32(l, l, l, (byte)(a * 255f));
            }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Puff", wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply(true, true);
        puff = new Material(WeatherFX.GetMaterial()) { name = "Puff", mainTexture = tex };
        puff.SetTexture("_BaseMap", tex);
        glow = new Material(puff) { name = "PuffGlow" };
        glow.SetColor("_BaseColor", new Color(1.5f, 1.32f, 1.2f, 1f));     // parlamaya (bloom) girer; daha parlağı turuncuyu sarıya çevirir
        return hot ? glow : puff;
    }

    public void Burst(Vector3 at)
    {
        Emit(dust, at, 18);
        Emit(smoke, at, 26);
        Emit(dirt, at, 34);
        Emit(fire, at, 24);
        Emit(core, at, 6);
        Emit(sparks, at, 30);
        flash.transform.position = at + Vector3.up * 5f;
        flash.enabled = true;
        flashPower = 1f;
        Mark(at);
    }

    static void Emit(ParticleSystem ps, Vector3 at, int count)
    {
        ps.transform.position = at + Vector3.up * 0.3f;
        ps.Emit(count);
    }

    public void Tick()
    {
        if (!flash.enabled) return;
        flashPower -= Time.deltaTime * 5f;
        flash.intensity = Mathf.Max(0f, flashPower) * 60f;
        if (flashPower <= 0f) flash.enabled = false;
    }

    static Material scorch;

    /// <summary>Zeminin biçimine oturan yanık izi.</summary>
    void Mark(Vector3 at)
    {
        const int n = 9;
        float radius = Random.Range(4.5f, 6.5f);
        var v = new Vector3[n * n];
        var uv = new Vector2[n * n];
        var c = new Color[n * n];
        var tris = new int[(n - 1) * (n - 1) * 6];
        int t = 0;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                float px = at.x + (x / (n - 1f) * 2f - 1f) * radius, pz = at.z + (z / (n - 1f) * 2f - 1f) * radius;
                v[i] = new Vector3(px, plan.Height(px, pz) + 0.07f, pz);
                uv[i] = new Vector2(x / (n - 1f), z / (n - 1f));
                c[i] = new Color(0.055f, 0.045f, 0.035f, 1f);
                if (x == n - 1 || z == n - 1) continue;
                tris[t++] = i; tris[t++] = i + n; tris[t++] = i + n + 1;
                tris[t++] = i; tris[t++] = i + n + 1; tris[t++] = i + 1;
            }
        var mesh = new Mesh { name = "Scorch" };
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.colors = c;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Scorch");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        if (!scorch) scorch = new Material(WeatherFX.GetMaterial()) { name = "Scorch", renderQueue = (int)RenderQueue.Transparent - 50 };
        r.sharedMaterial = scorch;
        r.shadowCastingMode = ShadowCastingMode.Off;
        marks.Enqueue(go);
        if (marks.Count <= MaxMarks) return;
        GameObject old = marks.Dequeue();
        Object.Destroy(old.GetComponent<MeshFilter>().sharedMesh);
        Object.Destroy(old);
    }
}
