using UnityEngine;

/// <summary>
/// Süre sınırı. Zorunluysa süre dolunca görev kaybedilir; bonus ise sadece yıldız kaybedilir.
/// </summary>
public class TimeLimitObjective : Objective
{
    [Tooltip("Saniye cinsinden süre.")]
    [Min(1f)] public float timeLimit = 180f;

    public override bool IsConstraint => true;
    public override string DefaultDescription => $"{FormatTime(timeLimit)} içinde tamamla";
    public override string Progress => State == Status.Active && Mission ? FormatTime(timeLimit - Mission.ElapsedTime) : "";

    public override void Tick(float deltaTime)
    {
        if (State == Status.Active && Mission && Mission.ElapsedTime > timeLimit) Fail();
    }
}
