using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dünya inşa araç seti: primitif şekiller, materyal önbelleği ve hazır parçalar
/// (kasa, varil, kum torbası, çam, ev, kule, konteyner, merdiven...).
/// Statik objeler "Static" kökü altında toplanır ve sonunda tek seferde batch'lenir (performans).
/// </summary>
public class WorldKit
{
    public readonly Transform root;
    public readonly Transform staticRoot;
    public readonly Transform dynamicRoot;
    /// <summary>Hazır modellerin kökü (statik batch'e girmez; modeller okunabilir olmak zorunda değil).</summary>
    public readonly Transform propRoot;
    readonly System.Random rng;

    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    static Shader litShader;

    public WorldKit(Transform root, int seed)
    {
        this.root = root;
        staticRoot = new GameObject("Static").transform;
        staticRoot.SetParent(root, false);
        dynamicRoot = new GameObject("Dynamic").transform;
        dynamicRoot.SetParent(root, false);
        propRoot = new GameObject("Props").transform;
        propRoot.SetParent(root, false);
        rng = new System.Random(seed);
    }

    // =====================================================================
    #region Rastgelelik
    public float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    public int Range(int min, int maxExclusive) => rng.Next(min, maxExclusive);
    public bool Chance(float p) => rng.NextDouble() < p;
    public T Pick<T>(IList<T> list) => list[rng.Next(list.Count)];
    public Color Vary(Color c, float amount = 0.06f)
    {
        float v = Range(-amount, amount);
        return new Color(Mathf.Clamp01(c.r + v), Mathf.Clamp01(c.g + v), Mathf.Clamp01(c.b + v), c.a);
    }
    #endregion

    // =====================================================================
    #region Materyal
    public static Material Mat(Color color, float smoothness = 0.15f, float metallic = 0f, Color? emission = null)
    {
        string key = $"{ColorUtility.ToHtmlStringRGBA(color)}_{smoothness:0.00}_{metallic:0.00}_{(emission.HasValue ? ColorUtility.ToHtmlStringRGB(emission.Value) : "-")}";
        if (materials.TryGetValue(key, out Material cached) && cached) return cached;

        if (!litShader) litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (!litShader) litShader = Shader.Find("Standard");

        var mat = new Material(litShader) { name = "World_" + key };
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Glossiness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        materials[key] = mat;
        return mat;
    }
    #endregion

    // =====================================================================
    #region Temel şekiller
    Transform Parent(Transform parent, bool isStatic) => parent ? parent : (isStatic ? staticRoot : dynamicRoot);

    GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Quaternion rotation,
                         Material mat, bool collider, Transform parent, bool isStatic)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(Parent(parent, isStatic), false);
        go.transform.SetPositionAndRotation(position, rotation);
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        else FitCollider(go, type, scale);
        go.isStatic = isStatic;
        return go;
    }

    /// <summary>
    /// Unity'nin hazır silindir ve küre collider'ları ölçekle yassılaşmaz: silindir kapsül olur (7 m'lik
    /// ince bir pist 7 m yarıçaplı görünmez küreye dönüşür), elips en uzun ekseni kadar bir küre olur.
    /// Bu şekillerde görünen mesh'in kendisini kullan; mermi boşluğa çarpmasın.
    /// </summary>
    static void FitCollider(GameObject go, PrimitiveType type, Vector3 scale)
    {
        bool cylinder = type == PrimitiveType.Cylinder;
        float min = Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z)), max = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
        bool ellipsoid = type == PrimitiveType.Sphere && max > min * 1.02f;
        if (!cylinder && !ellipsoid) return;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        mc.convex = cylinder;   // dışbükey: içi dolu sayılır (askerler içine girmesin)
    }

    /// <summary>Merkezden kutu.</summary>
    public GameObject Box(Vector3 center, Vector3 size, Color color, float yaw = 0f, bool collider = true,
                          Transform parent = null, bool isStatic = true, float smooth = 0.15f, Color? emission = null)
    {
        return Primitive(PrimitiveType.Cube, "Box", center, size, Quaternion.Euler(0f, yaw, 0f),
            Mat(color, smooth, 0f, emission), collider, parent, isStatic);
    }

    /// <summary>Tabanı yerde duran kutu (center = taban ortası).</summary>
    public GameObject BoxOnGround(Vector3 baseCenter, Vector3 size, Color color, float yaw = 0f, bool collider = true,
                                  Transform parent = null, bool isStatic = true)
    {
        return Box(baseCenter + Vector3.up * size.y * 0.5f, size, color, yaw, collider, parent, isStatic);
    }

    /// <summary>Tabanı verilen noktada olan silindir.</summary>
    public GameObject Cylinder(Vector3 baseCenter, float radius, float height, Color color, bool collider = true,
                               Transform parent = null, bool isStatic = true, float smooth = 0.2f, Color? emission = null)
    {
        return Primitive(PrimitiveType.Cylinder, "Cylinder", baseCenter + Vector3.up * height * 0.5f,
            new Vector3(radius * 2f, height * 0.5f, radius * 2f), Quaternion.identity,
            Mat(color, smooth, 0f, emission), collider, parent, isStatic);
    }

    /// <summary>Yatay silindir (boru, tekerlek). axisYaw: borunun yatay yönü.</summary>
    public GameObject LyingCylinder(Vector3 center, float radius, float length, Color color, float axisYaw,
                                    bool collider = true, Transform parent = null, bool isStatic = true)
    {
        return Primitive(PrimitiveType.Cylinder, "Pipe", center, new Vector3(radius * 2f, length * 0.5f, radius * 2f),
            Quaternion.Euler(0f, axisYaw, 90f), Mat(color, 0.3f), collider, parent, isStatic);
    }

    /// <summary>Küre/elipsoid. meshCollider: ölçekli kürelerde doğru çarpışma (tepe, kaya).</summary>
    public GameObject Sphere(Vector3 center, Vector3 scale, Color color, bool collider = true, bool meshCollider = false,
                             Transform parent = null, bool isStatic = true, Color? emission = null)
    {
        GameObject go = Primitive(PrimitiveType.Sphere, "Sphere", center, scale, Quaternion.identity,
            Mat(color, 0.1f, 0f, emission), collider && !meshCollider, parent, isStatic);
        if (collider && meshCollider)
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        return go;
    }

    GameObject CustomMesh(string name, Mesh mesh, Vector3 position, Vector3 scale, Quaternion rotation, Color color,
                          bool collider, Transform parent, bool isStatic)
    {
        var go = new GameObject(name);
        go.transform.SetParent(Parent(parent, isStatic), false);
        go.transform.SetPositionAndRotation(position, rotation);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat(color, 0.1f);
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.isStatic = isStatic;
        return go;
    }

    public GameObject Cone(Vector3 basePos, float radius, float height, Color color, bool collider = false,
                           Transform parent = null, bool isStatic = true)
    {
        return CustomMesh("Cone", MeshUtil.Cone, basePos, new Vector3(radius * 2f, height, radius * 2f),
            Quaternion.Euler(0f, Range(0f, 360f), 0f), color, collider, parent, isStatic);
    }

    /// <summary>Üçgen çatı. size: (uzunluk boyunca sırt, yükseklik, derinlik).</summary>
    public GameObject Prism(Vector3 baseCenter, Vector3 size, Color color, float yaw = 0f, bool collider = true,
                            Transform parent = null, bool isStatic = true)
    {
        return CustomMesh("Roof", MeshUtil.Prism, baseCenter, size, Quaternion.Euler(0f, yaw, 0f), color, collider, parent, isStatic);
    }

    public void InvisibleWall(Vector3 center, Vector3 size)
    {
        var go = new GameObject("Boundary");
        go.layer = 2; // Ignore Raycast: oyuncuyu durdurur ama uzağa atılan mermiyi yutmaz
        go.transform.SetParent(staticRoot, false);
        go.transform.position = center;
        go.AddComponent<BoxCollider>().size = size;
    }
    #endregion

    // =====================================================================
    #region Hazır modeller (CC0 paketleri)
    /// <summary>Hazır modeli yerleştirir (oranları korur). Model yoksa null.</summary>
    public GameObject Model(string path, Vector3 basePos, float yaw, float size, ModelLibrary.Fit fit,
                            bool collider = true, float colliderShrink = 1f)
    {
        return ModelLibrary.Spawn(path, basePos, yaw, size, fit, propRoot, collider, colliderShrink);
    }

    /// <summary>Listeden rastgele bir modeli yerleştirir (hiçbiri yoksa null).</summary>
    public GameObject ModelPick(string[] paths, Vector3 basePos, float yaw, float size, ModelLibrary.Fit fit,
                                bool collider = true, float colliderShrink = 1f)
    {
        string path = paths[rng.Next(paths.Length)];
        GameObject go = Model(path, basePos, yaw, size, fit, collider, colliderShrink);
        if (go) return go;
        foreach (string p in paths)
        {
            go = Model(p, basePos, yaw, size, fit, collider, colliderShrink);
            if (go) return go;
        }
        return null;
    }

    /// <summary>
    /// Modeli tam verilen kutu ölçüsüne getirir (x: genişlik, y: yükseklik, z: uzunluk).
    /// Modelin uzun yatay ekseni otomatik olarak z'ye hizalanır. Konteyner gibi kutu şekilli modeller için.
    /// </summary>
    public GameObject ModelBox(string path, Vector3 baseCenter, float yaw, Vector3 size, bool collider = true)
    {
        GameObject prefab = ModelLibrary.Load(path);
        if (!prefab) return null;

        var holder = new GameObject(prefab.name);
        holder.transform.SetParent(propRoot, false);
        holder.transform.SetPositionAndRotation(baseCenter, Quaternion.Euler(0f, yaw, 0f));

        GameObject model = Object.Instantiate(prefab, holder.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Bounds b = ModelLibrary.LocalBounds(model);
        if (b.size.x <= 0.0001f || b.size.y <= 0.0001f || b.size.z <= 0.0001f) return holder;

        bool rotate = b.size.x > b.size.z;
        model.transform.localRotation = rotate ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        model.transform.localScale = rotate
            ? new Vector3(size.z / b.size.x, size.y / b.size.y, size.x / b.size.z)
            : new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
        Vector3 anchor = Vector3.Scale(new Vector3(b.center.x, b.min.y, b.center.z), model.transform.localScale);
        model.transform.localPosition = -(model.transform.localRotation * anchor);

        if (collider)
        {
            var box = holder.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
        }
        return holder;
    }

    static readonly string[] PineModels = { "Nature/tree_pineTallA", "Nature/tree_pineTallB", "Nature/tree_pineTallC", "Nature/tree_pineTallD", "Nature/tree_pineRoundA", "Nature/tree_pineRoundC" };
    static readonly string[] LeafyTreeModels = { "Nature/tree_default", "Nature/tree_oak", "Nature/tree_detailed" };
    static readonly string[] RockModels = { "Nature/rock_largeA", "Nature/rock_largeB", "Nature/rock_largeC", "Nature/rock_largeD", "Nature/rock_largeE", "Nature/rock_largeF" };
    static readonly string[] TallRockModels = { "Nature/rock_tallA", "Nature/rock_tallB", "Nature/rock_tallC" };
    static readonly string[] StoneModels = { "Nature/stone_largeA", "Nature/stone_largeB", "Nature/stone_largeC" };
    static readonly string[] CactusModels = { "Nature/cactus_tall", "Nature/cactus_short" };
    static readonly string[] PalmModels = { "Nature/tree_palmTall", "Nature/tree_palmBend" };
    static readonly string[] BushModels = { "Nature/plant_bush", "Nature/plant_bushLarge" };
    static readonly string[] TruckModels = { "Cars/truck", "Cars/truck-flat" };
    static readonly string[] VanModels = { "Cars/van", "Cars/suv", "Cars/delivery" };
    static readonly string[] TentModels = { "Nature/tent_detailedOpen", "Nature/tent_detailedClosed", "Survival/tent-canvas" };
    static readonly string[] ContainerModels = { "Industrial/shipping-container-a", "Industrial/shipping-container-b", "Industrial/shipping-container-c" };
    static readonly string[] IndustrialBuildings = { "Industrial/building-a", "Industrial/building-c", "Industrial/building-f", "Industrial/building-k", "Industrial/building-r" };

    public void Cactus(Vector3 pos) => ModelPick(CactusModels, pos, Range(0f, 360f), Range(1.6f, 3.2f), ModelLibrary.Fit.Height, true, 0.5f);
    public void Palm(Vector3 pos) => ModelPick(PalmModels, pos, Range(0f, 360f), Range(6f, 9f), ModelLibrary.Fit.Height, true, 0.15f);
    public void Bush(Vector3 pos) => ModelPick(BushModels, pos, Range(0f, 360f), Range(0.8f, 1.6f), ModelLibrary.Fit.Height, false);
    public void LeafyTree(Vector3 pos, float height) => ModelPick(LeafyTreeModels, pos, Range(0f, 360f), height, ModelLibrary.Fit.Height, true, 0.2f);
    public void TallRock(Vector3 pos, float height) => ModelPick(TallRockModels, pos, Range(0f, 360f), height, ModelLibrary.Fit.Height, true, 0.8f);
    public void Stone(Vector3 pos, float size) => ModelPick(StoneModels, pos, Range(0f, 360f), size, ModelLibrary.Fit.Largest, true, 0.85f);
    public void Van(Vector3 pos, float yaw) { if (!ModelPick(VanModels, pos, yaw, 5f, ModelLibrary.Fit.Largest, true, 0.9f)) Truck(pos, yaw, new Color(0.3f, 0.3f, 0.32f)); }
    public void LogStack(Vector3 pos, float yaw) => Model("Nature/log_stack", pos, yaw, 2.2f, ModelLibrary.Fit.Largest, true);
    public void Campfire(Vector3 pos) => Model("Nature/campfire_logs", pos, Range(0f, 360f), 1.3f, ModelLibrary.Fit.Largest, false);
    public void IndustrialBuilding(Vector3 pos, float yaw, float height) => ModelPick(IndustrialBuildings, pos, yaw, height, ModelLibrary.Fit.Height, true);
    public void Tank(Vector3 pos, float height) => ModelPick(new[] { "Industrial/detail-tank-large", "Industrial/detail-tank" }, pos, Range(0f, 360f), height, ModelLibrary.Fit.Height, true);
    public void WaterTower(Vector3 pos, float height) => Model("Industrial/water-tower", pos, Range(0f, 360f), height, ModelLibrary.Fit.Height, true, 0.7f);
    public void Chimney(Vector3 pos, float height) => ModelPick(new[] { "Industrial/chimney-large", "Industrial/chimney-medium" }, pos, 0f, height, ModelLibrary.Fit.Height, true);
    public void MetalShed(Vector3 pos, float yaw, float size) => Model("Survival/structure-metal", pos, yaw, size, ModelLibrary.Fit.Largest, true);
    #endregion

    // =====================================================================
    #region Hazır parçalar
    /// <summary>Yönüne göre dünya ofseti (yaw derece).</summary>
    public static Vector3 Rot(float yaw, Vector3 local) => Quaternion.Euler(0f, yaw, 0f) * local;

    public void Crate(Vector3 pos, float size, Color color, float yaw = 0f)
    {
        GameObject model = Model(Chance(0.5f) ? "Survival/box-large" : "Survival/box", pos, yaw, size, ModelLibrary.Fit.Height);
        if (model) return;
        BoxOnGround(pos, Vector3.one * size, Vary(color), yaw);
        // kenar çıtaları
        Box(pos + Vector3.up * size * 0.5f, new Vector3(size * 1.02f, size * 0.12f, size * 1.02f), Vary(color * 0.75f, 0.03f), yaw, false);
    }

    public void CrateStack(Vector3 pos, Color color, float yaw = 0f)
    {
        float s = Range(1.1f, 1.5f);
        Crate(pos, s, color, yaw);
        if (Chance(0.6f)) Crate(pos + Rot(yaw, new Vector3(s * 1.05f, 0f, 0f)), s * 0.9f, color, yaw + Range(-10f, 10f));
        if (Chance(0.5f)) Crate(pos + Vector3.up * s, s * 0.8f, color, yaw + Range(-20f, 20f));
    }

    public void Barrel(Vector3 pos, Color color)
    {
        GameObject model = Model("Survival/barrel", pos, Range(0f, 360f), 1f, ModelLibrary.Fit.Height);
        if (model)
        {
            ModelLibrary.Tint(model, Color.Lerp(Color.white, color * 1.6f, 0.5f), "");
            return;
        }
        Cylinder(pos, 0.32f, 0.95f, Vary(color), true, null, true, 0.4f);
        Cylinder(pos + Vector3.up * 0.32f, 0.33f, 0.05f, color * 0.7f, false);
        Cylinder(pos + Vector3.up * 0.65f, 0.33f, 0.05f, color * 0.7f, false);
    }

    public void BarrelGroup(Vector3 pos, Color color)
    {
        int n = Range(2, 5);
        for (int i = 0; i < n; i++)
            Barrel(pos + new Vector3(Range(-0.8f, 0.8f), 0f, Range(-0.8f, 0.8f)), color);
    }

    /// <summary>
    /// Atış mazgalı: iki yanı yüksek, ortası alçak kum torbası. Ayakta ve eğilerek yanlarda korunulur,
    /// yatarak ortadan ateş edilir. centerOffset: alçak kısım hat boyunca ne kadar kaysın.
    /// outward: siperin dışına (düşmana) bakan yön; alçak sıra o tarafa yaslanır ki aşağısı görülsün.
    /// </summary>
    public void FiringPort(Vector3 from, Vector3 to, float height, Vector3 outward, Color color, float centerOffset = 0f)
    {
        const float half = 1.7f;
        Vector3 dir = (to - from).normalized;
        Vector3 mid = (from + to) * 0.5f + dir * centerOffset;
        Sandbags(from, mid - dir * (half + 0.1f), height, color);
        Sandbags(mid + dir * (half + 0.1f), to, height, color);
        Vector3 o = outward.normalized * 0.4f;
        Sandbags(mid - dir * half + o, mid + dir * half + o, PortHeight, color, 0.36f);
    }

    /// <summary>Mazgalın alçak kısmının yüksekliği (yatan oyuncunun gözü 0,6 m'de).</summary>
    public const float PortHeight = 0.45f;

    /// <summary>İki nokta arası kum torbası duvarı (siper).</summary>
    public void Sandbags(Vector3 from, Vector3 to, float height, Color color, float thickness = 0.75f)
    {
        Vector3 dir = to - from; dir.y = 0f;
        float length = dir.magnitude;
        if (length < 0.1f) return;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Vector3 mid = (from + to) * 0.5f;
        // Sıra yüksekliği siperin yüksekliğine tam bölünür: görünen tepe ile çarpışma kutusu aynı hizada
        int rows = Mathf.Max(1, Mathf.RoundToInt(height / 0.29f));
        float rowH = height / rows;
        for (int r = 0; r < rows; r++)
        {
            float offset = (r % 2) * 0.25f;
            Box(mid + Vector3.up * (rowH * (r + 0.5f)) + Rot(yaw, new Vector3(0f, 0f, offset - 0.12f)),
                new Vector3(thickness, rowH, length + 0.2f - offset), Vary(color, 0.04f), yaw, false, null, true, 0.05f);
        }
        // tek parça collider (siper)
        var col = new GameObject("SandbagCollider");
        col.transform.SetParent(staticRoot, false);
        col.transform.SetPositionAndRotation(mid + Vector3.up * height * 0.5f, Quaternion.Euler(0f, yaw, 0f));
        col.AddComponent<BoxCollider>().size = new Vector3(thickness, height, length + 0.2f);
    }

    /// <summary>
    /// Park hâlinde helikopter. Her parçanın çarpışması görünen şekline oturur: mermi kuyruğun altından,
    /// kızakların arasından geçer. Pervane yalnızca görseldir.
    /// </summary>
    public void Helicopter(Vector3 ground, Color body, Color metal)
    {
        Color glass = new Color(0.1f, 0.16f, 0.2f), dark = body * 0.7f;
        Sphere(ground + new Vector3(0f, 1.95f, 0f), new Vector3(2.5f, 2.3f, 5.4f), body);                         // gövde
        Sphere(ground + new Vector3(0f, 2.1f, -1.35f), new Vector3(2.2f, 1.75f, 3.1f), glass);                    // kokpit camı
        Box(ground + new Vector3(0f, 3.05f, 0.35f), new Vector3(1.1f, 0.6f, 2.3f), dark);                         // motor
        Box(ground + new Vector3(0f, 2.35f, 4.3f), new Vector3(0.5f, 0.55f, 4.2f), body);                         // kuyruk
        Box(ground + new Vector3(0f, 3.0f, 6.2f), new Vector3(0.14f, 1.7f, 0.8f), dark);                          // dikey kanat
        Box(ground + new Vector3(0f, 2.45f, 5.5f), new Vector3(2.1f, 0.1f, 0.5f), dark);                          // yatay kanat
        Cylinder(ground + new Vector3(0f, 3.3f, 0f), 0.13f, 0.4f, metal);                                         // mil
        foreach (float side in new[] { -1f, 1f })
        {
            Box(ground + new Vector3(side * 1.1f, 0.18f, -0.1f), new Vector3(0.12f, 0.12f, 4.2f), metal);         // kızak
            foreach (float z in new[] { -1.2f, 1f })
                Box(ground + new Vector3(side * 0.95f, 0.55f, z), new Vector3(0.1f, 0.75f, 0.1f), metal);
            Box(ground + new Vector3(side * 1.22f, 1.95f, 0.75f), new Vector3(0.06f, 1.2f, 1.2f), dark, 0f, false);   // kapı
        }
        var rotor = new GameObject("Rotor").transform;
        rotor.SetParent(dynamicRoot, false);
        rotor.position = ground + new Vector3(0f, 3.7f, 0f);
        Box(rotor.position, new Vector3(10.5f, 0.06f, 0.35f), metal, 0f, false, rotor, false);
        Box(rotor.position, new Vector3(0.35f, 0.06f, 10.5f), metal, 0f, false, rotor, false);
        rotor.gameObject.AddComponent<Spinner>().degreesPerSecond = 12f;
    }

    public void Pine(Vector3 pos, float scale, Color leaves, Color trunk, Color? snow = null)
    {
        GameObject model = ModelPick(PineModels, pos, Range(0f, 360f), 5.8f * scale, ModelLibrary.Fit.Height, true, 0.22f);
        if (model)
        {
            if (snow.HasValue) ModelLibrary.Tint(model, Color.Lerp(Color.white, snow.Value, 0.5f), "");
            return;
        }
        Cylinder(pos, 0.18f * scale, 1.6f * scale, trunk, true);
        float h = 2.2f * scale;
        for (int i = 0; i < 3; i++)
        {
            float y = (1.1f + i * 1.25f) * scale;
            float r = (1.6f - i * 0.4f) * scale;
            Cone(pos + Vector3.up * y, r, h, Vary(leaves, 0.04f));
            if (snow.HasValue) Cone(pos + Vector3.up * (y + h * 0.55f), r * 0.45f, h * 0.45f, snow.Value);
        }
    }

    public void Rock(Vector3 pos, float size, Color color)
    {
        GameObject model = ModelPick(RockModels, pos, Range(0f, 360f), size * 1.3f, ModelLibrary.Fit.Largest, true, 0.85f);
        if (model)
        {
            ModelLibrary.Tint(model, Color.Lerp(Color.white, color * 1.5f, 0.55f), "");
            return;
        }
        var go = Box(pos + Vector3.up * size * 0.25f, new Vector3(size * Range(0.8f, 1.4f), size * Range(0.5f, 0.9f), size * Range(0.8f, 1.3f)),
            Vary(color), 0f, true);
        go.transform.rotation = Quaternion.Euler(Range(-15f, 15f), Range(0f, 360f), Range(-15f, 15f));
    }

    /// <summary>Basit bina: gövde + (düz çatı ve korkuluk | üçgen çatı) + kapı/pencere detayları.</summary>
    public void House(Vector3 baseCenter, Vector3 size, float yaw, Color wall, Color roof, bool pitchedRoof, Color? trim = null)
    {
        BoxOnGround(baseCenter, size, Vary(wall, 0.03f), yaw);
        Color dark = new Color(0.12f, 0.1f, 0.09f);
        Color t = trim ?? wall * 0.8f;

        // kapı ve pencereler (sadece görsel)
        Vector3 front = Rot(yaw, new Vector3(0f, 0f, -size.z * 0.5f - 0.03f));
        Box(baseCenter + front + Vector3.up * 1.1f, new Vector3(1.1f, 2.2f, 0.08f), dark, yaw, false);
        for (int i = -1; i <= 1; i += 2)
        {
            if (size.x < 5f) break;
            Vector3 w = Rot(yaw, new Vector3(i * size.x * 0.3f, 0f, 0f));
            Box(baseCenter + front + w + Vector3.up * Mathf.Min(1.8f, size.y * 0.6f), new Vector3(1.0f, 0.8f, 0.08f), dark, yaw, false);
        }

        Vector3 top = baseCenter + Vector3.up * size.y;
        if (pitchedRoof)
        {
            Prism(top, new Vector3(size.x + 0.6f, size.z * 0.45f, size.z + 0.6f), roof, yaw);
        }
        else
        {
            // düz çatı + korkuluk
            Box(top + Vector3.up * 0.05f, new Vector3(size.x + 0.2f, 0.1f, size.z + 0.2f), roof, yaw, false);
            float h = 0.6f;
            Box(top + Rot(yaw, new Vector3(0f, h * 0.5f, size.z * 0.5f)), new Vector3(size.x, h, 0.25f), t, yaw);
            Box(top + Rot(yaw, new Vector3(0f, h * 0.5f, -size.z * 0.5f)), new Vector3(size.x, h, 0.25f), t, yaw);
            Box(top + Rot(yaw, new Vector3(size.x * 0.5f, h * 0.5f, 0f)), new Vector3(0.25f, h, size.z), t, yaw);
            Box(top + Rot(yaw, new Vector3(-size.x * 0.5f, h * 0.5f, 0f)), new Vector3(0.25f, h, size.z), t, yaw);
        }
    }

    /// <summary>Gözcü kulesi. Platformun üst yüzey yüksekliğini döndürür.</summary>
    public float Watchtower(Vector3 baseCenter, float height, Color wood, Color roof, float yaw = 0f)
    {
        float half = 1.6f;
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(baseCenter + Rot(yaw, new Vector3(x * half, height * 0.5f, z * half)), new Vector3(0.25f, height, 0.25f), wood, yaw);

        // çapraz destekler
        Box(baseCenter + Vector3.up * height * 0.45f, new Vector3(half * 2f, 0.15f, 0.15f), wood, yaw + 0f, false);
        Box(baseCenter + Vector3.up * height * 0.45f, new Vector3(0.15f, 0.15f, half * 2f), wood, yaw, false);

        Box(baseCenter + Vector3.up * height, new Vector3(half * 2f + 0.6f, 0.2f, half * 2f + 0.6f), wood, yaw);
        float rail = 1.0f;
        for (int i = 0; i < 4; i++)
        {
            float a = yaw + i * 90f;
            Box(baseCenter + Vector3.up * (height + rail * 0.5f) + Rot(a, new Vector3(0f, 0f, half + 0.25f)),
                new Vector3(half * 2f + 0.6f, rail, 0.1f), wood * 0.9f, a, true);
        }
        // çatı direkleri ve çatı
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(baseCenter + Rot(yaw, new Vector3(x * half, height + 1.6f, z * half)), new Vector3(0.15f, 3.2f, 0.15f), wood, yaw, false);
        Prism(baseCenter + Vector3.up * (height + 3.2f), new Vector3(half * 2f + 1f, 1.2f, half * 2f + 1f), roof, yaw, false);
        return height + 0.1f;
    }

    public void Container(Vector3 baseCenter, float yaw, Color color)
    {
        Vector3 size = new Vector3(2.45f, 2.6f, 6.1f);
        GameObject model = ModelBox(ContainerModels[rng.Next(ContainerModels.Length)], baseCenter, yaw, size);
        if (model)
        {
            ModelLibrary.Tint(model, Color.Lerp(Color.white, color * 1.4f, 0.6f), "");
            return;
        }
        BoxOnGround(baseCenter, size, Vary(color, 0.04f), yaw);
        // oluklu görünüm için ince şeritler
        for (int i = -2; i <= 2; i++)
        {
            Vector3 o = Rot(yaw, new Vector3(0f, size.y * 0.5f, i * 1.1f));
            Box(baseCenter + o, new Vector3(size.x + 0.06f, size.y * 0.92f, 0.12f), color * 0.85f, yaw, false);
        }
    }

    public void Fence(Vector3 from, Vector3 to, float height, Color color)
    {
        Vector3 dir = to - from; dir.y = 0f;
        float length = dir.magnitude;
        if (length < 0.1f) return;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        int posts = Mathf.Max(2, Mathf.CeilToInt(length / 3f) + 1);
        for (int i = 0; i < posts; i++)
            BoxOnGround(Vector3.Lerp(from, to, i / (float)(posts - 1)), new Vector3(0.12f, height, 0.12f), color, yaw, false);
        Vector3 mid = (from + to) * 0.5f;
        Box(mid + Vector3.up * height * 0.85f, new Vector3(0.06f, 0.08f, length), color, yaw, false);
        Box(mid + Vector3.up * height * 0.45f, new Vector3(0.06f, 0.08f, length), color, yaw, false);
        // ince ama yüksek collider (tel örgü): oyuncuyu ve askerleri durdurur, mermi ve görüş geçer
        var col = new GameObject("FenceCollider");
        col.layer = 2; // Ignore Raycast
        col.transform.SetParent(staticRoot, false);
        col.transform.SetPositionAndRotation(mid + Vector3.up * height * 0.5f, Quaternion.Euler(0f, yaw, 0f));
        col.AddComponent<BoxCollider>().size = new Vector3(0.1f, height, length);
    }

    public void Truck(Vector3 baseCenter, float yaw, Color body)
    {
        if (ModelPick(TruckModels, baseCenter, yaw, 7f, ModelLibrary.Fit.Largest, true, 0.95f)) return;
        Color dark = new Color(0.08f, 0.08f, 0.08f);
        BoxOnGround(baseCenter + Rot(yaw, new Vector3(0f, 0.6f, -0.8f)), new Vector3(2.3f, 2.2f, 4.2f), Vary(body), yaw);
        BoxOnGround(baseCenter + Rot(yaw, new Vector3(0f, 0.6f, 2.3f)), new Vector3(2.2f, 1.6f, 1.8f), body * 0.9f, yaw);
        Box(baseCenter + Rot(yaw, new Vector3(0f, 1.75f, 3.21f)), new Vector3(1.9f, 0.6f, 0.05f), new Color(0.2f, 0.3f, 0.35f), yaw, false, null, true, 0.9f);
        for (int x = -1; x <= 1; x += 2)
            foreach (float z in new[] { -2f, 0.2f, 2.4f })
                LyingCylinder(baseCenter + Rot(yaw, new Vector3(x * 1.1f, 0.48f, z)), 0.48f, 0.35f, dark, yaw, false);
    }

    public void Tent(Vector3 baseCenter, float yaw, Color color)
    {
        if (ModelPick(TentModels, baseCenter, yaw, 4f, ModelLibrary.Fit.Largest, true)) return;
        Prism(baseCenter, new Vector3(3.2f, 2.2f, 3.6f), Vary(color), yaw);
    }

    public void LampPost(Vector3 pos, Color lightColor, float intensity = 2.5f, float range = 18f, float height = 6f)
    {
        Cylinder(pos, 0.1f, height, new Color(0.15f, 0.15f, 0.16f), true);
        Box(pos + Vector3.up * height, new Vector3(0.5f, 0.15f, 0.5f), new Color(0.15f, 0.15f, 0.16f), 0f, false);
        Box(pos + Vector3.up * (height - 0.12f), new Vector3(0.35f, 0.05f, 0.35f), lightColor, 0f, false, null, true, 0.5f, lightColor * 3f);
        AddLight(pos + Vector3.up * (height - 0.4f), lightColor, intensity, range);
    }

    public Light AddLight(Vector3 pos, Color color, float intensity, float range, LightType type = LightType.Point)
    {
        var go = new GameObject(type + "Light");
        go.transform.SetParent(dynamicRoot, false);
        go.transform.position = pos;
        var light = go.AddComponent<Light>();
        light.type = type;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    /// <summary>
    /// Yukarı çıkan merdiven (StairRamp ile görünmez rampası otomatik oluşur, takılmadan çıkılır).
    /// bottom: ilk basamağın ön-alt ortası, yaw: çıkış yönü.
    /// </summary>
    public void Stairs(Vector3 bottom, float yaw, float height, float width, Color color)
    {
        var stairRoot = new GameObject("Stairs");
        stairRoot.transform.SetParent(staticRoot, false);
        stairRoot.transform.SetPositionAndRotation(bottom, Quaternion.Euler(0f, yaw, 0f));

        float rise = 0.4f, run = 0.5f;
        int steps = Mathf.Max(1, Mathf.CeilToInt(height / rise));
        rise = height / steps;
        for (int i = 0; i < steps; i++)
        {
            float h = rise * (i + 1);
            float depth = run * (steps - i);
            var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "Step" + i;
            step.transform.SetParent(stairRoot.transform, false);
            // her basamak arkaya kadar uzanır (dolu merdiven bloğu)
            step.transform.localPosition = new Vector3(0f, h * 0.5f, run * i + depth * 0.5f);
            step.transform.localScale = new Vector3(width, h, depth);
            step.GetComponent<MeshRenderer>().sharedMaterial = Mat(i % 2 == 0 ? color : color * 0.92f);
            step.isStatic = true;
        }
        stairRoot.AddComponent<StairRamp>();
    }

    /// <summary>Statik objeleri birleştirir (çizim çağrısını ciddi azaltır).</summary>
    public void Finish()
    {
        StaticBatchingUtility.Combine(staticRoot.gameObject);
    }
    #endregion
}
