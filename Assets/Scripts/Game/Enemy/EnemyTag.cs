using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dürbünle işaretlenmiş düşman. HUD, işaretlileri duvar arkasında bile ▼ ve mesafeyle gösterir;
/// mini haritada kırmızı elmas belirir. Düşman ölünce (EnemyHealth bileşenleri kapatınca) işaret kalkar.
/// </summary>
public class EnemyTag : MonoBehaviour
{
    /// <summary>Sadece harita kameralarının gördüğü katman (oyuncu kamerası bu katmanı çizmez).</summary>
    public const int MinimapLayer = 31;

    public static readonly List<EnemyTag> All = new List<EnemyTag>();

    public EnemyHealth Health { get; private set; }
    Transform head;
    GameObject icon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public static bool IsTagged(EnemyHealth enemy) => enemy && enemy.TryGetComponent(out EnemyTag t) && t.enabled;

    /// <summary>Düşmanı işaretler (zaten işaretliyse false).</summary>
    public static bool Tag(EnemyHealth enemy)
    {
        if (!enemy || enemy.IsDead || IsTagged(enemy)) return false;
        var tag = enemy.gameObject.AddComponent<EnemyTag>();
        tag.Health = enemy;
        return true;
    }

    /// <summary>Göstergenin bağlanacağı nokta (kafa ya da gövde üstü).</summary>
    public Vector3 MarkerPosition => head ? head.position : transform.position + Vector3.up * 1.8f;

    void Awake()
    {
        if (!Health) Health = GetComponent<EnemyHealth>();
        if (TryGetComponent(out SoldierBrain brain)) head = brain.Head;
    }

    void OnEnable()
    {
        All.Add(this);
        CreateIcon();
    }

    void OnDisable()
    {
        All.Remove(this);
        if (icon) Destroy(icon);
    }

    void CreateIcon()
    {
        icon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        icon.name = "MinimapTag";
        Destroy(icon.GetComponent<Collider>());
        icon.layer = MinimapLayer;
        icon.transform.SetParent(transform, false);
        icon.transform.localPosition = Vector3.up * 6f;
        icon.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        Vector3 s = transform.lossyScale;
        icon.transform.localScale = new Vector3(3f / Mathf.Max(0.01f, s.x), 0.2f / Mathf.Max(0.01f, s.y), 3f / Mathf.Max(0.01f, s.z));
        icon.GetComponent<Renderer>().sharedMaterial = WorldKit.Mat(new Color(1f, 0.25f, 0.2f), 0f, 0f, new Color(3f, 0.6f, 0.4f));
    }

    void Update()
    {
        if (Health && Health.IsDead) enabled = false;
    }

    /// <summary>İşaret katmanını oyuncu kamerasından (ve ona bağlı kameralardan) gizler.</summary>
    public static void HideLayerFrom(Camera cam)
    {
        if (!cam) return;
        foreach (Camera c in cam.GetComponentsInChildren<Camera>(true))
            c.cullingMask &= ~(1 << MinimapLayer);
    }
}
