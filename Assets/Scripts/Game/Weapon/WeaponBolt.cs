using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Görünür sürgü: tüfek modelindeki sürgü kolunu mesh'ten ayırır, atıştan sonra kolu kaldırır, sürgüyü geri
/// çeker, ileri sürer ve kilitler. Zamanlama sürgü sesindeki vuruşlara oturur (kayıtlar 0,57-0,60 sn).
/// </summary>
public class WeaponBolt : MonoBehaviour
{
    /// <summary>Tam bir sürgü çevriminin süresi (sn, ses hızı 1 iken).</summary>
    public const float CycleTime = 0.6f;

    // Ses kaydındaki vuruşlara göre evreler (sn)
    const float LiftEnd = 0.08f, BackEnd = 0.2f, ForwardStart = 0.3f, ForwardEnd = 0.42f, LockEnd = 0.5f;
    public const float LiftAngle = 55f;
    const float TravelLength = 0.095f, StraightTravel = 0.045f, BlowbackTravel = 0.045f, BlowbackTime = 0.11f;

    Transform bolt;            // döner ve kayar (ölçeksiz)
    Vector3 restPosition, slide;
    Quaternion restRotation;
    Vector3 axis;
    float time = -1f, rate = 1f;
    bool blowback;
    Action onOpen;

    public bool IsCycling => time >= 0f;
    /// <summary>Çevrimin neresinde (sn, ses hızıyla); el sürgüyü buna göre tutar.</summary>
    public float Clock => time;
    public float Travel => straight ? StraightTravel : TravelLength;
    /// <summary>Düz çekilen kurma kolu: kalkmaz, yalnızca geri kayar (Arsenal modelleri).</summary>
    public bool Straight => straight;
    bool straight;
    /// <summary>Kapalıyken kolun ucu (dünya konumu); el buraya gider.</summary>
    public Vector3 Knob { get; private set; }

    /// <summary>t anında kolun kalkma / sürgünün açılma oranı (0-1).</summary>
    public static float LiftAt(float t) => Ease(t / LiftEnd) * (1f - Ease((t - ForwardEnd) / (LockEnd - ForwardEnd)));
    public static float OpennessAt(float t) => Ease((t - LiftEnd) / (BackEnd - LiftEnd)) * (1f - Ease((t - ForwardStart) / (ForwardEnd - ForwardStart)));
    /// <summary>Sürgünün geri çekilme oranı (0-1); silahın eğilme hareketi için.</summary>
    public float Openness { get; private set; }
    /// <summary>Kolun kalkma oranı (0-1).</summary>
    public float Lift { get; private set; }

    /// <summary>Modelde sürgü kolu bulunamazsa null döner (animasyon olmaz, ses ve kovan aynen çalışır).</summary>
    public static WeaponBolt Create(Transform gun, WeaponAttachments.GunFrame frame)
    {
        if (!frame.measured) return null;
        foreach (MeshFilter mf in gun.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.name == "Attachment" || mf.name == "Suppressor" || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            if (!FindHandle(mf, frame, out List<List<int>> handle, out List<List<int>> rest, out float handleBack)) continue;
            var b = gun.gameObject.AddComponent<WeaponBolt>();
            b.Build(mf, frame, handle, rest, handleBack);
            return b;
        }
        return null;
    }

    /// <summary>Sürgüsü ayrı parça olan modeller için: parçanın kendisi yuvasında ileri geri kayar.</summary>
    public static WeaponBolt CreateStraight(Transform gun, ArsenalRig rig)
    {
        var b = gun.gameObject.AddComponent<WeaponBolt>();
        b.straight = true;
        b.bolt = rig.bolt;
        b.restPosition = rig.bolt.localPosition;
        b.restRotation = rig.bolt.localRotation;
        b.axis = Vector3.forward;
        b.slide = rig.bolt.parent.InverseTransformVector(rig.transform.TransformVector(Vector3.back));
        Bounds part = rig.PartBounds(rig.bolt);
        b.Knob = rig.transform.TransformPoint(new Vector3(part.max.x - 0.004f, part.center.y, part.center.z));
        return b;
    }

