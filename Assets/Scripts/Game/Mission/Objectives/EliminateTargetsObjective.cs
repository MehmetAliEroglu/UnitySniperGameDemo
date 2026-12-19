using System.Collections.Generic;
using UnityEngine;

/// <summary>Belirli hedef(ler)i öldür (örn. komutan / VIP).</summary>
public class EliminateTargetsObjective : KillObjectiveBase
{
    [Tooltip("Öldürülmesi gereken düşmanlar.")]
    public EnemyHealth[] targets;

    public override string DefaultDescription =>
        targets != null && targets.Length > 1 ? "Hedefleri etkisiz hale getir" : "Hedefi etkisiz hale getir";

    protected override IEnumerable<EnemyHealth> CollectTargets() => targets ?? new EnemyHealth[0];
}
