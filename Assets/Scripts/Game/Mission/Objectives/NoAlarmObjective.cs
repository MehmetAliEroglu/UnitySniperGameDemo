using UnityEngine;

/// <summary>Alarm çalmasın. (Alarm sistemi GameEvents.RaiseAlarm çağırdığında bozulur.)</summary>
public class NoAlarmObjective : Objective
{
    public override bool IsConstraint => true;
    public override string DefaultDescription => "Alarm çalmasın";

    public override void Begin(MissionManager mission)
    {
        base.Begin(mission);
        GameEvents.AlarmRaised += OnAlarm;
    }

    void OnDestroy() => GameEvents.AlarmRaised -= OnAlarm;

    void OnAlarm(Vector3 source) => Fail();
}
