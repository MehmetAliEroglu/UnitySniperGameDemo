using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Projedeki tek tüfek modelini (M40) silah tarzına göre görsel olarak dönüştürür:
/// şarjör, alev gizleyici, namlu uzatması, namlu freni, iki ayak, arbalet yayı ve kirişi.
/// Yerleşim modelin kendisinden ölçülür (namlu ekseni, namlu ucu, gövdenin alt yüzeyi);
/// böylece silahın sahnedeki duruşundan ve kamera açısından bağımsızdır.
/// </summary>
public static class WeaponAttachments
{
    static readonly Color Metal = new Color(0.12f, 0.12f, 0.13f);
    static readonly Color Composite = new Color(0.2f, 0.2f, 0.22f);

    /// <summary>Tüfeğin ölçülmüş namlu çerçevesi (dünya uzayında, ölçüm anındaki poz).</summary>
    public struct GunFrame
    {
        public Vector3 tip;        // namlu ucunun merkezi
        public Vector3 forward, up, right;
        public float barrelRadius;
        public float length;       // tüfeğin namlu ekseni boyunca boyu
        public bool measured;
        internal List<Vector3> points;

        /// <summary>Namlu ucundan 'fraction' (0 = uç, 1 = dipçik) kadar gerideki kesitte gövdenin alt orta noktası.</summary>
        public Vector3 BottomAt(float fraction)
        {
            float tipProj = Vector3.Dot(tip, forward);
            float proj = tipProj - fraction * length;
            Vector3 fallback = tip - forward * (fraction * length) - up * barrelRadius;
            if (points == null || points.Count == 0) return fallback;

            float minUp = float.MaxValue, sumRight = 0f;
            int n = 0;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 p = points[i];
                if (Mathf.Abs(Vector3.Dot(p, forward) - proj) > 0.03f) continue;
                minUp = Mathf.Min(minUp, Vector3.Dot(p, up));
                sumRight += Vector3.Dot(p, right);
                n++;
            }
            if (n == 0) return fallback;
            return forward * proj + up * minUp + right * (sumRight / n);
        }
    }

    /// <summary>Ölçüm yapılamadığında (model okunamıyor) verilen noktayı/yönleri kullanan çerçeve.</summary>
    public static GunFrame Fallback(Vector3 muzzle, Vector3 forward, Vector3 up)
    {
        Vector3 f = forward.normalized;
        Vector3 u = Vector3.ProjectOnPlane(up, f).normalized;
        return new GunFrame { tip = muzzle, forward = f, up = u, right = Vector3.Cross(u, f), barrelRadius = 0.012f, length = 1.1f };
    }

    /// <summary>
    /// Tüfeğin mesh'lerinden namlu eksenini ve ucunu ölçer. forwardHint: namlunun kabaca baktığı yön
    /// (eksenin hangi ucunun namlu olduğunu seçmek için), upHint: kabaca yukarı.
    /// </summary>
    public static bool Measure(Transform gun, Vector3 forwardHint, Vector3 upHint, out GunFrame frame)
    {
        frame = default;
        var points = new List<Vector3>(8192);
        var axes = new List<Vector3> { gun.right, gun.up, gun.forward };
        foreach (MeshFilter mf in gun.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.name == "Attachment" || mf.name == "Suppressor") continue;
            Mesh mesh = mf.sharedMesh;
            if (!mesh || !mesh.isReadable) continue;
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            Vector3[] verts = mesh.vertices;
            int step = Mathf.Max(1, verts.Length / 20000);
            for (int i = 0; i < verts.Length; i += step) points.Add(m.MultiplyPoint3x4(verts[i]));
            axes.Add(mf.transform.right);
            axes.Add(mf.transform.up);
            axes.Add(mf.transform.forward);
        }
        if (points.Count < 50) return false;

        // Namlu ekseni: modelin en uzun olduğu yerel eksen (modeller eksene hizalıdır)
        Vector3 axis = Vector3.forward;
        float bestExtent = -1f;
        foreach (Vector3 a in axes)
        {
            Vector3 d = a.normalized;
            float min = float.MaxValue, max = float.MinValue;
            foreach (Vector3 p in points)
            {
                float t = Vector3.Dot(p, d);
                if (t < min) min = t;
                if (t > max) max = t;
            }
            if (max - min > bestExtent) { bestExtent = max - min; axis = d; }
        }
        if (Vector3.Dot(axis, forwardHint) < 0f) axis = -axis;

        Vector3 up = Vector3.ProjectOnPlane(upHint, axis);
        if (up.sqrMagnitude < 1e-6f) up = Vector3.ProjectOnPlane(Vector3.up, axis);
        up.Normalize();
        Vector3 right = Vector3.Cross(up, axis).normalized;

        // Namlu ucu: eksen boyunca en öndeki ince kesitin merkezi ve yarıçapı
        float tipProj = float.MinValue;
        foreach (Vector3 p in points) tipProj = Mathf.Max(tipProj, Vector3.Dot(p, axis));
        float sliceDepth = Mathf.Clamp(bestExtent * 0.03f, 0.015f, 0.04f);
        float sumU = 0f, sumR = 0f;
        int n = 0;
        foreach (Vector3 p in points)
        {
            if (Vector3.Dot(p, axis) < tipProj - sliceDepth) continue;
            sumU += Vector3.Dot(p, up);
            sumR += Vector3.Dot(p, right);
            n++;
        }
        float cu = sumU / n, cr = sumR / n;
        float radius = 0f;
        foreach (Vector3 p in points)
        {
            if (Vector3.Dot(p, axis) < tipProj - sliceDepth) continue;
            float du = Vector3.Dot(p, up) - cu, dr = Vector3.Dot(p, right) - cr;
            radius = Mathf.Max(radius, Mathf.Sqrt(du * du + dr * dr));
        }

        frame = new GunFrame
        {
            tip = axis * tipProj + up * cu + right * cr,
            forward = axis,
            up = up,
            right = right,
            barrelRadius = Mathf.Clamp(radius, 0.006f, 0.04f),
            length = bestExtent,
            measured = true,
            points = points
        };
        return true;
    }

    /// <summary>
    /// Ekleri kurar. Namlu ucunun (merminin çıkış noktası) namlu yönünde ne kadar ileri taşınması
    /// gerektiğini (metre) döndürür.
    /// </summary>
    public static float Build(Transform gun, GunFrame f, ArmoryItem weapon, bool ownModel = false)
    {
        if (weapon == null || ownModel) return 0f;   // hazır modelin şarjörü, freni ve ayakları kendinde
        Vector3 fw = f.forward, up = f.up, right = f.right;
        float r = f.barrelRadius;

        switch (weapon.style)
        {
            case WeaponStyle.SemiAuto:
            {
                Vector3 magTop = f.BottomAt(0.56f);
                Box(gun, magTop - up * 0.065f + fw * 0.01f, fw, up, new Vector3(0.045f, 0.14f, 0.085f), Metal, 10f);   // kutu şarjör
                float hider = Mathf.Max(r * 1.5f, 0.014f);
                Cylinder(gun, f.tip + fw * 0.03f, fw, hider, 0.06f, Metal);                                           // alev gizleyici
                foreach (float side in new[] { -1f, 1f })                                                             // gizleyici yarıkları
                    Box(gun, f.tip + fw * 0.035f + right * side * hider, fw, up, new Vector3(0.003f, 0.008f, 0.035f), Color.black);
                return 0.06f;
            }

            case WeaponStyle.HeavyPenetrator:
            {
                bool heavy = weapon.penetration >= 1f;
                float extension = heavy ? 0.26f : 0.14f;
                float sleeve = Mathf.Max(r * (heavy ? 2.2f : 1.4f), heavy ? 0.022f : 0.013f);
                Cylinder(gun, f.tip + fw * (extension * 0.5f - 0.015f), fw, sleeve, extension + 0.03f, Metal);        // namlu uzatması / kılıf
                Vector3 brake = f.tip + fw * extension;
                Vector3 brakeSize = heavy ? new Vector3(0.06f, 0.045f, 0.1f) : new Vector3(0.04f, 0.03f, 0.065f);
                Box(gun, brake, fw, up, brakeSize, Metal);                                                            // namlu freni
                foreach (float side in new[] { -1f, 1f })                                                             // fren delikleri
                    Box(gun, brake + right * side * (brakeSize.x * 0.5f + 0.001f), fw, up,
                        new Vector3(0.004f, brakeSize.y * 0.6f, brakeSize.z * 0.6f), new Color(0.03f, 0.03f, 0.03f));

                // Katlanmış iki ayak: ön gövdenin altında, ileri doğru yatırılmış
                Vector3 hinge = f.BottomAt(0.36f);
                Box(gun, hinge - up * 0.008f, fw, up, new Vector3(0.05f, 0.016f, 0.03f), Metal);                      // ayak bağlantısı
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 start = hinge - up * 0.018f + right * side * 0.016f;
                    Vector3 end = start + fw * 0.2f + right * side * 0.006f;
                    Line(gun, start, end, Metal, 0.006f);
                }
                if (heavy)
                {
                    Vector3 magTop = f.BottomAt(0.56f);
                    Box(gun, magTop - up * 0.05f, fw, up, new Vector3(0.06f, 0.11f, 0.11f), Metal, 4f);                 // iri şarjör
                }
                return extension + brakeSize.z * 0.5f;
            }

            case WeaponStyle.Crossbow:
            {
                Vector3 baseP = f.tip - fw * 0.05f;
                Box(gun, baseP, fw, up, new Vector3(0.05f, 0.04f, 0.07f), Composite);                                // yay gövdesi
                var tips = new Vector3[2];
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    // Yay kolu: yana ve hafif geriye açılır
                    Vector3 dir = (right * side * 0.96f - fw * 0.28f).normalized;
                    Box(gun, baseP + dir * 0.13f, dir, up, new Vector3(0.014f, 0.035f, 0.26f), Composite);
                    tips[k] = baseP + dir * 0.26f;
                }
                // Gerilmiş kiriş: kol uçlarından namlunun üstündeki ok yatağına
                Vector3 nock = f.tip - fw * 0.3f + up * r;
                Line(gun, tips[0], nock, new Color(0.8f, 0.8f, 0.75f), 0.002f);
                Line(gun, tips[1], nock, new Color(0.8f, 0.8f, 0.75f), 0.002f);
                return 0.02f;
            }

            default:
                return 0f;
        }
    }

    static GameObject Box(Transform parent, Vector3 center, Vector3 forward, Vector3 up, Vector3 size, Color color, float tiltDeg = 0f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Attachment";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(forward, up) * Quaternion.Euler(tiltDeg, 0f, 0f));
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(color, 0.35f, 0.5f);
        Finish(go, parent);
        return go;
    }

    static GameObject Cylinder(Transform parent, Vector3 center, Vector3 axis, float radius, float length, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Attachment";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(axis.normalized) * Quaternion.Euler(90f, 0f, 0f));
        go.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        go.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(color, 0.35f, 0.55f);
        Finish(go, parent);
        return go;
    }

    /// <summary>
    /// Parçayı silaha bağlar ve silahla aynı katmana koyar. Tüfek ayrı bir "silah kamerası" ile
    /// (farklı görüş açısıyla) çizilir; parça başka katmanda kalırsa ana kamera çizer ve ekranda
    /// namlunun önünde havada duruyormuş gibi kayar.
    /// </summary>
    public static void Finish(GameObject go, Transform gun)
    {
        go.layer = gun.gameObject.layer;
        if (go.TryGetComponent(out Renderer r))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        go.transform.SetParent(gun, true);
    }

    static void Line(Transform parent, Vector3 a, Vector3 b, Color color, float radius)
    {
        Vector3 d = b - a;
        Cylinder(parent, (a + b) * 0.5f, d, radius, d.magnitude, color);
    }
}
