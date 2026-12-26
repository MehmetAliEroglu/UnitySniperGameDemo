using System.Collections.Generic;
using UnityEngine;

public enum Surface { Dirt, Sand, Snow, Stone, Wood, Metal, Flesh }

/// <summary>
/// Mermi çarpma efektleri: yüzeye göre toz, kıvılcım, kıymık, kar tozu, kan; yüzeye göre çarpma sesi;
/// kan izleri. Parçacıklar önceden kurulmuş birkaç sistemden yayılır (vuruş başına yeni obje oluşmaz).
/// Efektler oyun zamanında akar: mermi kamerasının ağır çekiminde yavaşça dağılır.
/// </summary>
public static class ImpactFX
{
    static GameObject host;
    static ParticleSystem dust, debris, sparks, blood, mist, splinters;
    static Material decalMaterial;
    static readonly Queue<GameObject> decals = new Queue<GameObject>();
    const int MaxDecals = 40;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        host = null;
        decals.Clear();
    }

    // =====================================================================
    #region Yüzey tanıma
    static readonly string[] WoodWords = { "crate", "wood", "tree", "log", "palm", "tower", "watchtower", "plank", "pallet", "fence", "pine" };
    static readonly string[] MetalWords = { "container", "truck", "van", "suv", "car", "barrel", "tank", "metal", "steel", "rail", "pipe", "delivery", "convoy" };

    /// <summary>Çarpılan yüzeyin türü (bileşenler ve obje adlarından tahmin edilir).</summary>
    public static Surface Classify(Collider c, Vector3 normal)
    {
        if (!c) return GroundSurface();
        if (c.GetComponentInParent<EnemyHealth>()) return Surface.Flesh;
        if (c.GetComponentInParent<SteelTarget>() || c.GetComponentInParent<ConvoyVehicle>()) return Surface.Metal;

        Transform t = c.transform;
        for (int depth = 0; t && depth < 4; depth++, t = t.parent)
        {
            // Kenney kasa modelleri "box" / "box-large" (küçük harf); kodla kurulan duvarlar "Box" (büyük harf)
            if (t.name == "box" || t.name.StartsWith("box-")) return Surface.Wood;
            string n = t.name.ToLowerInvariant();
            foreach (string w in MetalWords) if (n.Contains(w)) return Surface.Metal;
            foreach (string w in WoodWords) if (n.Contains(w)) return Surface.Wood;
            if (n.Contains("sandbag")) return Surface.Sand;
        }
        // Büyük, düz yüzeyler zemindir; gerisi taş/beton
        if (normal.y > 0.75f && c.bounds.size.x > 40f) return GroundSurface();
        return Surface.Stone;
    }

    static Surface GroundSurface()
    {
        switch (LevelSession.Current != null ? LevelSession.Current.theme : WorldTheme.Training)
        {
            case WorldTheme.Snow: return Surface.Snow;
            case WorldTheme.Desert:
            case WorldTheme.Canyon: return Surface.Sand;
            default: return Surface.Dirt;
        }
    }

    /// <summary>Vurulan objenin rengi (toz rengi için). Dokulu modellerde null.</summary>
    static Color? SurfaceColor(Collider c)
    {
        if (!c) return null;
        Renderer r = c.GetComponent<Renderer>();
        if (!r) r = c.GetComponentInParent<Renderer>();
        if (!r || !r.sharedMaterial) return null;
        Material m = r.sharedMaterial;
        if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")) return null;
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        return null;
    }

    static Color DefaultColor(Surface s) => s switch
    {
        Surface.Sand => new Color(0.86f, 0.74f, 0.52f),
        Surface.Snow => new Color(0.95f, 0.97f, 1f),
        Surface.Stone => new Color(0.62f, 0.6f, 0.56f),
        Surface.Wood => new Color(0.55f, 0.4f, 0.25f),
        Surface.Metal => new Color(0.4f, 0.4f, 0.42f),
        _ => new Color(0.48f, 0.4f, 0.3f)
    };
    #endregion

    // =====================================================================
    /// <summary>Mermi çarpması: yüzeye göre efekt + ses (+ kan izi). quietFar: uzak çarpmalar duyulmaz.</summary>
    public static void Play(RaycastHit hit, Vector3 direction, bool headshot = false, float soundRange = 140f, Surface? force = null)
    {
        Ensure();
        Surface s = force ?? Classify(hit.collider, hit.normal);
        Vector3 n = hit.normal.sqrMagnitude > 0.01f ? hit.normal : -direction;
        Vector3 p = hit.point + n * 0.03f;
        Color baseColor = SurfaceColor(hit.collider) ?? DefaultColor(s);

        switch (s)
        {
            case Surface.Flesh:
                if (GameSettings.BloodEffects)
                {
                    Spray(blood, p, direction, 0.35f, headshot ? 26 : 14, 2.5f, 7f, new Color(0.42f, 0.02f, 0.02f, 1f), 0.03f, 0.08f, 0.35f, 0.7f);
                    Spray(mist, p, direction, 0.6f, headshot ? 10 : 5, 0.6f, 1.6f, new Color(0.5f, 0.05f, 0.05f, 0.5f), 0.2f, 0.45f, 0.4f, 0.9f);
                    BloodSplatter(hit.point, direction, headshot);
                }
                else Spray(dust, p, -direction, 0.5f, 6, 0.8f, 2f, new Color(0.3f, 0.3f, 0.3f, 0.5f), 0.15f, 0.35f, 0.5f, 1f);
                break;

            case Surface.Metal:
                Spray(sparks, p, Vector3.Reflect(direction, n), 0.7f, 16, 4f, 11f, new Color(4f, 2.4f, 0.9f, 1f), 0.02f, 0.05f, 0.12f, 0.35f);
                Spray(dust, p, n, 0.6f, 4, 0.6f, 1.5f, new Color(0.35f, 0.35f, 0.35f, 0.45f), 0.12f, 0.3f, 0.4f, 0.9f);
                break;

            case Surface.Wood:
                Spray(splinters, p, n, 0.55f, 12, 2.5f, 6f, Color.Lerp(baseColor, new Color(0.8f, 0.65f, 0.45f), 0.4f), 0.03f, 0.07f, 0.5f, 1.1f);
                Spray(dust, p, n, 0.6f, 6, 0.8f, 2f, WithAlpha(baseColor * 1.1f, 0.55f), 0.15f, 0.35f, 0.6f, 1.2f);
                break;

            case Surface.Snow:
                Spray(dust, p, n, 0.7f, 22, 1.5f, 4.5f, new Color(0.96f, 0.98f, 1f, 0.75f), 0.25f, 0.6f, 0.8f, 1.8f);
                break;

            default: // toprak, kum, taş
                Color dustColor = WithAlpha(Color.Lerp(baseColor, DefaultColor(s), 0.3f), 0.7f);
                Spray(dust, p, n, 0.55f, s == Surface.Stone ? 10 : 16, 1.2f, 4f, dustColor, 0.2f, 0.5f, 0.8f, 1.8f);
                Spray(debris, p, n, 0.5f, s == Surface.Stone ? 10 : 7, 3f, 8f, baseColor * 0.6f, 0.025f, 0.06f, 0.5f, 1f);
                if (s == Surface.Stone)
                    Spray(sparks, p, n, 0.8f, 4, 3f, 7f, new Color(3f, 2.2f, 1.2f, 1f), 0.015f, 0.03f, 0.08f, 0.18f);
                break;
        }

        AudioClip clip = Sfx.SurfaceImpact(s);
        if (clip) Sfx.Play3D(clip, hit.point, s == Surface.Metal ? 0.9f : 0.75f, 3f, s == Surface.Metal ? soundRange * 1.6f : soundRange);
    }

    /// <summary>El bombası patlaması: parlama, kıvılcım, savrulan toprak ve duman.</summary>
    public static void Explosion(Vector3 p)
    {
        Ensure();
        Vector3 up = Vector3.up;
        p += up * 0.15f;
        Color ground = DefaultColor(GroundSurface());
        Spray(sparks, p, up, 1f, 40, 6f, 18f, new Color(5f, 2.6f, 0.8f, 1f), 0.03f, 0.08f, 0.15f, 0.5f);
        Spray(debris, p, up, 0.75f, 40, 5f, 14f, ground * 0.55f, 0.05f, 0.14f, 0.8f, 1.6f);
        Spray(dust, p, up, 0.9f, 26, 2f, 7f, WithAlpha(ground, 0.75f), 0.6f, 1.4f, 1.2f, 2.6f);
        Spray(dust, p, up, 0.5f, 12, 1f, 4f, new Color(0.16f, 0.15f, 0.14f, 0.7f), 0.8f, 1.6f, 1.6f, 3f);
        var flash = new GameObject("ExplosionLight").AddComponent<Light>();
        flash.transform.position = p + up * 0.8f;
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.65f, 0.3f);
        flash.range = 16f;
        flash.intensity = 9f;
        Object.Destroy(flash.gameObject, 0.09f);
    }

    /// <summary>Yerde toz bulutu (yatarken atışın namlu ağzı tozu vb.).</summary>
    public static void GroundPuff(Vector3 point, Vector3 normal, float strength)
    {
        Ensure();
        Spray(dust, point + normal * 0.05f, normal, 1.2f, Mathf.RoundToInt(10 * strength), 0.8f, 3f * strength,
              WithAlpha(DefaultColor(GroundSurface()), 0.55f), 0.3f, 0.8f, 0.8f, 1.6f);
    }

    static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    /// <summary>Koni içinde (spread: 0 = dümdüz, 1 = yarım küre) rastgele hızlarla parçacık yayar.</summary>
    static void Spray(ParticleSystem ps, Vector3 pos, Vector3 dir, float spread, int count, float minSpeed, float maxSpeed,
                      Color color, float minSize, float maxSize, float minLife, float maxLife)
    {
        if (!ps || count <= 0) return;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
        var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < count; i++)
        {
            Vector3 v = Vector3.Slerp(dir, Random.onUnitSphere, spread * Random.value);
            if (Vector3.Dot(v, dir) < 0f) v = Vector3.Reflect(v, dir);
            e.position = pos;
            e.velocity = v.normalized * Random.Range(minSpeed, maxSpeed);
            e.startSize = Random.Range(minSize, maxSize);
            e.startLifetime = Random.Range(minLife, maxLife);
            e.startColor = color;
            e.rotation = Random.Range(0f, 360f);
            ps.Emit(e, 1);
        }
    }

    /// <summary>Kan izi: merminin devam ettiği yöndeki yüzeye (duvar / zemin) koyu leke.</summary>
    static void BloodSplatter(Vector3 point, Vector3 direction, bool large)
    {
        Vector3 dir = (direction.normalized + Vector3.down * 0.35f).normalized;
        RaycastHit[] hits = Physics.RaycastAll(point + direction.normalized * 0.4f, dir, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        RaycastHit surface = default;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.GetComponentInParent<EnemyHealth>()) continue;
            if (h.distance < best) { best = h.distance; surface = h; }
        }
        if (best == float.MaxValue) return;

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "BloodDecal";
        Object.Destroy(quad.GetComponent<Collider>());
        quad.transform.SetPositionAndRotation(surface.point + surface.normal * 0.012f,
            Quaternion.LookRotation(-surface.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        float size = Random.Range(0.35f, 0.7f) * (large ? 1.6f : 1f);
        quad.transform.localScale = new Vector3(size, size * Random.Range(0.7f, 1.3f), 1f);
        var r = quad.GetComponent<Renderer>();
        r.sharedMaterial = DecalMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quad.transform.SetParent(surface.collider.transform, true);
        decals.Enqueue(quad);
        while (decals.Count > MaxDecals)
        {
            GameObject old = decals.Dequeue();
            if (old) Object.Destroy(old);
        }
        Object.Destroy(quad, 90f);
    }

    static Material DecalMaterial()
    {
        if (decalMaterial) return decalMaterial;
        decalMaterial = new Material(WeatherFX.GetMaterial()) { name = "BloodDecal" };
        decalMaterial.SetColor("_BaseColor", new Color(0.32f, 0.02f, 0.02f, 0.9f));
        decalMaterial.color = new Color(0.32f, 0.02f, 0.02f, 0.9f);
        return decalMaterial;
    }

    // =====================================================================
    #region Parçacık sistemleri
    static void Ensure()
    {
        if (host) return;
        host = new GameObject("ImpactFX");
        dust = Make("Dust", 600, -0.05f, true, true, false);
        debris = Make("Debris", 400, 1.4f, false, false, false);
        sparks = Make("Sparks", 300, 0.9f, false, false, true);
        blood = Make("Blood", 300, 1.2f, false, false, false);
        mist = Make("BloodMist", 150, 0.05f, true, true, false);
        splinters = Make("Splinters", 200, 1.2f, false, false, true);
    }

    static ParticleSystem Make(string name, int max, float gravity, bool grow, bool drag, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(host.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = max;
        main.gravityModifier = gravity;
        main.startSpeed = 0f;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(grow ? 0.7f : 1f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        if (grow)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2.4f));
        }
        if (drag)
        {
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = 3f;
            limit.multiplyDragByParticleSize = false;
        }

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = WeatherFX.GetMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (stretch)
        {
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1.5f;
        }
        ps.Play();
        return ps;
    }
    #endregion
}
