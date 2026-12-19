using System.Collections.Generic;
using UnityEngine;

/// <summary>Belirli sayıda kafadan vuruş yap (genelde bonus).</summary>
public class HeadshotObjective : Objective
{
    [Min(1)] public int requiredHeadshots = 3;
    int count;

    public override string DefaultDescription => $"{requiredHeadshots} kafadan vuruş yap";
    public override string Progress => $"{count}/{requiredHeadshots}";

    public override void Begin(MissionManager mission)
    {
        base.Begin(mission);
        GameEvents.EnemyKilled += OnEnemyKilled;
    }

    void OnDestroy() => GameEvents.EnemyKilled -= OnEnemyKilled;

    void OnEnemyKilled(EnemyHealth enemy, bool headshot)
    {
        if (State != Status.Active || !headshot) return;
        count++;
        if (count >= requiredHeadshots) Complete();
        else NotifyProgress();
    }
}
