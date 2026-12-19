using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ölen düşmanın cesedi. Devriyeler cesedi görürse alarm geri sayımı başlar.
/// Ragdoll varsa kalça parçasını takip eder (vücut düştüğü yerde aranır).
/// </summary>
public class Corpse : MonoBehaviour
{
    public static readonly List<Corpse> All = new List<Corpse>();

    /// <summary>Bir asker bu cesedi gördü mü (aynı ceset için tekrar tekrar alarm sayılmasın).</summary>
    public bool Discovered { get; private set; }
    Transform tracked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    /// <summary>Cesedin görünen noktası (yerde yatan gövde).</summary>
    public Vector3 Position => (tracked ? tracked.position : transform.position) + Vector3.up * 0.3f;

    void Awake()
    {
        // Ragdoll'un ilk fizik parçası (kalça) cesedin gerçek konumudur
        foreach (Rigidbody rb in GetComponentsInChildren<Rigidbody>())
        {
            if (rb.gameObject == gameObject) continue;
            tracked = rb.transform;
            break;
        }
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void MarkDiscovered() => Discovered = true;
}
