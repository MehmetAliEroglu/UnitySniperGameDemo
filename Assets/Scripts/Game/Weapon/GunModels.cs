using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hazır silah modelleri (Resources/Models/Guns, Quaternius CC0). Modelleri ortak bir düzene getirir:
/// dönen nesnenin kökü namlu ucundadır, +Z namlunun baktığı yön, +Y yukarı, boyu istenen metre.
/// </summary>
public static class GunModels
{
    public struct Fit { public float length; public Vector3 tip; }
    static readonly Dictionary<string, Fit> fits = new Dictionary<string, Fit>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => fits.Clear();

    /// <summary>Modeli kurar; bulunamazsa null (çağıran eski görünümü kullanır).</summary>
    public static Transform Create(string name, float length, int layer)
    {
        if (string.IsNullOrEmpty(name)) return null;
        GameObject prefab = ModelLibrary.Load("Guns/" + name);
        if (!prefab) return null;

        var pivot = new GameObject("GunModel").transform;
        GameObject go = Object.Instantiate(prefab, pivot);
        go.name = name;
        // Paketteki silahlar -X'e bakar: +Z'ye çevir
        Quaternion turn = Quaternion.Euler(0f, 90f, 0f);
        go.transform.localRotation = turn * prefab.transform.localRotation;
        go.transform.localPosition = Vector3.zero;

        if (!fits.TryGetValue(name, out Fit fit)) fits[name] = fit = Measure(pivot);
        float scale = length / Mathf.Max(0.0001f, fit.length);
        go.transform.localScale *= scale;
        go.transform.localPosition = -fit.tip * scale;

        foreach (Transform t in pivot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        foreach (Collider c in pivot.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        return pivot;
    }

    /// <summary>Namlu ucu ve boy (kök sıfırda ve ölçeksizken).</summary>
    public static Fit Measure(Transform pivot)
    {
        var points = new List<Vector3>();
        foreach (MeshFilter mf in pivot.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            foreach (Vector3 v in mf.sharedMesh.vertices) points.Add(m.MultiplyPoint3x4(v));
        }
        if (points.Count == 0) return new Fit { length = 1f };
        float min = float.MaxValue, max = float.MinValue;
        foreach (Vector3 p in points)
        {
            min = Mathf.Min(min, p.z);
            max = Mathf.Max(max, p.z);
        }
        // Namlu ağzının merkezi: en öndeki ince kesitin sınırlarının ortası
        float slice = (max - min) * 0.004f;
        var b = new Bounds();
        bool any = false;
        foreach (Vector3 p in points)
        {
            if (p.z < max - slice) continue;
            if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
            else b.Encapsulate(p);
        }
        return new Fit { length = max - min, tip = new Vector3(b.center.x, b.center.y, max) };
    }

    /// <summary>Modelin belirli bir aralıktaki en üst noktası (kök uzayında; dürbün rayı için).</summary>
    public static float TopAt(Transform pivot, float zMin, float zMax)
    {
        float top = 0f;
        foreach (MeshFilter mf in pivot.GetComponentsInChildren<MeshFilter>())
        {
            Matrix4x4 m = pivot.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Vector3 p = m.MultiplyPoint3x4(v);
                if (p.z >= zMin && p.z <= zMax) top = Mathf.Max(top, p.y);
            }
        }
        return top;
    }
}
