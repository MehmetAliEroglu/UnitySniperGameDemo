using System.Collections.Generic;
using System.Threading.Tasks;
using Kit;
using Roaming;
using UnityEngine;

// A user's own world as ground for the vehicles: tyre grip, heights, weather and the picture for the navigation screens.
public sealed class KitField : DriveField
{
    readonly KitWorld world;
    readonly Vector3 goal,exit;
    Task<byte[][]> work;
    Texture2D picture;
    public KitField(KitWorld w,Vector3 start,Vector3? leave)
    {
        world=w;exit=leave??start;goal=exit;
        // Painted on another thread while the level is still fading in.
        var land=KitSolver.Land;if(!land||land.relief==null||KitSolver.Net==null)return;
        var woods=new List<System.Numerics.Vector3>();
        foreach(var g in Object.FindObjectsByType<KitGrove>(FindObjectsSortMode.None))if(g.tur!=KitGrove.Kind.Kayalik)
            foreach(var p in g.plants)woods.Add(new System.Numerics.Vector3(p.p.x-land.Origin.x,p.p.z-land.Origin.z,(g.tur==KitGrove.Kind.Calilik?.8f:2.3f)*p.size));
        var order=Chart.Take(land.relief,KitSolver.Net,woods,(int)w.iklim);work=NavMap.Run(()=>Chart.Paint(order,2048));
    }
    public override float Size=>KitSolver.Land?KitSolver.Land.Size:400;
    public override Vector3 Centre=>KitSolver.Land?KitSolver.Land.Origin:Vector3.zero;
    public override float Height(Vector3 p)=>KitSolver.Height(p);
    public override float Wet=>world?world.yagmur*.8f:0;
    public override float Snow=>world?world.iklim==KitWorld.Climate.Kar?Mathf.Max(.6f,world.karOrtusu):world.karOrtusu:0;
    public override float Rain=>world?world.yagmur:0;
    public override Vector3 Goal=>goal;
    public override Vector3 Exit=>exit;
    public override Road Ground(Vector3 p,float wet,float snow)
    {
        var sole=KitSolver.Sole(p);
        if(sole==Sole.Water)return Road.Water;
        if(snow>.42f)return wet>.47f?Road.Ice:Road.Snow;
        if(sole==Sole.Paved||sole==Sole.Wood)return Road.Asphalt;
        if(sole==Sole.Gravel)return Road.Dirt;
        if(sole==Sole.Dirt)return wet>.49f?Road.Mud:Road.Dirt;
        var land=KitSolver.Land;if(!land||land.relief==null)return Road.Grass;
        var r=land.relief;float x=p.x-land.Origin.x,z=p.z-land.Origin.z;
        if(r.Normal(x,z).Y<.72f)return Road.Rock;
        if(world&&(world.iklim==KitWorld.Climate.Col||world.iklim==KitWorld.Climate.Kanyon))return Road.Sand;
        if(wet>.49f||r.Sample(r.moist,x,z)>.66f)return Road.Mud;
        if(r.Sample(r.road,x,z)>.25f||r.Sample(r.field,x,z)>.4f)return Road.Dirt;
        return Road.Grass;
    }
    public override Texture2D Map
    {
        get
        {
            if(!picture&&work!=null){picture=NavMap.Blank("World map",2048);NavMap.Upload(picture,work,true);work=null;}
            return picture;
        }
    }
    public void Release(){if(picture)Object.Destroy(picture);}
}
