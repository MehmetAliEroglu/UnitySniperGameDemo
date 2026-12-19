using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hazır 3D modelleri (Assets/Resources/Models altındaki CC0 Kenney / Quaternius paketleri) yükler,
/// gerçek dünya ölçüsüne getirir, zemine oturtur ve çarpışma kutusu ekler.
/// Model bulunamazsa null döner; çağıran taraf kendi primitif versiyonunu kullanır (oyun hiç bozulmaz).
/// </summary>
public static class ModelLibrary
{
    public enum Fit { Height, Length, Width, Largest }

    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

    /// <summary>Modeli Resources'tan yükler (önbellekli). Yol örneği: "Nature/tree_pineTallA".</summary>
    public static GameObject Load(string path)
    {
        if (cache.TryGetValue(path, out GameObject prefab)) return prefab;
        prefab = Resources.Load<GameObject>("Models/" + path);
        cache[path] = prefab;
        return prefab;
    }

    public static bool Has(string path) => Load(path) != null;

    /// <summary>
    /// Modeli yerleştirir. size: hedef ölçü (metre), fit: hangi eksene göre ölçeklenecek.
    /// Model tabanı 'position.y' yüksekliğine oturur. collider: çarpışma kutusu eklensin mi.
    /// </summary>
    public static GameObject Spawn(string path, Vector3 position, float yaw, float size, Fit fit, Transform parent,
                                   bool collider = true, float colliderShrink = 1f)
    {
        GameObject prefab = Load(path);
        if (!prefab) return null;

        GameObject go = Object.Instantiate(prefab, parent);
        go.name = prefab.name;
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one;

        // Yerel (döndürülmemiş) sınırları ölç
        Bounds local = LocalBounds(go);
        if (local.size.sqrMagnitude < 1e-6f) return go;

        float current = fit switch
        {
            Fit.Height => local.size.y,
            Fit.Length => local.size.z,
            Fit.Width => local.size.x,
            _ => Mathf.Max(local.size.x, Mathf.Max(local.size.y, local.size.z))
        };
        float scale = size / Mathf.Max(0.0001f, current);
        go.transform.localScale = Vector3.one * scale;

        // Tabanı zemine oturt
        go.transform.position += Vector3.up * (position.y - (go.transform.position.y + local.min.y * scale));

        if (collider) AddShapeColliders(go, local, colliderShrink);
        return go;
    }

    /// <summary>
    /// Modelin gerçek şeklini izleyen collider'lar ekler (mermiler boşluklardan geçer, ağaç dalı/su kulesi
    /// bacakları arası gibi boş alanlar isabet almaz). Mesh yoksa kutuya geri döner.
    /// </summary>
    public static void AddShapeColliders(GameObject go, Bounds localBounds, float boxShrink = 1f)
    {
        bool any = false;
        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            any = true;
        }
        if (any) return;

        var box = go.AddComponent<BoxCollider>();
        box.center = localBounds.center;
        box.size = new Vector3(localBounds.size.x * boxShrink, localBounds.size.y, localBounds.size.z * boxShrink);
    }

    /// <summary>Kök objenin yerel uzayında tüm renderer'ları kapsayan sınırlar.</summary>
    public static Bounds LocalBounds(GameObject go)
    {
        Transform root = go.transform;
        Matrix4x4 toLocal = root.worldToLocalMatrix;
        bool any = false;
        Bounds b = new Bounds();

        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            Encapsulate(ref b, ref any, mf.sharedMesh.bounds, toLocal * mf.transform.localToWorldMatrix);
        }
        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.sharedMesh) continue;
            Encapsulate(ref b, ref any, smr.sharedMesh.bounds, toLocal * smr.transform.localToWorldMatrix);
        }
        return b;
    }

    static void Encapsulate(ref Bounds b, ref bool any, Bounds meshBounds, Matrix4x4 m)
    {
        Vector3 c = meshBounds.center, e = meshBounds.extents;
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = m.MultiplyPoint3x4(c + new Vector3(
                (i & 1) == 0 ? -e.x : e.x,
                (i & 2) == 0 ? -e.y : e.y,
                (i & 4) == 0 ? -e.z : e.z));
            if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
            else b.Encapsulate(p);
        }
    }

    /// <summary>Renderer'lardaki belirli adlı materyallerin rengini değiştirir (paylaşılan materyale dokunmadan).</summary>
    public static void Tint(GameObject go, Color color, params string[] materialNameContains)
    {
        var block = new MaterialPropertyBlock();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                foreach (string key in materialNameContains)
                {
                    if (!mats[i].name.Contains(key)) continue;
                    r.GetPropertyBlock(block, i);
                    block.SetColor("_BaseColor", color);
                    block.SetColor("_Color", color);
                    r.SetPropertyBlock(block, i);
                    break;
                }
            }
        }
    }
}
