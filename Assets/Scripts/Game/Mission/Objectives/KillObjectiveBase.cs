using System.Collections.Generic;
using UnityEngine;

/// <summary>Belirli bir düşman kümesini öldürme görevlerinin ortak mantığı.</summary>
public abstract class KillObjectiveBase : Objective
{
    readonly HashSet<EnemyHealth> alive = new HashSet<EnemyHealth>();
    int total;

    public int Total => total;
    public int Remaining => alive.Count;
    public override string Progress => total > 1 ? $"{total - alive.Count}/{total}" : "";

    protected abstract IEnumerable<EnemyHealth> CollectTargets();

    public override void Begin(MissionManager mission)
    {
        base.Begin(mission);
        foreach (EnemyHealth e in CollectTargets())
            if (e && !e.IsDead) alive.Add(e);
        total = alive.Count;

        GameEvents.EnemyKilled += OnEnemyKilled;
        if (total == 0) Complete();
    }

    void OnDestroy() => GameEvents.EnemyKilled -= OnEnemyKilled;

    void OnEnemyKilled(EnemyHealth enemy, bool headshot)
    {
        if (State != Status.Active || !alive.Remove(enemy)) return;
        AfterRemoval();
    }

    public override void Tick(float deltaTime)
    {
        // Olay göndermeden yok olan düşmanlar (haritadan düştü, silindi...) da sayılsın
        if (State == Status.Active && alive.RemoveWhere(e => e == null) > 0) AfterRemoval();
    }

    void AfterRemoval()
    {
        if (alive.Count == 0) Complete();
        else NotifyProgress();
    }

    public override bool IsFinalKillFor(EnemyHealth enemy, float damage)
    {
        return State == Status.Active && alive.Count == 1 && alive.Contains(enemy) && enemy.CurrentHealth <= damage;
    }
}
