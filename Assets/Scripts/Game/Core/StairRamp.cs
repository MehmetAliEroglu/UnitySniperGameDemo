using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Merdivenlerin üzerine görünmez bir rampa collider'ı yerleştirir.
/// Oyunlarda standart yöntemdir: göz basamakları görür, fizik pürüzsüz bir rampada kayar →
/// basamaklara takılma, zıplama ve kamera titremesi olmaz.
///
/// Kullanım: Merdivenin kök objesine ekle. Basamaklar alt objelerde BoxCollider olmalı.
/// Rampa oyun başında otomatik hesaplanır (Scene görünümünde objeyi seçince yeşil kutu olarak görünür).
/// Rampa "Ignore Raycast" katmanındadır: mermiler ve nişan ışını basamaklara çarpar, rampaya değil.
/// </summary>
[DisallowMultipleComponent]
public class StairRamp : MonoBehaviour
{
    [Tooltip("Rampa yüzeyinin basamak burunlarından ne kadar yukarıda olacağı (metre).")]
    public float surfaceOffset = 0.02f;
    [Tooltip("Rampa kalınlığı (metre).")]
    public float thickness = 0.2f;
    [Tooltip("Rampayı yanlardan bu kadar daralt (kenarlardan düşmeyi doğal göstermek için).")]
    public float sidePadding = 0.05f;
    [Tooltip("Rampa hangi katmanda olsun. Varsayılan: Ignore Raycast (mermiler geçer, oyuncu üstünde yürür).")]
    public int rampLayer = 2;

    GameObject rampObject;

    struct RampPose
    {
        public Vector3 center;
        public Quaternion rotation;
        public Vector3 size;
    }

    void Awake()
    {
        if (!TryComputeRamp(out RampPose pose))
        {
            Debug.LogWarning($"[StairRamp] '{name}' altında en az 2 basamak (BoxCollider) bulunamadı, rampa oluşturulmadı.", this);
            return;
        }

        // Ölçekli parent altında dönen kutu yamulmasın diye rampa kök seviyede, dünya koordinatlarında oluşturulur.
        rampObject = new GameObject(name + "_Ramp");
        rampObject.layer = rampLayer;
        rampObject.transform.SetPositionAndRotation(pose.center, pose.rotation);
        BoxCollider box = rampObject.AddComponent<BoxCollider>();
        box.size = pose.size;
        if (gameObject.isStatic) rampObject.isStatic = true;
    }

    void OnDestroy()
    {
        if (rampObject) Destroy(rampObject);
    }

    bool TryComputeRamp(out RampPose pose)
    {
        pose = default;

        // Yatayda merdivenin kendi yönüne hizalı bir çalışma çerçevesi (sadece yaw).
        Quaternion frameRot = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Quaternion invFrame = Quaternion.Inverse(frameRot);
        Vector3 origin = transform.position;

        var steps = new List<(Vector3 min, Vector3 max)>();
        foreach (BoxCollider box in GetComponentsInChildren<BoxCollider>())
        {
            if (rampObject && box.gameObject == rampObject) continue;
            if (box.isTrigger) continue;

            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            Vector3 half = box.size * 0.5f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = box.center + new Vector3(
                    (i & 1) == 0 ? -half.x : half.x,
                    (i & 2) == 0 ? -half.y : half.y,
                    (i & 4) == 0 ? -half.z : half.z);
                Vector3 local = invFrame * (box.transform.TransformPoint(corner) - origin);
                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }
            steps.Add((min, max));
        }

        if (steps.Count < 2) return false;
        steps.Sort((a, b) => a.max.y.CompareTo(b.max.y));

        var low = steps[0];
        var high = steps[steps.Count - 1];
        if (high.max.y - low.max.y < 0.01f) return false;

        // Yukarı çıkış yönü: en alçak basamaktan en yüksek basamağa (yatay)
        Vector3 lowCenter = (low.min + low.max) * 0.5f;
        Vector3 highCenter = (high.min + high.max) * 0.5f;
        Vector3 dir = highCenter - lowCenter; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return false;
        dir.Normalize();
        Vector3 lateral = Vector3.Cross(Vector3.up, dir);

        // Basamak "burnu": basamağın yokuş yönündeki ön kenarı + üst yüzeyi
        float Front((Vector3 min, Vector3 max) s) => Mathf.Min(Proj(s, dir, true), Proj(s, dir, false));
        float lowFront = Front(low);
        float highFront = Front(high);
        if (highFront - lowFront < 0.01f) return false;

        float slope = (high.max.y - low.max.y) / (highFront - lowFront);
        float baseY = low.min.y;
        float startAlong = lowFront - (low.max.y - baseY) / slope;
        float endAlong = highFront;

        float latMin = float.PositiveInfinity, latMax = float.NegativeInfinity;
        foreach (var s in steps)
        {
            latMin = Mathf.Min(latMin, Mathf.Min(Proj(s, lateral, true), Proj(s, lateral, false)));
            latMax = Mathf.Max(latMax, Mathf.Max(Proj(s, lateral, true), Proj(s, lateral, false)));
        }
        latMin += sidePadding;
        latMax -= sidePadding;
        if (latMax <= latMin) return false;
        float latMid = (latMin + latMax) * 0.5f;

        Vector3 start = dir * startAlong + Vector3.up * baseY + lateral * latMid;
        // Rampa çizgisi tüm basamak burunlarından geçer; surfaceOffset ile hafifçe üstlerine çıkar.
        Vector3 end = dir * endAlong + Vector3.up * high.max.y + lateral * latMid;

        // Düzensiz merdivenlerde çizginin üstüne taşan burun varsa rampayı o kadar yükselt.
        float extraLift = 0f;
        foreach (var s in steps)
        {
            float lineY = low.max.y + (Front(s) - lowFront) * slope;
            extraLift = Mathf.Max(extraLift, s.max.y - lineY);
        }
        start.y += extraLift;
        end.y += extraLift;

        Vector3 along = end - start;
        float length = along.magnitude;
        Vector3 forward = along / length;
        Vector3 normal = Vector3.Cross(forward, lateral).normalized;
        if (normal.y < 0f) normal = -normal;

        Vector3 centerLocal = (start + end) * 0.5f + normal * (surfaceOffset - thickness * 0.5f);

        pose.center = origin + frameRot * centerLocal;
        pose.rotation = frameRot * Quaternion.LookRotation(forward, normal);
        pose.size = new Vector3(latMax - latMin, thickness, length);
        return true;
    }

    static float Proj((Vector3 min, Vector3 max) s, Vector3 axis, bool useMinCorner)
    {
        // Eksen yataydır; AABB'nin eksen üzerindeki uç değerini bul.
        float x = (axis.x >= 0f) == useMinCorner ? s.min.x : s.max.x;
        float z = (axis.z >= 0f) == useMinCorner ? s.min.z : s.max.z;
        return x * axis.x + z * axis.z;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!TryComputeRamp(out RampPose pose)) return;
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.6f);
        Gizmos.matrix = Matrix4x4.TRS(pose.center, pose.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, pose.size);
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.15f);
        Gizmos.DrawCube(Vector3.zero, pose.size);
    }
#endif
}
