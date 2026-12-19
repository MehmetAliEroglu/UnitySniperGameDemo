using UnityEngine;

/// <summary>
/// Kaçış noktası işareti: yeşil sinyal dumanı sütunu ve ışık. Bağlı görev kilitliyken sönük,
/// açılınca parlak ve nabız gibi atar; uzaktan bile görülür.
/// </summary>
public class ExtractionBeacon : MonoBehaviour
{
    public ReachZoneObjective objective;

    Renderer[] renderers;
    Light glow;
    Transform smoke;

    void Start()
    {
        var kit = WorldKit.Mat(new Color(0.2f, 1f, 0.35f), 0.2f, 0f, new Color(0.3f, 1.6f, 0.5f));

        // ince uzun ışık sütunu
        var column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(column.GetComponent<Collider>());
        column.transform.SetParent(transform, false);
        column.transform.localPosition = Vector3.up * 20f;
        column.transform.localScale = new Vector3(0.25f, 20f, 0.25f);
        column.GetComponent<Renderer>().sharedMaterial = kit;

        // yerdeki halka
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = Vector3.up * 0.03f;
        float r = objective ? objective.radius * 2f : 6f;
        ring.transform.localScale = new Vector3(r, 0.02f, r);
        ring.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(0.1f, 0.5f, 0.2f), 0.2f, 0f, new Color(0.1f, 0.6f, 0.2f));

        // duman topakları
        smoke = new GameObject("Smoke").transform;
        smoke.SetParent(transform, false);
        for (int i = 0; i < 6; i++)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(puff.GetComponent<Collider>());
            puff.transform.SetParent(smoke, false);
            puff.transform.localPosition = new Vector3(Mathf.Sin(i * 1.7f) * 0.6f, 1f + i * 1.4f, Mathf.Cos(i * 2.3f) * 0.6f);
            puff.transform.localScale = Vector3.one * (1.2f + i * 0.35f);
            puff.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(0.45f, 0.85f, 0.5f), 0f, 0f, new Color(0.1f, 0.35f, 0.12f));
        }

        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = Vector3.up * 3f;
        glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(0.3f, 1f, 0.45f);
        glow.range = 25f;

        renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        bool locked = objective && objective.IsLocked;
        bool done = objective && objective.State != Objective.Status.Active;
        bool visible = !locked && !done;

        foreach (Renderer r in renderers) if (r.enabled != visible) r.enabled = visible;
        glow.enabled = visible;
        if (!visible) return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
        glow.intensity = 2f + pulse * 3f;
        smoke.localRotation = Quaternion.Euler(0f, Time.time * 20f, 0f);
    }
}
