using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Konvoydaki tek araç: model, tekerlek dönüşü, motor sesi, hasar ve duman.
/// Hareketi Convoy yönetir (yol üzerindeki mesafe + hız). Vurulabilir (IDamageable): yeterince hasar
/// alınca motor durur, araç yolda kalır ve içindekiler iner.
/// </summary>
public class ConvoyVehicle : MonoBehaviour, IDamageable, IKeepAliveOnDeath
{
    public float maxHealth = 300f;
    public float Health { get; private set; }
    public bool Disabled { get; private set; }

    /// <summary>Yol başından kat edilen mesafe (Convoy yazar).</summary>
    [NonSerialized] public float distance;
    /// <summary>Anlık hız m/s (Convoy yazar).</summary>
    [NonSerialized] public float speed;
    /// <summary>Takılı kaldığı süre (Convoy yazar).</summary>
    [NonSerialized] public float stuckTime;
    [NonSerialized] public bool crewDismounted;
    /// <summary>Kasada görünen askerler (komutan dahil).</summary>
    public readonly List<SoldierBrain> riders = new List<SoldierBrain>();
    /// <summary>Kabinde görünmeyen mürettebat: araç durunca iner.</summary>
    [NonSerialized] public int hiddenCrew;

    public event Action<ConvoyVehicle> VehicleDisabled;

    readonly List<(Transform wheel, Renderer renderer)> wheels = new List<(Transform, Renderer)>();
    AudioSource engine;
    ParticleSystem smoke;
    Light fire;
    float wheelRadius = 0.45f;

    /// <summary>Aracı modelden kurar. Modelin önü (ön tekerlekler) aracın +Z yönüne çevrilir.</summary>
    /// <summary>Motorun ses perdesi çarpanı (küçük motor daha tiz).</summary>
    [NonSerialized] public float enginePitch = 1f;

    public static ConvoyVehicle Create(string modelPath, float size, float health, Transform parent, string name, float enginePitch = 1f)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        var vehicle = root.AddComponent<ConvoyVehicle>();
        vehicle.maxHealth = health;
        vehicle.Health = health;
        vehicle.enginePitch = enginePitch * UnityEngine.Random.Range(0.96f, 1.04f);

        GameObject model = ModelLibrary.Spawn(modelPath, Vector3.zero, 0f, size, ModelLibrary.Fit.Largest, root.transform, true);
        if (model) vehicle.AlignModel(model.transform);
        else vehicle.BuildFallback(size);

        // Hareketli collider'lar: kinematik gövde (fizik motoru için doğru yöntem)
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.None;

