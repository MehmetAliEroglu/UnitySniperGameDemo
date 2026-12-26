using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tüfekten fırlayan boş kovan: döne döne düşer, seker, yere yatar ve bir süre orada kalır.
/// Bilerek Collider/Rigidbody kullanmaz (hareketi Bullet gibi kendi ışınıyla hesaplar):
/// böylece yerdeki kovanlar mermiyi, düşman görüşünü ya da oyuncunun yürüyüşünü etkilemez.
/// </summary>
public class ShellCasing : MonoBehaviour
{
    /// <summary>Aynı anda yerde durabilecek kovan sayısı (fazlası en eskiden silinir).</summary>
    public static int MaxCasings = 30;
    /// <summary>Kovanın sahnede kalma süresi (saniye).</summary>
    public static float LifeTime = 40f;

    const float Bounce = 0.35f;        // sekmede kalan dikey hız oranı
    const float Friction = 0.6f;       // sekmede kalan yatay hız oranı
    const float RestSpeed = 0.35f;     // bundan yavaş sekiyorsa yere yatar
    const int IgnoreRaycastLayerMask = 1 << 2;

    static readonly List<ShellCasing> active = new List<ShellCasing>();
    static readonly RaycastHit[] hits = new RaycastHit[16];

    Vector3 velocity, spinAxis;
    float spinSpeed, radius, age;
    int bounces;
    bool resting;
    Quaternion restRotation;
    Collider[] ignored;

    /// <summary>Kovan fırlatır. ammo: kalibre ("rifle_308"). Modeli yoksa hiçbir şey yapmaz.</summary>
    public static void Eject(string ammo, Vector3 position, Quaternion rotation, Vector3 velocity, float scale, Collider[] ignore)
    {
        GameObject model = ModelLibrary.Load("Ammo/" + ammo + "_casing");
        if (!model) return;

        active.RemoveAll(c => !c);   // sahne değişince silinenler
        while (active.Count >= Mathf.Max(1, MaxCasings))
        {
            Destroy(active[0].gameObject);
            active.RemoveAt(0);
        }

        GameObject go = Instantiate(model, position, rotation);
        go.name = "ShellCasing";
        go.transform.localScale = Vector3.one * scale;
        if (go.TryGetComponent(out LODGroup lod)) lod.ForceLOD(1);   // orta ayrıntı; küçük diye gizlenmesin

        var casing = go.AddComponent<ShellCasing>();
        casing.velocity = velocity;
        casing.ignored = ignore;
        Vector3 size = ModelLibrary.LocalBounds(go).size * scale;
        casing.radius = Mathf.Min(size.x, size.y) * 0.5f;
        // Uç kısmı arkaya savrulsun: ağırlıkla dikey eksende, biraz rastgele
        casing.spinAxis = (Vector3.up + Random.insideUnitSphere * 0.5f).normalized;
        casing.spinSpeed = Random.Range(700f, 1200f);
        active.Add(casing);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        age += dt;
        if (age >= LifeTime) { Destroy(gameObject); return; }

        if (resting)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, restRotation, 1f - Mathf.Exp(-18f * dt));
            return;
        }

        velocity += Physics.gravity * dt;
        Vector3 step = velocity * dt;
        float distance = step.magnitude;
        if (distance <= 0f) return;
        Vector3 dir = step / distance;

        if (Cast(transform.position, dir, distance + radius, ignored, out RaycastHit hit)) Land(hit);
        else
        {
            transform.position += step;
            transform.rotation = Quaternion.AngleAxis(spinSpeed * dt, spinAxis) * transform.rotation;
        }
    }

    void Land(RaycastHit hit)
    {
        Vector3 n = hit.normal;
        float into = -Vector3.Dot(velocity, n);
        if (into < 0f) into = 0f;
        Vector3 along = velocity + n * into;
        transform.position = hit.point + n * radius;

        if (bounces < 3 && into > 0.4f)
            Sfx.Play3D(Sfx.CasingDrop, hit.point, Mathf.Clamp01(into / 5f) * 0.55f, 1.5f, 25f);
        bounces++;

        float up = into * Bounce;
        if (n.y > 0.6f && (up < RestSpeed || bounces > 8))
        {
            // Yere yat: uzun ekseni zemine paralel olsun
            resting = true;
            Vector3 flat = Vector3.ProjectOnPlane(transform.forward, n);
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.ProjectOnPlane(transform.up, n);
            restRotation = Quaternion.LookRotation(flat, n);
            return;
        }

        velocity = along * Friction + n * up;
        spinSpeed *= Random.Range(0.5f, 0.8f);
        spinAxis = (spinAxis + Random.insideUnitSphere).normalized;
        if (spinAxis == Vector3.zero) spinAxis = Vector3.up;
    }

    /// <summary>Tetikleyicileri ve verilen collider'ları atlayan en yakın çarpma.</summary>
    public static bool Cast(Vector3 origin, Vector3 dir, float distance, Collider[] ignore, out RaycastHit best)
    {
        best = default;
        int count = Physics.RaycastNonAlloc(origin, dir, hits, distance, ~IgnoreRaycastLayerMask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (ignore != null && System.Array.IndexOf(ignore, hits[i].collider) >= 0) continue;
            if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = hits[i]; }
        }
        return bestDist < float.MaxValue;
    }
}