    /// <summary>Atıştan sonra: kol kalkar, sürgü geri-ileri gider, kilitlenir. opened: boş kovanın çıkacağı an.</summary>
    public void Cycle(float speed, Action opened)
    {
        time = 0f;
        rate = Mathf.Max(0.1f, speed);
        blowback = false;
        onOpen = opened;
    }

    /// <summary>Yarı otomatik: sürgü kendi kendine kısa bir an geri teper.</summary>
    public void Blowback()
    {
        time = 0f;
        rate = 1f;
        blowback = true;
        onOpen = null;
    }

    void Update()
    {
        if (time < 0f || GameTime.Paused) return;
        time += Mathf.Min(Time.unscaledDeltaTime, 0.05f) * rate * Sfx.TimePitch;   // sesle aynı hızda (ağır çekim dahil)
        Lift = 0f;
        if (blowback)
        {
            Openness = Mathf.Sin(Mathf.Clamp01(time / BlowbackTime) * Mathf.PI);
            Pose(0f, Openness * BlowbackTravel);
            if (time >= BlowbackTime) Finish();
            return;
        }

        Lift = straight ? 0f : LiftAt(time);
        Openness = OpennessAt(time);
        Pose(Lift * LiftAngle, Openness * Travel);
        if (onOpen != null && time >= BackEnd - 0.02f)
        {
            Action opened = onOpen;
            onOpen = null;
            opened();
        }
        if (time >= CycleTime) Finish();
    }

    void OnDisable()
    {
        if (bolt) Finish();
    }

    void Finish()
    {
        time = -1f;
        Openness = Lift = 0f;
        onOpen = null;
        Pose(0f, 0f);
    }

    void Pose(float angle, float back)
    {
        bolt.localPosition = restPosition + slide * back;
        bolt.localRotation = Quaternion.AngleAxis(angle, axis) * restRotation;
    }

