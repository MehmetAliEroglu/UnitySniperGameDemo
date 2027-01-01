using System.Collections.Generic;
using UnityEngine;
using Operations;

public static class OperationWorld
{
    public static void Build(MissionManager m,FixedControllerPro player)
    {
        var w=OperationSession.World;
        var c=w.cfg;
        foreach(var o in m.GetComponentsInChildren<Objective>(true)) o.enabled=false;
        string climate=new[]{"Training","SilentValley","Snow","Desert","Canyon","Harbor","Harbor","Training","Harbor"}[c.Biome];
        var root=new GameObject("World_"+(c.v[9]==3?"NightBase":climate));
        var terrainRoot=new GameObject("Terrain").transform;
        terrainRoot.SetParent(root.transform,false);
        var terrain=OperationTerrain.Create(terrainRoot,w,false,player?player.transform:null);
        var layout=new WorldLayout {theme=OperationSession.Info.theme, playerSpawn=terrain.P(w.spawn), extraction=terrain.P(w.exit),
            focus=terrain.P(w.goal),sightRange=85+25*c.v[10],style=new SoldierStyle {
                uniform=OperationTerrain.Hex(OperationTerrain.Palette[c.Biome]), vest=Color.gray,helmet=Color.gray,
                skin=new Color(.69f,.51f,.38f),vipCoat=new Color(.2f,.23f,.2f),vipHat=Color.red,
                character=c.Biome==2?"BlueSoldier_Male":"Soldier_Male",vipCharacter="Suit_Male",headlamp=c.v[9]==3}};
        WorldBuilder.ApplyAtmosphere(layout.theme);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=w.weather==2?.0028f:.00095f;
        foreach(var sun in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(sun.type==LightType.Directional)
            {
                sun.transform.rotation=Quaternion.Euler(new[]{17,55,12,26}[c.v[9]],-36,0);
                sun.color=c.v[9]==3?new Color(.47f,.59f,.86f):c.v[9]==1?Color.white:new Color(1,.78f,.55f);
                sun.intensity=c.v[9]==3?.32f:1.35f;
            }
        if(player)
        {
            var aim=layout.focus-layout.playerSpawn;
            player.Teleport(layout.playerSpawn,Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg);
            if(c.Hardcore && player.TryGetComponent(out PlayerHealth hp))hp.regenRate=0;
            if(terrain.TryGetComponent(out LivingRegion region) && region.enabled)region.StartClimate(player.playerCamera);
            else if(w.weather>=3 && w.weather<=5 && player.playerCamera)WeatherFX.Create((WeatherFX.Kind)(w.weather-2),player.playerCamera.transform);
        }
        NavMap.Prepare(w);
        foreach(var map in Object.FindObjectsByType<FullMapController>(FindObjectsSortMode.None))
        {
            OperationMap.Attach(map,w,player);
            map.worldMax=Vector2.one*c.Size*.5f;map.worldMin=-map.worldMax;
            if(map.fullMapCamera)
            {
                map.fullMapCamera.transform.SetPositionAndRotation(Vector3.up*600,Quaternion.Euler(90,0,0));
                map.fullMapCamera.orthographic=true; map.fullMapCamera.orthographicSize=c.Size*.51f;map.fullMapCamera.farClipPlane=1000;
            }
        }
        var host=m.gameObject;
        var guards=new List<EnemyHealth>();
        foreach(var b in w.buildings)layout.coverPoints.Add(terrain.P(b.cell-w.stride));
        SoldierBrain.SetCoverPoints(layout.coverPoints);
        for(int i=0;i<w.guards.Count;i++)
        {
            var g=w.guards[i];
            var spawn=new SoldierSpawn {position=terrain.P(g.cell),yaw=w.Stream(StreamId.NPCSeed,g.cell).Pick(360),
                isVip=i==0 && w.job==Job.Vip, sniper=g.kind==0 && i!=0 && !OperationSession.ForcedCombat};
            spawn.stationary=spawn.sniper||spawn.isVip;
            if (!spawn.stationary && !OperationSession.ForcedCombat)
            {
                int next=g.cell + (w.X(g.cell)<w.X(w.towns[g.town].cell)?1:-1);
                if(w.Clear(next) && next!=w.cache && next!=w.document-w.stride && w.road[next]!=0 &&
                    !w.guards.Exists(other=>other.cell==next))
                    spawn.route=new[]{spawn.position,terrain.P(next)};
            }
            layout.soldiers.Add(spawn);
            var s=SoldierFactory.Create(spawn,layout.style,root.transform,layout.sightRange,false,g.kind==1 && c.v[10]>0);
            guards.Add(s.GetComponent<EnemyHealth>());
            if(w.job==Job.Hold) s.BeginAssault(layout.playerSpawn,layout.playerSpawn);
        }
        OperationObjective primary=null;
        if(w.job==Job.Eliminate||w.job==Job.Vip||w.job==Job.Convoy)
        {
            var kill=host.AddComponent<EliminateTargetsObjective>();
            kill.description=OperationSession.Jobs[(int)w.job];
            if(w.job==Job.Convoy)
            {
                var plan=new ConvoyPlan { checkpoint=terrain.P(w.goal),startDelay=c.Size*.17f,stopTime=24 };
                for(int x=w.n/8;x<=w.n*7/8;x++) plan.path.Add(terrain.P(w.Cell(x,w.spine[x])));
                var convoy=Convoy.Create(plan,layout.style,root.transform,layout.sightRange);
                host.AddComponent<ConvoyEscapeObjective>().convoy=convoy;
                kill.targets=new[]{convoy.Vip};
            }
            else kill.targets=w.job==Job.Vip?new[]{guards[0]}:guards.ToArray();
        }
        else if(w.job!=Job.Extract)
        {
            primary=host.AddComponent<OperationObjective>();
            primary.Configure(w,player,null,null);
        }
        foreach(var side in w.sides)
        {
            Objective obj;
            if(side==Side.Quiet) obj=host.AddComponent<NoAlarmObjective>();
            else if(side==Side.Timed)
            {
                var timed=host.AddComponent<TimeLimitObjective>();timed.timeLimit=OperationSession.Par;obj=timed;
            }
            else
            {
                var extra=host.AddComponent<OperationObjective>();
                extra.optional=true;extra.Configure(w,player,side,primary);obj=extra;
            }
            obj.optional=true;
        }
        var zone=new GameObject("Extraction");
        zone.transform.SetParent(m.transform,false);zone.transform.position=layout.extraction.Value;
        var reach=zone.AddComponent<ReachZoneObjective>();reach.radius=5;reach.waitForOtherGoals=true;
        zone.AddComponent<ExtractionBeacon>().objective=reach;
        DriveSession.Create(root.transform,w,player);
        OperationBook.Read().StartRun(w);
    }
}
