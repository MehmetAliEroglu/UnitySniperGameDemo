using System;
using UnityEngine;

/// <summary>
/// Tüm görev türlerinin temeli. Bir görev = MissionManager objesine (veya altındaki bir objeye)
/// eklenen bir bileşen. Inspector'daki sıraları, ekrandaki listede görünme sırasıdır.
///
/// İki çeşit görev vardır:
/// - Hedef (goal): tamamlanması gerekir (örn. düşmanları öldür, bölgeye ulaş).
/// - Kısıt (constraint): bozulmaması gerekir (örn. süre sınırı, alarm çalmasın). Görev başarıyla
///   biterken hâlâ bozulmamışsa tamamlanmış sayılır.
/// "Optional" işaretli görevler bonustur: görevi kaybettirmez, her biri +1 yıldız kazandırır.
/// </summary>
public abstract class Objective : MonoBehaviour
{
    public enum Status { Active, Completed, Failed }

    [Tooltip("Ekranda görünen açıklama. Boş bırakılırsa otomatik açıklama kullanılır.")]
    public string description;
    [Tooltip("Bonus görev: başarısız olsa da görev kaybedilmez, tamamlanırsa +1 yıldız.")]
    public bool optional;

    public Status State { get; private set; } = Status.Active;
    public string Description => string.IsNullOrEmpty(description) ? DefaultDescription : description;

    /// <summary>Durum veya ilerleme değişince tetiklenir.</summary>
    public event Action<Objective> Changed;

    protected MissionManager Mission { get; private set; }

    /// <summary>Otomatik açıklama.</summary>
    public abstract string DefaultDescription { get; }
    /// <summary>İlerleme metni, örn. "2/5" veya "1:30". Boş olabilir.</summary>
    public virtual string Progress => "";
    /// <summary>Kısıt mı (bozulmaması gereken) yoksa hedef mi (tamamlanması gereken)?</summary>
    public virtual bool IsConstraint => false;
    /// <summary>Henüz kilitli mi (örn. kaçış noktası, diğer hedefler bitmeden açılmaz).</summary>
    public virtual bool IsLocked => false;

    /// <summary>Görev başlarken MissionManager çağırır.</summary>
    public virtual void Begin(MissionManager mission) => Mission = mission;
    /// <summary>Görev sürerken her kare çağrılır.</summary>
    public virtual void Tick(float deltaTime) { }

    /// <summary>Görev biterken çağrılır. Kısıtlar burada tamamlanır.</summary>
    public virtual void OnMissionEnding(bool success)
    {
        if (State != Status.Active) return;
        if (IsConstraint && success) Complete();
    }

    /// <summary>Bu atış bu görevi tamamlayan son vuruş olur mu? (son öldürmede mermi kamerası için)</summary>
    public virtual bool IsFinalKillFor(EnemyHealth enemy, float damage) => false;

    protected void Complete()
    {
        if (State != Status.Active) return;
        State = Status.Completed;
        Changed?.Invoke(this);
    }

    protected void Fail()
    {
        if (State != Status.Active) return;
        State = Status.Failed;
        Changed?.Invoke(this);
    }

    protected void NotifyProgress() => Changed?.Invoke(this);

    protected static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return $"{m}:{s:00}";
    }
}
