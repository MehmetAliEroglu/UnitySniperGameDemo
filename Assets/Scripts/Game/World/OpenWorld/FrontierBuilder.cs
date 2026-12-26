using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// FrontierPlan'ı sahneye kurar. Harita 64 m'lik parçalara bölünür; her parçadaki ağaç, kaya ve bina tek
/// mesh'te birleştirilir (binlerce obje yerine birkaç yüz çizim) ve ekranda olmayan parçalar çizilmez.
/// Çarpışma için ayrı, görünmez collider'lar konur. Küçük süsler (ot, çalı) uzaktan gizlenir;
/// dürbünle yaklaşınca yeniden görünür.
/// </summary>
public static class FrontierBuilder
{
    /// <summary>En son kurulan harita (FrontierDirector okur).</summary>
    public static FrontierPlan Current { get; private set; }

    // Hazır modellerin materyal adına göre savaş paleti
    static readonly Dictionary<string, Color> palette = new Dictionary<string, Color>
    {
        { "woodBarkDark", new Color(0.24f, 0.19f, 0.14f) }, { "woodBark", new Color(0.31f, 0.25f, 0.18f) }, { "woodInner", new Color(0.55f, 0.44f, 0.29f) },
        { "woodDark", new Color(0.20f, 0.15f, 0.11f) }, { "wood", new Color(0.38f, 0.29f, 0.19f) },
        { "grass", new Color(0.34f, 0.39f, 0.19f) }, { "dirt", new Color(0.43f, 0.41f, 0.37f) }, { "stone", new Color(0.46f, 0.45f, 0.42f) }, { "_defaultMat", new Color(0.41f, 0.40f, 0.36f) },
        { "colorRedDark", new Color(0.21f, 0.24f, 0.15f) }, { "colorRed", new Color(0.29f, 0.32f, 0.20f) },
    };
    static readonly Color[] pineLeaves = { new Color(0.15f, 0.22f, 0.13f), new Color(0.18f, 0.26f, 0.14f), new Color(0.22f, 0.27f, 0.14f) };
    static readonly Color[] broadLeaves = { new Color(0.31f, 0.36f, 0.16f), new Color(0.42f, 0.38f, 0.16f), new Color(0.47f, 0.33f, 0.14f) };

    class Part { public Vector3[] v, n; public Vector2[] uv; public Color32[] c;    // c yalnızca kendi bitkilerimizde (ton + rüzgâr)
        public int[] tris; public Material material; public string materialName; }
    class Source { public List<Part> parts = new List<Part>(); public Bounds bounds; public List<(Mesh mesh, Matrix4x4 local)> meshes = new List<(Mesh, Matrix4x4)>(); }
    class Bucket { public List<Vector2> place; public List<Color32> c; public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> tris = new List<int>(); }

    static readonly Dictionary<string, Source> sources = new Dictionary<string, Source>();
    static Dictionary<(int chunk, bool detail, Material mat), Bucket> buckets;
    static Transform[] colliderRoots;

    public static void Build(int seed, WorldKit kit, WorldLayout L)
    {
        FrontierPlan plan = Current = FrontierGenerator.Generate(seed);
        sources.Clear();
        buckets = new Dictionary<(int, bool, Material), Bucket>();

        Ground(plan, kit.dynamicRoot);

        Transform colliders = new GameObject("Colliders").transform;
        colliders.SetParent(kit.dynamicRoot, false);
        colliderRoots = new Transform[FrontierPlan.Chunks * FrontierPlan.Chunks];
        for (int i = 0; i < colliderRoots.Length; i++)
        {
            colliderRoots[i] = new GameObject("C" + i).transform;
            colliderRoots[i].SetParent(colliders, false);
        }
        foreach (FrontierProp p in plan.props) Place(p, kit);
        Flush(kit.dynamicRoot);
        buckets = null;
        colliderRoots = null;
        sources.Clear();

        foreach (Vector3 s in plan.smokes) SmokeColumn(s, kit.dynamicRoot);
        foreach (Vector3 f in plan.fires)
        {
            kit.Cone(f + Vector3.up * 0.1f, 0.16f, 0.5f, new Color(1f, 0.5f, 0.15f), false, kit.dynamicRoot, false)
               .GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(1f, 0.45f, 0.1f), 0f, 0f, new Color(3f, 1.1f, 0.25f));
            Light light = kit.AddLight(f + Vector3.up * 0.7f, new Color(1f, 0.55f, 0.25f), 2.2f, 9f);
            light.gameObject.AddComponent<LightFlicker>().baseIntensity = 2.2f;
        }
        foreach (Vector3 c in plan.crows) FrontierCrows.Create(c, kit.dynamicRoot);