    static float Ease(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    // =====================================================================
    #region Kurulum
    void Build(MeshFilter source, WeaponAttachments.GunFrame f, List<List<int>> handle, List<List<int>> rest, float handleBack)
    {
        // Tüfeğin ölçeği eksenlere göre farklı (1,4 / 2 / 1). Altında dönen parça yamulmasın diye araya
        // ölçeği sıfırlayan bir ara nesne girer.
        var holder = new GameObject("BoltHolder").transform;
        holder.SetParent(transform, false);
        Vector3 s = transform.lossyScale;
        holder.localScale = new Vector3(1f / Safe(s.x), 1f / Safe(s.y), 1f / Safe(s.z));

        bolt = new GameObject("Bolt") { layer = gameObject.layer }.transform;
        bolt.SetPositionAndRotation(f.tip - f.forward * handleBack, Quaternion.LookRotation(f.forward, f.up));
        bolt.SetParent(holder, true);
        bolt.localScale = Vector3.one;
        restPosition = bolt.localPosition;
        restRotation = bolt.localRotation;
        slide = holder.InverseTransformDirection(-f.forward);
        axis = holder.InverseTransformDirection(f.forward);

        // Kol: aynı köşeler, dünya ölçüsünde ve sürgü eksenine göre
        Mesh mesh = source.sharedMesh;
        Mesh arm = Instantiate(mesh);
        arm.name = "BoltHandle";
        Matrix4x4 toBolt = Matrix4x4.TRS(bolt.position, bolt.rotation, Vector3.one).inverse * source.transform.localToWorldMatrix;
        Matrix4x4 normalMatrix = toBolt.inverse.transpose;
        Vector3[] v = arm.vertices, n = arm.normals;
        for (int i = 0; i < v.Length; i++) v[i] = toBolt.MultiplyPoint3x4(v[i]);
        for (int i = 0; i < n.Length; i++) n[i] = normalMatrix.MultiplyVector(n[i]).normalized;
        arm.vertices = v;
        Vector3 far = Vector3.zero;
        foreach (List<int> part in handle) foreach (int i in part) if (v[i].x > far.x) far = v[i];
        Knob = bolt.TransformPoint(far + Vector3.left * 0.01f);
        if (n.Length == v.Length) arm.normals = n;
        for (int i = 0; i < handle.Count; i++) arm.SetTriangles(handle[i], i);
        arm.RecalculateBounds();
        bolt.gameObject.AddComponent<MeshFilter>().sharedMesh = arm;
        var renderer = bolt.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = source.GetComponent<Renderer>().sharedMaterials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Mesh body = Instantiate(mesh);
        body.name = mesh.name + " (sürgüsüz)";
        for (int i = 0; i < rest.Count; i++) body.SetTriangles(rest[i], i);
        source.sharedMesh = body;

        // Sürgü gövdesi: kapalıyken gövdenin içinde gizli, geri çekilince arkadan çıkan parlak çelik
        Cylinder(new Vector3(0f, 0f, 0.05f), 0.0115f, 0.13f, new Color(0.72f, 0.73f, 0.75f));
        Cylinder(new Vector3(0f, 0f, -0.01f), 0.0135f, 0.022f, new Color(0.12f, 0.12f, 0.13f));
    }

    static float Safe(float x) => Mathf.Abs(x) < 0.0001f ? 1f : x;

    void Cylinder(Vector3 center, float radius, float length, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "BoltBody";
        go.layer = gameObject.layer;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(bolt, false);
        go.transform.localPosition = center;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = WorldKit.Mat(color, 0.75f, 0.85f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>
    /// Sürgü kolu: tüfeğin arka yarısında, namlu hizasında, sağa doğru uzanan ince ve ayrık mesh parçaları.
    /// </summary>
    static bool FindHandle(MeshFilter mf, WeaponAttachments.GunFrame f, out List<List<int>> handle, out List<List<int>> rest, out float back)
    {
        handle = new List<List<int>>();     // alt mesh (malzeme) başına üçgenler
        rest = new List<List<int>>();
        back = 0f;
        Mesh mesh = mf.sharedMesh;
        if (mesh.vertexCount < 100) return false;
        Vector3[] verts = mesh.vertices;
        int[] tris = mesh.triangles;

        // Aynı konumdaki köşeleri birleştirip bağlı parçaları bul
        var parent = new int[verts.Length];
        var first = new Dictionary<Vector3, int>(verts.Length);
        for (int i = 0; i < verts.Length; i++)
        {
            if (!first.TryGetValue(verts[i], out int same)) first[verts[i]] = same = i;
            parent[i] = same;
        }
        int Find(int a)
        {
            while (parent[a] != a) a = parent[a] = parent[parent[a]];
            return a;
        }
        for (int i = 0; i < tris.Length; i += 3)
        {
            int root = Find(tris[i]);
            parent[Find(tris[i + 1])] = root;
            parent[Find(tris[i + 2])] = root;
        }

        var bounds = new Dictionary<int, Bounds>();
        Matrix4x4 m = mf.transform.localToWorldMatrix;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 d = m.MultiplyPoint3x4(verts[i]) - f.tip;
            var p = new Vector3(Vector3.Dot(d, f.right), Vector3.Dot(d, f.up), Vector3.Dot(d, f.forward));
            int root = Find(i);
            if (bounds.TryGetValue(root, out Bounds b)) { b.Encapsulate(p); bounds[root] = b; }
            else bounds[root] = new Bounds(p, Vector3.zero);
        }

        var parts = new HashSet<int>();
        foreach (KeyValuePair<int, Bounds> kv in bounds)
        {
            Bounds b = kv.Value;
            float along = -b.center.z / f.length;
            if (along < 0.5f || along > 0.85f || b.size.z > 0.03f) continue;
            if (b.max.x < 0.035f || b.max.x > 0.12f || b.max.y > 0.035f || b.min.y < -0.05f) continue;
            parts.Add(kv.Key);
            back = Mathf.Max(back, -b.center.z);
        }
        if (parts.Count == 0) return false;
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            var armTris = new List<int>();
            var restTris = new List<int>();
            foreach (int i in mesh.GetTriangles(s)) (parts.Contains(Find(i)) ? armTris : restTris).Add(i);
            handle.Add(armTris);
            rest.Add(restTris);
        }
        return true;
    }
    #endregion
}
