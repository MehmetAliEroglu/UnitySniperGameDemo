using UnityEngine;

/// <summary>
/// Namlu alevi: her atışta farklı açı ve boyda yıldız + ileri uzanan dil, çevreyi bir an aydınlatan ışık ve
/// namlu dumanı. Kodla kurulur, silahın katmanındadır: tüfeği çizen silah kamerası alevi de çizer.
/// </summary>
public class MuzzleFlash : MonoBehaviour
{
    const float FlashTime = 0.055f, LightTime = 0.09f;

    Transform star, tongueA, tongueB;
    MeshRenderer[] flashRenderers;
    Material flashMaterial;
    Light flashLight;
    ParticleSystem smoke;
    float age = 99f, size = 1f, lightPower;

    static Texture2D starTexture, tongueTexture;
    static Mesh quad;

    /// <summary>Alevi namlu ucuna kurar. forward: namlu yönü.</summary>
    public static MuzzleFlash Create(Transform gun, Vector3 position, Vector3 forward, Vector3 up)
    {
        var go = new GameObject("MuzzleFlash");
        go.layer = gun.gameObject.layer;
        go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
        go.transform.SetParent(gun, true);
        var f = go.AddComponent<MuzzleFlash>();
        f.Build();
        return f;
    }

    void Build()
    {
        flashMaterial = Additive(StarTexture());
        Material tongue = Additive(TongueTexture());
        star = Quad("Star", flashMaterial);
        tongueA = Quad("TongueA", tongue);
        tongueB = Quad("TongueB", tongue);
        flashRenderers = GetComponentsInChildren<MeshRenderer>(true);

        var lightObject = new GameObject("FlashLight");
        lightObject.transform.SetParent(transform, false);
        flashLight = lightObject.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.72f, 0.38f);
        flashLight.shadows = LightShadows.None;
        flashLight.enabled = false;