        // Harita sınırı (dik tepelerin üstünde)
        const float half = FrontierPlan.Size * 0.5f - 7f, mid = FrontierPlan.Size * 0.5f;
        kit.InvisibleWall(new Vector3(-half, 100f, mid), new Vector3(1f, 400f, FrontierPlan.Size));
        kit.InvisibleWall(new Vector3(half, 100f, mid), new Vector3(1f, 400f, FrontierPlan.Size));
        kit.InvisibleWall(new Vector3(0f, 100f, mid - half), new Vector3(FrontierPlan.Size, 400f, 1f));
        kit.InvisibleWall(new Vector3(0f, 100f, mid + half), new Vector3(FrontierPlan.Size, 400f, 1f));

        L.playerSpawn = plan.start + Vector3.up * 0.1f;
        L.playerYaw = plan.startYaw;
        L.extraction = plan.exit;
        L.sightRange = 125f;
        L.focus = plan.places.Count > 0 ? plan.places[0].center : plan.start;
        L.soldiers.AddRange(plan.soldiers);
        L.style = new SoldierStyle
        {
            uniform = new Color(0.40f, 0.38f, 0.29f), vest = new Color(0.25f, 0.24f, 0.18f), helmet = new Color(0.32f, 0.33f, 0.27f),
            skin = new Color(0.8f, 0.62f, 0.48f), vipCoat = new Color(0.2f, 0.2f, 0.22f), vipHat = new Color(0.6f, 0.1f, 0.1f)
        };
    }

    // =====================================================================
    #region Zemin
    static void Ground(FrontierPlan plan, Transform parent)
    {
        Material mat = FrontierLook.Ground(plan);
        if (!mat) mat = GroundMaterial(plan);       // shader yoksa eski düz görünüm
        const int N = FrontierPlan.Size + 1, C = FrontierPlan.ChunkSize, K = FrontierPlan.Chunks;
        float[] h = plan.heights;
        for (int cz = 0; cz < K; cz++)
            for (int cx = 0; cx < K; cx++)
            {
                int step = plan.fine[cz * K + cx] ? 1 : 2, side = C / step + 1;
                var v = new Vector3[side * side];
                var n = new Vector3[side * side];
                var uv = new Vector2[side * side];
                var tris = new int[(side - 1) * (side - 1) * 6];
                for (int z = 0; z < side; z++)
                    for (int x = 0; x < side; x++)
                    {
                        int gx = cx * C + x * step, gz = cz * C + z * step, i = z * side + x;
                        v[i] = new Vector3(gx + FrontierPlan.MinX, h[gz * N + gx], gz);
                        // Normal komşu parçalarla aynı hesaplanır: ek yerinde ışık çizgisi olmaz
                        int xa = Mathf.Max(0, gx - 2), xb = Mathf.Min(N - 1, gx + 2), za = Mathf.Max(0, gz - 2), zb = Mathf.Min(N - 1, gz + 2);
                        n[i] = new Vector3((h[gz * N + xa] - h[gz * N + xb]) / (xb - xa), 1f, (h[za * N + gx] - h[zb * N + gx]) / (zb - za)).normalized;
                        uv[i] = new Vector2(gx / (float)FrontierPlan.Size, gz / (float)FrontierPlan.Size);
                    }
                int t = 0;
                for (int z = 0; z < side - 1; z++)
                    for (int x = 0; x < side - 1; x++)
                    {
                        int a = z * side + x, b = a + 1, c = a + side, d = c + 1;
                        tris[t++] = a; tris[t++] = c; tris[t++] = d;
                        tris[t++] = a; tris[t++] = d; tris[t++] = b;
                    }
                var mesh = new Mesh { name = "Ground" };
                mesh.vertices = v;
                mesh.normals = n;
                mesh.uv = uv;
                mesh.triangles = tris;
                mesh.RecalculateBounds();

                var go = new GameObject($"Ground_{cx}_{cz}");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
    }

    static Material GroundMaterial(FrontierPlan plan)
    {
        const int T = 2048, N = FrontierPlan.Size + 1;
        var px = new Color32[T * T];
        Color[] src = plan.colors;
        uint noise = 2463534242u;
        for (int y = 0; y < T; y++)
        {
            float gz = y * (N - 1.001f) / (T - 1);
            int iz = (int)gz; float fz = gz - iz;
            for (int x = 0; x < T; x++)
            {
                float gx = x * (N - 1.001f) / (T - 1);
                int ix = (int)gx; float fx = gx - ix;
                int i = iz * N + ix;
                Color a = src[i], b = src[i + 1], c = src[i + N], d = src[i + N + 1];
                float wa = (1f - fx) * (1f - fz), wb = fx * (1f - fz), wc = (1f - fx) * fz, wd = fx * fz;
                noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                float g = 0.93f + (noise & 1023) * (0.14f / 1023f);    // toprak taneleri
                px[y * T + x] = new Color32(
                    (byte)(Mathf.Clamp01((a.r * wa + b.r * wb + c.r * wc + d.r * wd) * g) * 255f),
                    (byte)(Mathf.Clamp01((a.g * wa + b.g * wb + c.g * wc + d.g * wd) * g) * 255f),
                    (byte)(Mathf.Clamp01((a.b * wa + b.b * wb + c.b * wc + d.b * wd) * g) * 255f), 255);
            }
        }
        var tex = new Texture2D(T, T, TextureFormat.RGBA32, true) { name = "FrontierGround", wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
        tex.SetPixels32(px);
        tex.Apply(true, true);
        var mat = new Material(WorldKit.Mat(Color.white, 0.04f)) { name = "FrontierGround", mainTexture = tex };
        mat.SetTexture("_BaseMap", tex);
        return mat;
    }
    #endregion

    // =====================================================================
    #region Parçalar
    static int ChunkOf(Vector3 p)
    {
        int x = Mathf.Clamp((int)((p.x - FrontierPlan.MinX) / FrontierPlan.ChunkSize), 0, FrontierPlan.Chunks - 1);
        int z = Mathf.Clamp((int)(p.z / FrontierPlan.ChunkSize), 0, FrontierPlan.Chunks - 1);
        return z * FrontierPlan.Chunks + x;
    }

    static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);

    static void Place(FrontierProp p, WorldKit kit)
    {
        Source src = p.shape == FrontierProp.Shape.Model ? ModelSource(p.model) : ShapeSource(p.shape);
        if (src == null || src.parts.Count == 0) return;

        Quaternion rot = Quaternion.Euler(p.euler);
        Vector3 scale, pos = p.pos;
        if (p.shape == FrontierProp.Shape.Model)
        {
            Vector3 b = src.bounds.size;
            // Konteyner gibi modellerde yön önemli: uzun kenar yerel z'ye gelsin
            float current = p.fitHeight ? b.y : Mathf.Max(b.x, Mathf.Max(b.y, b.z));
            scale = Vector3.one * (p.size.x / Mathf.Max(0.0001f, current));
            pos -= rot * new Vector3(0f, src.bounds.min.y * scale.y, 0f);
        }
        else scale = p.shape == FrontierProp.Shape.Cylinder ? new Vector3(p.size.x, p.size.y * 0.5f, p.size.z) : p.size;

        int chunk = ChunkOf(p.pos);
        Matrix4x4 m = Matrix4x4.TRS(pos, rot, scale);
        bool finished = p.visible && p.shape != FrontierProp.Shape.Model && FrontierLook.Wall(p.surface);
        if (finished) Finish(p, src.parts[0], m, rot, chunk);
        else if (p.visible)
        {
            Material shapeMat = p.shape != FrontierProp.Shape.Model || p.tint ? WorldKit.Mat(Opaque(p.color), 0.1f) : null;
            int shade = Mathf.Abs(Mathf.RoundToInt(p.pos.x * 1.7f) + Mathf.RoundToInt(p.pos.z * 2.3f)) % 3;
            foreach (Part part in src.parts)
            {
                Material mat = shapeMat ? shapeMat : MaterialFor(part, shade);
                var key = (chunk, p.detail, mat);
                if (!buckets.TryGetValue(key, out Bucket b)) buckets[key] = b = new Bucket();
                Append(b, part, m, scale);
            }
        }
        if (p.collider) AddCollider(p, src, chunk, pos, rot, scale);
    }

    /// <summary>
    /// Dokulu yüzey: doku metreyle, dünyaya göre döşenir; yan yana duvar parçalarında desen kesilmez.
    /// Ahşapta damar, parçanın uzun kenarı boyunca gider.
    /// </summary>
    static void Finish(FrontierProp p, Part part, Matrix4x4 m, Quaternion rot, int chunk)
    {
        Vector3 size = p.size;
        Vector3[] axis = { rot * Vector3.right, rot * Vector3.up, rot * Vector3.forward };
        bool box = p.shape == FrontierProp.Shape.Box, board = p.surface == FrontierProp.Surface.Wood && Mathf.Min(size.x, Mathf.Min(size.y, size.z)) < 0.3f;
        var inv = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
        float top = float.MinValue;
        foreach (Vector3 v in part.v) top = Mathf.Max(top, m.MultiplyPoint3x4(v).y);
        // Her tahta dokunun başka yerinden kesilir
        int cut = Mathf.Abs(Mathf.RoundToInt(p.pos.x * 7.3f) + Mathf.RoundToInt(p.pos.y * 11.7f) + Mathf.RoundToInt(p.pos.z * 5.9f)) % 10;

        for (int i = 0; i < part.tris.Length; i += 3)
        {
            Vector3 face = Vector3.zero;
            for (int k = 0; k < 3; k++) face += rot * Vector3.Scale(part.n[part.tris[i + k]], inv).normalized;
            face.Normalize();

            // Çatının üçgen alnı ve altı kiremit değil tahta
            FrontierProp.Surface surface = p.surface;
            Color tint = p.color;
            if (surface == FrontierProp.Surface.Tiles && !box && face.y < 0.25f) { surface = FrontierProp.Surface.Wood; tint = new Color(0.34f, 0.27f, 0.20f); }

            Vector3 along, across;
            float squeeze = 1f, offset = 0f, slide = 0f;
            if (board && box)
            {
                int n = 0, best = -1, second = -1;
                for (int a = 1; a < 3; a++) if (Mathf.Abs(Vector3.Dot(axis[a], face)) > Mathf.Abs(Vector3.Dot(axis[n], face))) n = a;
                for (int a = 0; a < 3; a++) if (a != n) { if (best < 0) best = a; else second = a; }
                if (size[second] > size[best]) { int t = best; best = second; second = t; }
                along = axis[best]; across = axis[second];
                if (size[second] < 0.3f) { squeeze = 0.17f / size[second]; offset = 0.1f; }     // ince parça: tek tahta
                offset += cut * 0.2f; slide = cut * 0.37f;
            }
            else
            {
                along = Vector3.Cross(Vector3.up, face);
                along = along.sqrMagnitude > 0.01f ? along.normalized : axis[0];
                across = Vector3.Cross(face, along);
            }

            Material mat = FrontierLook.Wall(surface);
            var key = (chunk, p.detail, mat);
            if (!buckets.TryGetValue(key, out Bucket b)) buckets[key] = b = new Bucket { c = new List<Color32>(), place = new List<Vector2>() };
            for (int k = 0; k < 3; k++)
            {
                int j = part.tris[i + k];
                Vector3 w = m.MultiplyPoint3x4(part.v[j]), from = board && box ? w - p.pos : w;
                b.tris.Add(b.v.Count);
                b.v.Add(w);
                b.n.Add((rot * Vector3.Scale(part.n[j], inv)).normalized);
                b.c.Add(tint);
                b.uv.Add(new Vector2(Vector3.Dot(from, along) + slide, Vector3.Dot(from, across) * squeeze + offset));
                b.place.Add(new Vector2(w.y - Current.Height(w.x, w.z), box ? top - w.y : 9f));
            }
        }
    }

    static Material MaterialFor(Part part, int shade)
    {
        string n = part.materialName;
        if (part.c != null)
        {
            Material plant = FrontierLook.Plant(n, shade);
            if (plant) return plant;
        }
        if (n.StartsWith("leafsDark")) return WorldKit.Mat(pineLeaves[shade], 0.03f);
        if (n.StartsWith("leafs")) return WorldKit.Mat(broadLeaves[shade], 0.03f);
        return palette.TryGetValue(n, out Color c) ? WorldKit.Mat(c, 0.05f) : part.material;
    }

    static void Append(Bucket b, Part part, Matrix4x4 m, Vector3 scale)
    {
        int start = b.v.Count;
        var inv = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        Matrix4x4 r = m * Matrix4x4.Scale(inv);     // sadece dönüş
        for (int i = 0; i < part.v.Length; i++)
        {
            b.v.Add(m.MultiplyPoint3x4(part.v[i]));
            b.n.Add(r.MultiplyVector(Vector3.Scale(part.n[i], inv)).normalized);
        }
        if (part.c != null) (b.c ??= new List<Color32>()).AddRange(part.c);
        else b.uv.AddRange(part.uv);
        for (int i = 0; i < part.tris.Length; i++) b.tris.Add(part.tris[i] + start);
    }

    static void AddCollider(FrontierProp p, Source src, int chunk, Vector3 pos, Quaternion rot, Vector3 scale)
    {
        var go = new GameObject("Col");
        go.transform.SetParent(colliderRoots[chunk], false);
        go.transform.SetPositionAndRotation(pos, rot);
        switch (p.shape)
        {
            case FrontierProp.Shape.Box:
                go.AddComponent<BoxCollider>().size = p.size;
                break;
            case FrontierProp.Shape.Cylinder:
                var cap = go.AddComponent<CapsuleCollider>();
                cap.radius = p.size.x * 0.5f;
                cap.height = p.size.y + p.size.x * 0.5f;
                break;
            default:
                go.transform.localScale = scale;
                foreach (var (mesh, local) in src.meshes)
                {
                    GameObject host = go;
                    if (local != Matrix4x4.identity)
                    {
                        host = new GameObject("Part");
                        host.transform.SetParent(go.transform, false);
                        host.transform.localPosition = local.GetColumn(3);
                        host.transform.localRotation = local.rotation;
                        host.transform.localScale = local.lossyScale;
                    }
                    host.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
                break;
        }
    }

    static void Flush(Transform parent)
    {
        var details = new Dictionary<int, List<Renderer>>();
        foreach (var kv in buckets)
        {
            Bucket b = kv.Value;
            var mesh = new Mesh { name = "Frontier", indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(b.v);
            mesh.SetNormals(b.n);
            if (b.c != null) mesh.SetColors(b.c);
            if (b.c == null || b.place != null) mesh.SetUVs(0, b.uv);
            if (b.place != null) mesh.SetUVs(1, b.place);
            mesh.SetTriangles(b.tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);

            var go = new GameObject((kv.Key.detail ? "Detail_" : "Chunk_") + kv.Key.chunk);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = kv.Key.mat;
            if (!kv.Key.detail) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (!details.TryGetValue(kv.Key.chunk, out List<Renderer> list)) details[kv.Key.chunk] = list = new List<Renderer>();
            list.Add(r);
        }
        // Süsler: parça ekranda küçülünce gizlenir. Ölçü ekrana göre olduğu için dürbünle bakınca geri gelir.
        foreach (var kv in details)
        {
            var go = new GameObject("DetailGroup_" + kv.Key);
            go.transform.SetParent(parent, false);
            foreach (Renderer r in kv.Value) r.transform.SetParent(go.transform, true);
            var lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.3f, kv.Value.ToArray()) });
            lod.RecalculateBounds();
        }
    }
    #endregion

    // =====================================================================
    #region Mesh kaynakları
    static Source ModelSource(string path)
    {
        if (sources.TryGetValue(path, out Source s)) return s;
        s = null;
        GameObject prefab = ModelLibrary.Load(path);
        if (prefab)
        {
            s = new Source { bounds = ModelLibrary.LocalBounds(prefab) };
            bool plant = path.StartsWith("Foliage/");
            Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = mf.sharedMesh;
                if (!mesh) continue;
                Matrix4x4 local = mf.transform == prefab.transform ? Matrix4x4.identity : toRoot * mf.transform.localToWorldMatrix;
                s.meshes.Add((mesh, local));
                if (!mesh.isReadable) continue;
                Material[] mats = mf.TryGetComponent(out MeshRenderer mr) ? mr.sharedMaterials : new Material[0];
                for (int i = 0; i < mesh.subMeshCount; i++)
                    AddPart(s, mesh, i, local, mats.Length > 0 ? mats[Mathf.Min(i, mats.Length - 1)] : null, plant);
            }
        }
        else Debug.LogWarning($"[Frontier] Model bulunamadı: {path}");
        sources[path] = s;
        return s;
    }

    static Source ShapeSource(FrontierProp.Shape shape)
    {
        string key = "#" + shape;
        if (sources.TryGetValue(key, out Source s)) return s;
        Mesh mesh;
        if (shape == FrontierProp.Shape.Prism) mesh = MeshUtil.Prism;
        else if (shape == FrontierProp.Shape.Cone) mesh = MeshUtil.Cone;
        else
        {
            GameObject tmp = GameObject.CreatePrimitive(shape == FrontierProp.Shape.Box ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
        }
        s = new Source { bounds = mesh.bounds };
        s.meshes.Add((mesh, Matrix4x4.identity));
        AddPart(s, mesh, 0, Matrix4x4.identity, null);
        sources[key] = s;
        return s;
    }

    static void AddPart(Source s, Mesh mesh, int sub, Matrix4x4 local, Material mat, bool plant = false)
    {
        if (plant) { AddPlantPart(s, mesh, sub, local, mat); return; }
        int[] tris = mesh.GetTriangles(sub);
        Vector3[] v = mesh.vertices, n = mesh.normals;
        Vector2[] uv = mesh.uv;
        var map = new Dictionary<int, int>();
        var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pu = new List<Vector2>();
        for (int i = 0; i < tris.Length; i++)
        {
            if (!map.TryGetValue(tris[i], out int k))
            {
                k = map[tris[i]] = pv.Count;
                pv.Add(local.MultiplyPoint3x4(v[tris[i]]));
                pn.Add(n.Length > 0 ? local.MultiplyVector(n[tris[i]]).normalized : Vector3.up);
                pu.Add(uv.Length > 0 ? uv[tris[i]] : Vector2.zero);
            }
            tris[i] = k;
        }
        if (local.determinant < 0f)
            for (int i = 0; i < tris.Length; i += 3) { int t = tris[i]; tris[i] = tris[i + 1]; tris[i + 1] = t; }
        string name = mat ? mat.name.Replace(" (Instance)", "") : "";
        s.parts.Add(new Part { v = pv.ToArray(), n = pn.ToArray(), uv = pu.ToArray(), tris = tris, material = mat ? mat : WorldKit.Mat(Color.gray), materialName = name });
    }

    /// <summary>
    /// Bitki parçası: dosyada köşeler yüz yüz ayrıdır, burada birleştirilir (üçte bir bellek);
    /// köşeli görünümü shader üçgenden hesaplar.
    /// </summary>
    static void AddPlantPart(Source s, Mesh mesh, int sub, Matrix4x4 local, Material mat)
    {
        int[] tris = mesh.GetTriangles(sub);
        Vector3[] v = mesh.vertices, n = mesh.normals;
        Color[] col = mesh.colors;
        Bounds b = mesh.bounds;
        var map = new Dictionary<(int, int, int, Color32), int>();
        var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pc = new List<Color32>();
        for (int i = 0; i < tris.Length; i++)
        {
            int k = tris[i];
            Vector3 p = local.MultiplyPoint3x4(v[k]);
            float up = Mathf.InverseLerp(b.min.y, b.max.y, v[k].y);
            Color32 c = col.Length > 0 ? (Color32)col[k] : (Color32)new Color(0.6f + 0.4f * up, 0.6f + 0.4f * up, 0.6f + 0.4f * up, up);
            Vector3 normal = n.Length > 0 ? local.MultiplyVector(n[k]).normalized : Vector3.up;
            var key = (Mathf.RoundToInt(p.x * 500f), Mathf.RoundToInt(p.y * 500f), Mathf.RoundToInt(p.z * 500f), c);
            if (map.TryGetValue(key, out int at)) pn[at] += normal;
            else { map[key] = at = pv.Count; pv.Add(p); pn.Add(normal); pc.Add(c); }
            tris[i] = at;
        }
        string name = mat ? mat.name.Replace(" (Instance)", "") : "";
        bool thin = name.StartsWith("blade") || name.StartsWith("fern") || name.StartsWith("bloom");     // ince yaprak: ışığı zemin gibi alsın
        for (int i = 0; i < pn.Count; i++)
        {
            Vector3 q = pn[i].sqrMagnitude > 1e-6f ? pn[i].normalized : Vector3.up;
            if (thin) { q.y = Mathf.Abs(q.y); q = (q * 0.5f + Vector3.up).normalized; }
            pn[i] = q;
        }
        s.parts.Add(new Part { v = pv.ToArray(), n = pn.ToArray(), c = pc.ToArray(), tris = tris, material = mat ? mat : WorldKit.Mat(Color.gray), materialName = name });
    }
    #endregion

    /// <summary>Yanan enkazdan yükselen, çok uzaktan görünen kara duman.</summary>
    static void SmokeColumn(Vector3 pos, Transform parent)
    {
        var go = new GameObject("SmokeColumn");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3f);
        main.startColor = new Color(0.13f, 0.12f, 0.12f, 0.6f);
        main.maxParticles = 120;
        var emission = ps.emission;
        emission.rateOverTime = 7f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f;
        shape.radius = 0.7f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.4f));
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
        color.color = grad;
        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.x = 0.22f;
        force.y = 0f;
        force.z = 0.08f;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = WeatherFX.GetMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.maxParticleSize = 3f;
        ps.Play();
    }
}
