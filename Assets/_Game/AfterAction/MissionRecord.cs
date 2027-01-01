using System;
using System.Collections.Generic;
using UnityEngine;
using Debrief;
using Object = UnityEngine.Object;

// Lifetime is exactly one MissionManager. There are no static shots or cross-scene transforms.
public sealed class MissionRecord
{
    public readonly Report data = new Report();
    public readonly Reel reel = new Reel();
    public readonly List<Vector3> route = new List<Vector3>(2048);
    public readonly List<(Vector3 point, float radius, string name)> zones = new();
    public int EnemyShots { get; private set; }
    public bool Saved { get; private set; }
    readonly MissionManager mission;
    readonly Transform player;
    readonly List<Transform> fixedTargets = new();
    readonly List<(Transform root, int index)> targets = new();
    readonly Dictionary<Transform, Track> history = new();
    readonly Stack<Track> pool = new();
    readonly List<Transform> purge = new();
    readonly float start;
    readonly List<ConvoyVehicle> trucks = new();
    float next, lastRoute;
    Vector3 previous;
    bool sealedReport;
    int flying;

    public MissionRecord(MissionManager m)
    {
        mission = m;
        start = Time.time;
        var controller = Object.FindAnyObjectByType<FixedControllerPro>();
        player = controller ? controller.transform : null;
        previous = player ? player.position : Vector3.zero;
        route.Add(previous);
        data.id = Guid.NewGuid().ToString("N");
        data.level = m.levelId;
        data.title = m.missionTitle;
        data.survival = m.survivalMode;
        data.openCombat = m.survivalMode || OperationSession.ForcedCombat;
        data.par = OperationSession.Active ? OperationSession.Par : 300;
        data.weapon = Armory.Get(Progression.EquippedWeaponId)?.name ?? "";
        foreach (var o in m.Objectives)
        {
            if (o is TimeLimitObjective limit) data.par = limit.timeLimit;
            if (o is ReachZoneObjective z) zones.Add((z.transform.position,z.radius,z.waitForOtherGoals ? "TAHLİYE" : "BÖLGE"));
            if (o is EliminateTargetsObjective vip && vip.targets != null)
                foreach (var e in vip.targets) if (e) Mark(e.transform, "VIP");
            if (o is EliminateAllObjective all)
            {
                var enemies = all.enemiesRoot ? all.enemiesRoot.GetComponentsInChildren<EnemyHealth>() :
                    Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
                foreach (var e in enemies) Mark(e.transform,"HEDEF");
            }
            if (o is OperationObjective obj) obj.Mark(zones);
        }
        if (SurvivalDirector.Instance) zones.Add((SurvivalDirector.Instance.DefencePoint, SurvivalDirector.Instance.DefenceRadius,"MEVZİ"));
        foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            if (!e.GetComponent<SoldierBrain>()) fixedTargets.Add(e.transform);
        foreach (var v in Object.FindObjectsByType<ConvoyVehicle>(FindObjectsSortMode.None)) TrackVehicle(v);
        foreach (var s in Object.FindObjectsByType<SteelTarget>(FindObjectsSortMode.None)) fixedTargets.Add(s.transform);
        GameEvents.PlayerDamaged += Damage;
        GameEvents.AlarmRaised += Alarm;
        GameEvents.PlayerDetected += Detected;
    }

    public void TrackVehicle(ConvoyVehicle vehicle)
    {
        for(int i=trucks.Count-1;i>=0;i--)if(!trucks[i] || trucks[i].Disabled)trucks.RemoveAt(i);
        if (trucks.Count<16 && !trucks.Contains(vehicle)) trucks.Add(vehicle);
    }

    void Mark(Transform t,string label)
    {
        targets.Add((t,zones.Count));
        zones.Add((t.position,3,label));
    }
    void Damage(float value, Vector3 _) => data.taken += value;
    void Alarm(Vector3 _) => data.alarms++;
    void Detected() => data.detections++;
    public void Detach()
    {
        GameEvents.PlayerDamaged -= Damage;
        GameEvents.AlarmRaised -= Alarm;
        GameEvents.PlayerDetected -= Detected;
    }

    public void Tick(bool end = false)
    {
        if (player)
        {
            Vector3 p = player.position;
            data.walked += Vector3.Distance(p,previous);
            previous = p;
            if ((end || mission.ElapsedTime >= lastRoute) && (p-route[route.Count-1]).sqrMagnitude > .04f)
            {
                lastRoute = mission.ElapsedTime+.25f;
                if (route.Count==2048)
                {
                    for (int i=1;i<1024;i++) route[i]=route[i*2];
                    route.RemoveRange(1024,1024);
                }
                route.Add(p);
            }
        }
        if (flying>0 && Time.time>=next) SampleActors();
    }

    void SampleActors()
    {
        next=Time.time+.066f;
        purge.Clear();
        foreach (var pair in history)
            if (!pair.Key || pair.Value.Last.time < Time.time-start-6) purge.Add(pair.Key);
        foreach(var t in purge)
        {
            var track=history[t]; track.frames.Clear(); pool.Push(track); history.Remove(t);
        }
        foreach(var t in fixedTargets) if(t) Remember(t);
        foreach(var v in trucks)if(v && !v.Disabled)Remember(v.transform);
        foreach(var brain in SoldierBrain.All) if(brain) Remember(brain.transform);
    }
    void Remember(Transform t)
    {
        if (!history.TryGetValue(t,out var path))
        {
            if (history.Count>=128) return;
            history.Add(t,path=pool.Count>0 ? pool.Pop() : new Track());
        }
        if (path.frames.Count>=100) path.frames.RemoveAt(0);
        path.Add(new Sample(Time.time-start,t.position,t.rotation));
    }

