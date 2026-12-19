using System.Collections.Generic;
using UnityEngine;

/// <summary>Bölgedeki tüm düşmanları öldür.</summary>
public class EliminateAllObjective : KillObjectiveBase
{
    [Tooltip("Boşsa sahnedeki tüm (aktif) düşmanlar. Doluysa yalnızca bu objenin altındakiler.")]
    public Transform enemiesRoot;

    public override string DefaultDescription => "Bölgedeki tüm düşmanları etkisiz hale getir";

    protected override IEnumerable<EnemyHealth> CollectTargets()
    {
        return enemiesRoot
            ? enemiesRoot.GetComponentsInChildren<EnemyHealth>()
            : FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
    }
}
