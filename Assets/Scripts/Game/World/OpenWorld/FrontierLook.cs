using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Açık dünyanın görünümü: zemin/bitki/gökyüzü shader'ları, ışık ve renk efektleri (bloom, tonemapping, sıcak ton),
/// uzun menzilli gölgeler. Yalnızca bu haritada çalışır; sahne kapanınca URP ayarları eski haline döner.
/// Shader ya da doku yoksa eski düz renkli görünüme dönülür, oyun bozulmaz.
/// </summary>
public class FrontierLook : MonoBehaviour
{
    // Sıcak ikindi güneşi; sis ufuk rengiyle aynı
    static readonly Color sunColor = new Color(1f, 0.87f, 0.69f), haze = new Color(0.77f, 0.72f, 0.63f);
    const float NearShadows = 110f, ScopedShadows = 280f;

    static Shader Find(string file)
    {
        var s = Resources.Load<Shader>("Shaders/" + file);
        return s && s.isSupported ? s : null;
    }

    static Texture2D Tile(string name) => Resources.Load<Texture2D>("Textures/Frontier/" + name);

    // =====================================================================
    #region Materyaller
    public static Material Ground(FrontierPlan plan)
    {
        Shader shader = Find("FrontierGround");
        Texture2D grass = Tile("grass"), dirt = Tile("dirt"), rock = Tile("rock"), litter = Tile("litter");
        if (!shader || !grass || !dirt || !rock || !litter || plan.tints == null || plan.layers == null) return null;

        var mat = new Material(shader) { name = "FrontierGround" };
        mat.SetTexture("_Tint", Map(plan.tints, false));
        mat.SetTexture("_Layers", Map(plan.layers, true));
        mat.SetTexture("_Grass", grass);
        mat.SetTexture("_Dirt", dirt);
        mat.SetTexture("_Rock", rock);
        mat.SetTexture("_Litter", litter);
        // Dokunun ilk/son pikseli haritanın kenarına denk gelsin
        const float n = FrontierPlan.Size + 1;
        mat.SetVector("_Area", new Vector4(FrontierPlan.MinX - 0.5f, -0.5f, n, 0f));
        return mat;
    }

    static Texture2D Map(Color32[] px, bool linear)
    {
        const int n = FrontierPlan.Size + 1;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, linear) { name = "FrontierMap", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }

    static readonly Dictionary<string, Color[]> plants = new Dictionary<string, Color[]>
    {
        ["pine"] = new[] { C(0.29f, 0.39f, 0.24f), C(0.33f, 0.43f, 0.23f), C(0.27f, 0.37f, 0.27f) },
        ["broad"] = new[] { C(0.55f, 0.55f, 0.24f), C(0.70f, 0.53f, 0.22f), C(0.72f, 0.40f, 0.20f) },
        ["birchLeaf"] = new[] { C(0.80f, 0.65f, 0.27f), C(0.70f, 0.62f, 0.28f), C(0.78f, 0.55f, 0.23f) },
        ["bark"] = new[] { C(0.36f, 0.28f, 0.21f) },
        ["birchBark"] = new[] { C(0.74f, 0.71f, 0.64f) },
        ["shrub"] = new[] { C(0.43f, 0.46f, 0.23f), C(0.53f, 0.44f, 0.22f), C(0.36f, 0.43f, 0.24f) },
        ["fern"] = new[] { C(0.42f, 0.48f, 0.22f), C(0.60f, 0.45f, 0.22f), C(0.38f, 0.46f, 0.24f) },
        ["blade"] = new[] { C(0.55f, 0.55f, 0.30f), C(0.65f, 0.58f, 0.34f), C(0.48f, 0.52f, 0.28f) },
        ["bloom"] = new[] { C(0.93f, 0.90f, 0.80f), C(0.87f, 0.62f, 0.24f), C(0.62f, 0.47f, 0.68f) },
        ["stone"] = new[] { C(0.58f, 0.55f, 0.50f), C(0.54f, 0.52f, 0.49f), C(0.60f, 0.56f, 0.48f) },
        ["moss"] = new[] { C(0.44f, 0.46f, 0.25f), C(0.48f, 0.45f, 0.26f), C(0.42f, 0.45f, 0.27f) },
    };
    static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    /// <summary>Kendi bitki modellerimizin materyali (ada göre). Bilinmeyen ad için null.</summary>
    public static Material Plant(string name, int shade)
    {
        int cut = name.IndexOf('.');
        if (cut > 0) name = name.Substring(0, cut);
        if (!plants.TryGetValue(name, out Color[] tones)) return null;
        shade %= tones.Length;
        string key = name + shade;
        if (cache.TryGetValue(key, out Material m) && m) return m;

        Shader shader = Find("FrontierFoliage");
        if (!shader) return cache[key] = WorldKit.Mat(tones[shade] * 0.8f, 0.03f);
        bool thin = name == "blade" || name == "fern" || name == "bloom", hard = name == "stone" || name == "moss" || name == "bark" || name == "birchBark";
        m = new Material(shader) { name = "Plant_" + key };
        m.SetColor("_BaseColor", tones[shade]);
        m.SetFloat("_Wind", name == "stone" || name == "moss" ? 0f : thin ? 0.09f : name == "shrub" ? 0.05f : 0.32f);
        m.SetFloat("_Translucency", hard ? 0f : thin ? 0.55f : 0.32f);
        m.SetFloat("_Flat", thin ? 0.15f : 1f);
        return cache[key] = m;
    }