        vehicle.SetupEngineSound();
        return vehicle;
    }

    void AlignModel(Transform model)
    {
        Vector3 front = Vector3.zero, back = Vector3.zero;
        int nf = 0, nb = 0;
        foreach (Transform t in model.GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLowerInvariant();
            if (!n.StartsWith("wheel")) continue;
            Renderer r = t.GetComponent<Renderer>();
            if (r) wheels.Add((t, r));
            Vector3 c = r ? r.bounds.center : t.position;
            if (n.Contains("front")) { front += c; nf++; }
            else if (n.Contains("back") || n.Contains("rear")) { back += c; nb++; }
        }

        if (nf > 0 && nb > 0)
        {
            Vector3 fwd = front / nf - back / nb;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.0001f)
            {
                float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                model.RotateAround(transform.position, Vector3.up, -yaw);
            }
        }

        // Modelin yatay merkezi aracın merkezine gelsin
        Bounds b = WorldBounds(model);
        Vector3 shift = transform.position - b.center;
        shift.y = 0f;
        model.position += shift;

        if (wheels.Count > 0 && wheels[0].renderer)
            wheelRadius = Mathf.Max(0.2f, wheels[0].renderer.bounds.extents.y);
    }

    void BuildFallback(float size)
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(transform, false);
        body.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        body.transform.localScale = new Vector3(2.3f, 1.8f, size);
        body.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(0.3f, 0.32f, 0.28f));
    }

    static Bounds WorldBounds(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    /// <summary>Aracın kendi collider'larından, verilen yerel noktanın üstündeki yüzeyin yüksekliği (kasa tabanı vb.).</summary>
    public Vector3 SurfacePoint(Vector3 local)
    {
        Physics.SyncTransforms();
        Vector3 top = transform.TransformPoint(new Vector3(local.x, 8f, local.z));
        float best = float.MinValue;
        foreach (RaycastHit h in Physics.RaycastAll(top, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.transform.IsChildOf(transform) && h.point.y > best) best = h.point.y;
        Vector3 p = transform.TransformPoint(new Vector3(local.x, 0f, local.z));
        if (best > float.MinValue) p.y = best;
        else p.y += 1.2f;
        return p;
    }

    AudioLowPassFilter engineFilter;
    float lastSpeed;

    void SetupEngineSound()
    {
        engine = gameObject.AddComponent<AudioSource>();
        // CC0 ağır dizel kaydı (SES_LISANSLARI.md); dosya yoksa üretilen ses çalar
        AudioClip recorded = Resources.Load<AudioClip>("Drive/Sounds/Truck/Idle");
        engine.clip = recorded ? recorded : AmbienceSynth.DieselEngine;
        engine.loop = true;
        engine.spatialBlend = 1f;
        engine.spread = 40f;
        engine.rolloffMode = AudioRolloffMode.Logarithmic;
        engine.minDistance = 12f;
        engine.maxDistance = 600f;
        engine.dopplerLevel = 0f;        // mermi kamerası hızla uçarken perde sapıtmasın
        engine.volume = 0.8f;
        engine.pitch = 0.75f * enginePitch;
        // Üç araç aynı döngüyü aynı anda çalınca birbirini bozar (faz kayması): rastgele yerden başlat
        engine.Play();
        engine.timeSamples = UnityEngine.Random.Range(0, Mathf.Max(1, engine.clip.samples - 1));
        // Uzaktan motor sesi boğuklaşır
        engineFilter = gameObject.AddComponent<AudioLowPassFilter>();
        engineFilter.cutoffFrequency = 5000f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Tekerlekler hızla döner
        if (speed > 0.05f && wheels.Count > 0)
        {
            float angle = speed * dt / wheelRadius * Mathf.Rad2Deg;
            foreach (var (wheel, r) in wheels)
                if (wheel && r) wheel.RotateAround(r.bounds.center, transform.right, angle);
        }

        if (engine)
        {
            // Devir hıza göre (rölanti 0,75 → kaçarken ~1,35); hızlanırken motor yüklenip biraz daha gürler
            float accel = (speed - lastSpeed) / dt;
            lastSpeed = speed;
            float rpm = 0.75f + Mathf.Clamp01(speed / 16f) * 0.6f + Mathf.Clamp(accel, 0f, 3f) * 0.03f;
            float targetPitch = Disabled ? 0.35f : rpm * enginePitch;
            float uDt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            engine.pitch = Mathf.Lerp(engine.pitch, targetPitch * Mathf.Lerp(0.6f, 1f, Time.timeScale), 1f - Mathf.Exp(-3f * uDt));
            float targetVolume = Disabled ? 0f : 0.7f + Mathf.Clamp01(accel / 2.5f) * 0.25f;
            engine.volume = Mathf.MoveTowards(engine.volume, targetVolume, uDt * (Disabled ? 0.6f : 0.8f));
            if (Disabled && engine.volume <= 0.001f) engine.Stop();

            if (engineFilter)
            {
                AudioListener listener = FindListener();
                float dist = listener ? Vector3.Distance(listener.transform.position, transform.position) : 100f;
                engineFilter.cutoffFrequency = Mathf.Lerp(6000f, 900f, Mathf.Clamp01((dist - 20f) / 380f));
            }
        }
    }

    static AudioListener cachedListener;
    static AudioListener FindListener()
    {
        if (cachedListener && cachedListener.isActiveAndEnabled) return cachedListener;
        foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (l.isActiveAndEnabled) { cachedListener = l; break; }
        return cachedListener;
    }

    // ------------------------------------------------------------------
    public void TakeDamage(float amount)
    {
        if (Disabled || amount <= 0f) return;
        Health -= amount;
        Sfx.Play3D(Sfx.Impact, transform.position + Vector3.up, 0.9f, 8f, 300f);
        if (Health <= maxHealth * 0.5f) EnsureSmoke(false);
        if (Health <= 0f) Disable();
    }

    void Disable()
    {
        Disabled = true;
        EnsureSmoke(true);
        Sfx.Play3D(Sfx.Artillery, transform.position, 0.6f, 15f, 400f);   // motor bloğu parçalandı
        VehicleDisabled?.Invoke(this);
    }

    void EnsureSmoke(bool heavy)
    {
        if (!smoke)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.8f, 1.6f);   // motor tarafı (ön)
            smoke = go.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.maxParticles = 400;
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.4f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            var color = smoke.colorOverLifetime;
            color.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = grad;
            var force = smoke.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
            force.x = Wind.Current.x * 0.25f;
            force.z = Wind.Current.z * 0.25f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = WeatherFX.GetMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smoke.Play();
        }

        var m = smoke.main;
        var e = smoke.emission;
        m.startColor = heavy ? new Color(0.12f, 0.12f, 0.12f, 0.8f) : new Color(0.55f, 0.55f, 0.55f, 0.45f);
        e.rateOverTime = heavy ? 28f : 8f;

        if (heavy && !fire)
        {
            fire = new GameObject("EngineFire").AddComponent<Light>();
            fire.transform.SetParent(smoke.transform, false);
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.5f, 0.2f);
            fire.range = 8f;
            fire.intensity = 2.5f;
            fire.gameObject.AddComponent<LightFlicker>().baseIntensity = 2.5f;
        }
    }

    public void OnOwnerDied() { }
}