        BuildSmoke();
        Show(false);
    }

    /// <summary>
    /// power: silahın gücü (1 = M40). visible: tüfek ekranda mı (dürbünde gizli: yalnızca çevre aydınlanır).
    /// suppressed: alev yok, az duman.
    /// </summary>
    public void Play(float power, bool visible, bool suppressed)
    {
        if (visible) Puff(suppressed ? 3 : Mathf.RoundToInt(6f * power), power);
        if (suppressed) return;

        age = 0f;
        size = power * Random.Range(0.85f, 1.15f);
        lightPower = power;
        flashLight.range = 9f + 5f * power;
        flashLight.enabled = true;

        float roll = Random.Range(0f, 90f);
        star.localRotation = Quaternion.Euler(0f, 0f, roll);
        // Diller namlu ekseni boyunca: iki çapraz düzlem
        tongueA.localRotation = Quaternion.AngleAxis(roll, Vector3.forward) * Quaternion.Euler(90f, 0f, 0f);
        tongueB.localRotation = Quaternion.AngleAxis(roll + 90f, Vector3.forward) * Quaternion.Euler(90f, 0f, 0f);
        Show(visible);
        Apply(0f);
    }

    void Update()
    {
        if (age > LightTime) return;
        // Gerçek zaman: mermi kamerası zamanı yavaşlatınca alev asılı kalmasın. Üst sınır: kare takılsa bile en az iki karede görünsün.
        age += Mathf.Min(Time.unscaledDeltaTime, 0.02f);
        if (age >= FlashTime) Show(false);
        else Apply(age / FlashTime);
        flashLight.intensity = 6f * lightPower * Mathf.Clamp01(1f - age / LightTime);
        if (age >= LightTime) flashLight.enabled = false;
    }

    void OnDisable()
    {
        age = 99f;
        if (flashLight) flashLight.enabled = false;
        if (flashRenderers != null) Show(false);
    }

    void Apply(float t)
    {
        float s = size * Mathf.Lerp(0.8f, 1.15f, t);
        float width = 0.2f * s, length = 0.5f * s;
        SetWorldSize(star, 0.34f * s, 0.34f * s);
        star.localPosition = Vector3.zero;
        SetWorldSize(tongueA, width, length);
        SetWorldSize(tongueB, width, length);
        Vector3 ahead = transform.InverseTransformVector(transform.forward * length * 0.42f);
        tongueA.localPosition = tongueB.localPosition = ahead;

        Color c = new Color(3.2f, 1.9f, 0.85f, 1f) * (1f - t * t);
        foreach (MeshRenderer r in flashRenderers) r.sharedMaterial.SetColor("_BaseColor", c);
    }

    /// <summary>Silah modeli ölçekli olabilir: boyutu dünya biriminde (m) verir.</summary>
    void SetWorldSize(Transform t, float x, float y)
    {
        float k = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        t.localScale = new Vector3(x / k, y / k, 1f / k);
    }

    void Show(bool on)
    {
        foreach (MeshRenderer r in flashRenderers) r.enabled = on;
    }

    void OnDestroy()
    {
        if (flashRenderers == null) return;
        foreach (MeshRenderer r in flashRenderers) if (r) Destroy(r.sharedMaterial);
    }

    // =====================================================================
    #region Kurulum
    Transform Quad(string objectName, Material material)
    {
        var go = new GameObject(objectName) { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    void BuildSmoke()
    {
        var go = new GameObject("MuzzleSmoke") { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        smoke = go.AddComponent<ParticleSystem>();
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = smoke.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 60;
        main.startSpeed = 0f;
        main.gravityModifier = -0.03f;
        var emission = smoke.emission;
        emission.enabled = false;
        var shape = smoke.shape;
        shape.enabled = false;
        var color = smoke.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.4f, 0.4f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var grow = smoke.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 2.6f));
        var limit = smoke.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.drag = 5f;
        limit.multiplyDragByParticleSize = false;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = WeatherFX.GetMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        smoke.Play();
    }

    void Puff(int count, float power)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            e.position = transform.position + transform.forward * Random.Range(0f, 0.15f);
            e.velocity = transform.forward * Random.Range(0.6f, 3f) * power + Random.insideUnitSphere * 0.5f;
            e.startSize = Random.Range(0.06f, 0.14f) * power;
            e.startLifetime = Random.Range(0.35f, 0.9f);
            e.startColor = new Color(0.75f, 0.73f, 0.7f, Random.Range(0.1f, 0.22f));
            e.rotation = Random.Range(0f, 360f);
            smoke.Emit(e, 1);
        }
    }

    /// <summary>Işık gibi üst üste eklenen (additive) malzeme.</summary>
    static Material Additive(Texture2D texture)
    {
        var m = new Material(WeatherFX.GetMaterial()) { name = "MuzzleFlash", mainTexture = texture };
        m.SetTexture("_BaseMap", texture);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        return m;
    }

    static Mesh QuadMesh()
    {
        if (quad) return quad;
        quad = new Mesh { name = "FlashQuad" };
        quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
        quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        quad.RecalculateBounds();
        return quad;
    }

    /// <summary>Önden görünüş: parlak çekirdek ve düzensiz beş kol.</summary>
    static Texture2D StarTexture()
    {
        if (starTexture) return starTexture;
        float[] arm = { 0.95f, 0.6f, 0.85f, 0.55f, 0.75f };
        return starTexture = Paint(128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Repeat(Mathf.Atan2(y, x) / (2f * Mathf.PI), 1f) * arm.Length;
            int i = Mathf.FloorToInt(a) % arm.Length;
            float across = Mathf.Abs(a - Mathf.Floor(a) - 0.5f) * 2f;            // kolun ekseninde 0
            float reach = Mathf.Lerp(arm[i], 0.28f, Mathf.Pow(across, 0.55f));
            float flame = Mathf.Pow(Mathf.Clamp01(1f - r / reach), 1.3f);
            return Mathf.Clamp01(flame + Mathf.Exp(-r * r * 22f)) * Mathf.Clamp01((1f - r) * 5f);
        });
    }

    /// <summary>Yandan görünüş: namludan ileri uzanıp sivrilen dil (altta namlu, üstte uç).</summary>
    static Texture2D TongueTexture()
    {
        if (tongueTexture) return tongueTexture;
        return tongueTexture = Paint(128, (x, y) =>
        {
            float t = (y + 1f) * 0.5f;
            float width = Mathf.Sin(Mathf.Pow(t, 0.55f) * Mathf.PI) * 0.65f + 0.02f;
            float edge = Mathf.Clamp01(1f - Mathf.Abs(x) / width);
            return edge * edge * Mathf.Clamp01(1.25f - t) * Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1f - t) * 6f);
        });
    }

    static Texture2D Paint(int size, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "MuzzleFlashTex", wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float a = alpha((i + 0.5f) / size * 2f - 1f, (j + 0.5f) / size * 2f - 1f);
                px[j * size + i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }
    #endregion
}