    /// <summary>Bina yüzeyi (renk köşelerde). Doku ya da shader yoksa null: kutular düz renk kalır.</summary>
    public static Material Wall(FrontierProp.Surface surface)
    {
        if (surface == FrontierProp.Surface.Flat) return null;
        string key = "wall" + surface;
        if (cache.TryGetValue(key, out Material m) && m) return m;
        Shader shader = Find("FrontierWall");
        Texture2D main = Tile("wall_" + surface.ToString().ToLowerInvariant()), brick = Tile("wall_brick"), plaster = Tile("wall_plaster");
        if (!shader || !main || !brick || !plaster) return null;

        m = new Material(shader) { name = "Wall_" + surface };
        m.SetTexture("_Main", main);
        m.SetTexture("_Under", brick);
        m.SetTexture("_Plaster", plaster);
        bool wood = surface == FrontierProp.Surface.Wood, tiles = surface == FrontierProp.Surface.Tiles;
        m.SetFloat("_Scale", surface == FrontierProp.Surface.Stone ? 0.42f : 0.5f);
        m.SetFloat("_Depth", tiles ? 0.02f : wood ? 0.007f : surface == FrontierProp.Surface.Stone ? 0.018f : 0.010f);
        m.SetFloat("_Peel", surface == FrontierProp.Surface.Plaster ? 1f : 0f);
        m.SetFloat("_Holes", tiles ? 0f : wood ? 0.35f : 1f);
        m.SetFloat("_Grime", tiles ? 0.25f : wood ? 0.35f : 0.75f);
        return cache[key] = m;
    }

    /// <summary>Oyuncunun çevresindeki çimen (renk köşelerde).</summary>
    public static Material Grass(float radius)
    {
        Shader shader = Find("FrontierFoliage");
        if (!shader) return null;
        var m = new Material(shader) { name = "FrontierGrass" };
        m.SetFloat("_Wind", 0.07f);
        m.SetFloat("_Translucency", 0.5f);
        m.SetFloat("_Flat", 0.1f);
        m.SetFloat("_FadeEnd", radius);
        return m;
    }
    #endregion

    // =====================================================================
    #region Işık ve renk
    UniversalRenderPipelineAsset pipeline;
    float oldShadowDistance;
    SniperGunNew gun;

    public static void Create(Transform parent, Camera view)
    {
        var go = new GameObject("FrontierLook");
        go.transform.SetParent(parent, false);
        go.AddComponent<FrontierLook>().Setup(view);
    }

    void Setup(Camera view)
    {
        Light sun = RenderSettings.sun;
        Vector3 toSun = sun ? -sun.transform.forward : new Vector3(-0.67f, 0.52f, 0.53f);
        Shader skyShader = Find("FrontierSky");
        if (skyShader)
        {
            var sky = new Material(skyShader) { name = "FrontierSky" };
            sky.SetVector("_SunDir", toSun);
            sky.SetColor("_Horizon", haze);
            RenderSettings.skybox = sky;
        }
        if (sun)
        {
            sun.color = sunColor;
            sun.intensity = 1.8f;
            sun.shadowStrength = 0.92f;
        }
        RenderSettings.fogColor = haze;
        RenderSettings.fogDensity = 0.00105f;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.63f, 0.71f);
        RenderSettings.ambientEquatorColor = new Color(0.58f, 0.55f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.38f, 0.34f, 0.28f);
        DynamicGI.UpdateEnvironment();

        BuildVolume();
        EnablePostProcessing(view);

        pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline)
        {
            oldShadowDistance = pipeline.shadowDistance;
            pipeline.shadowDistance = Mathf.Max(oldShadowDistance, NearShadows);
        }
    }

    void BuildVolume()
    {
        // Sahnedeki hazır profil bu harita için ayarlanmadı: yalnızca kendi ayarımız çalışsın
        foreach (Volume v in FindObjectsByType<Volume>(FindObjectsSortMode.None)) v.enabled = false;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "Frontier (runtime)";
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.45f);
        bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(1f, 0.93f, 0.82f));
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.30f);
        color.contrast.Override(8f);
        color.saturation.Override(-4f);
        var tone = profile.Add<ShadowsMidtonesHighlights>(true);
        tone.shadows.Override(new Vector4(0.95f, 0.985f, 1.04f, 0f));       // gölgeler hafif soğuk
        tone.highlights.Override(new Vector4(1.025f, 1.0f, 0.955f, 0f));     // ışıklar sıcak
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.20f);
        vignette.smoothness.Override(0.55f);

        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
    }

    /// <summary>
    /// Efekt, kamera yığınının EN SONUNDA uygulanır: silah da dünyayla aynı renk ayarından geçsin.
    /// </summary>
    static void EnablePostProcessing(Camera view)
    {
        if (!view) return;
        UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData(), last = data;
        if (data.renderType == CameraRenderType.Base && data.cameraStack != null)
            foreach (Camera c in data.cameraStack)
                if (c && c.isActiveAndEnabled) last = c.GetUniversalAdditionalCameraData();
        last.renderPostProcessing = true;
        last.volumeLayerMask |= 1;      // efekt objesi Default katmanında
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    }

    void LateUpdate()
    {
        if (!pipeline) return;
        // Dürbünle bakarken görüş dar: aynı gölge çözünürlüğü çok daha uzağa yeter
        if (!gun) gun = FindAnyObjectByType<SniperGunNew>();
        float want = Mathf.Max(oldShadowDistance, gun && gun.IsScoped ? ScopedShadows : NearShadows);
        if (!Mathf.Approximately(pipeline.shadowDistance, want)) pipeline.shadowDistance = want;
    }

    void OnDestroy()
    {
        if (pipeline) pipeline.shadowDistance = oldShadowDistance;
    }
    #endregion
}