    public Flight Fire(string weapon, Vector3 p, bool quiet)
    {
        if (sealedReport) return null;
        if (quiet) data.quietShots++;
        flying++;
        SampleActors();
        var f = reel.Begin(data,string.IsNullOrEmpty(weapon)?data.weapon:weapon,mission.ElapsedTime,p);
        f.clock = Time.time-start;
        return f;
    }
    public void End(Flight f)
    {
        if (f==null || f.ended) return;
        flying--;
        reel.End(f);
    }

    // Capture before TakeDamage can detach a weapon or replace the actor with a ragdoll.
    public bool Capture(Flight f, Transform t)
    {
        if (f.ended || !t) return false;
        var a = new Actor();
        bool moving = false;
        if (history.TryGetValue(t,out var track))
        {
            foreach (var s in track.frames)
            {
                if (s.time<f.clock || s.time-f.clock>=f.Duration) continue;
                a.path.Add(new Sample(s.time-f.clock,s.position,s.rotation));
            }
            if (a.path.frames.Count>0)
            {
                var q=a.path.At(Mathf.Max(0,f.Duration-.2f));
                moving=Vector3.Distance(q.position,t.position)>Mathf.Max(.008f,.3f*(f.Duration-q.time));
            }
        }
        a.path.Add(new Sample(f.Duration,t.position,t.rotation));
        if (f.actors.Count>=6) return moving;
        var group = t.GetComponentInChildren<LODGroup>();
        var renderers = group && group.lodCount>0 ? group.GetLODs()[0].renderers : t.GetComponentsInChildren<Renderer>();
        var inv = Quaternion.Inverse(t.rotation);
        Sample Local(Transform bone) => new Sample(0, inv*(bone.position-t.position), inv*bone.rotation);
        foreach(var r in renderers)
        {
            if (!r || !r.gameObject.activeInHierarchy || r.gameObject.layer==31 || a.parts.Count>=24) continue;
            var part=new Part {local=Local(r.transform),scale=r.transform.lossyScale,materials=r.sharedMaterials};
            if (r is SkinnedMeshRenderer skin && skin.sharedMesh)
            {
                var bones=skin.bones;
                if (bones.Length>128) continue;
                part.mesh=skin.sharedMesh;
                part.bones=new Sample[bones.Length]; part.boneScale=new Vector3[bones.Length];
                for(int i=0;i<bones.Length;i++)
                {
                    if (!bones[i]) continue;
                    part.bones[i]=Local(bones[i]); part.boneScale[i]=bones[i].lossyScale;
                }
            }
            else if (r is MeshRenderer && r.TryGetComponent(out MeshFilter mf)) part.mesh=mf.sharedMesh;
            if (part.mesh) a.parts.Add(part);
        }
        f.actors.Add(a);
        return moving;
    }

    public void Impact(Flight f, Contact hit, bool enemy)
    {
        if (sealedReport || f.ended) return;
        hit.time=f.Duration; hit.distance=f.distance;
        if (f.contacts.Count<32) f.contacts.Add(hit);
        if (!hit.target) return;
        if (enemy && !f.enemyHit) { EnemyShots++; f.enemyHit=true; }
        data.Hit(f,hit.distance,hit.damage,hit.head,hit.moving,hit.key,hit.killed);
    }

    public void Finish()
    {
        if (sealedReport) return;
        sealedReport=true;
        Detach();
        Tick(true);
        foreach(var f in reel.shots) End(f);
        foreach(var p in targets)
            if(p.root) zones[p.index]=(p.root.position,3,zones[p.index].name);
        data.reason=mission.FailReason;
        data.date=DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        data.success=mission.State==MissionManager.MissionState.Success;
        data.waves=mission.survivalMode && SurvivalDirector.Instance ? SurvivalDirector.Instance.WavesCompleted : 0;
        data.stars=mission.Stars; data.kills=mission.Kills; data.seconds=mission.ElapsedTime;
        data.score=mission.Score; data.credits=mission.CreditsEarned;
        foreach(var o in mission.Objectives)
        {
            data.goals++;
            if(!o.optional) data.required++;
            if(o.State!=Objective.Status.Completed) continue;
            data.done++;
            if(o.optional) data.bonuses++; else data.achieved++;
        }
        var result=CareerTracker.LastResult;
        if (result!=null && !OperationSession.Active && !LevelSession.IsSandbox && !LevelSession.IsOwnWorld)
        {
            data.xp=result.xpGained; data.xpAfter=result.xpAfter; data.rank=result.levelAfter;
            data.masteryStart=result.masteryBefore; data.masteryEnd=result.masteryAfter; data.masteryPoints=result.masteryPointsAfter;
            foreach (var challenge in result.challenges) data.credits+=challenge.rewardCredits;
        }
        data.Evaluate();
        if (OperationSession.Active) OperationSession.Finish(data);
        Saved=Journal.Save(data,Journal.PathName);
        history.Clear(); pool.Clear();
    }
}
