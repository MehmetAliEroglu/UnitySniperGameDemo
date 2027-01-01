using Operations;
using Roaming;
using UnityEngine;

/// <summary>
/// The ground the vehicles drive on. Operations answer from their seeded Land, a user's own world from its terrain and roads
/// (KitField). Everything else about vehicles is the same in both.
/// </summary>
public abstract class DriveField
{
    /// <summary>Side length of the square world in metres, and its middle.</summary>
    public abstract float Size{get;}
    public virtual Vector3 Centre=>Vector3.zero;
    /// <summary>Height of the surface below or at this point.</summary>
    public abstract float Height(Vector3 p);
    public abstract Road Ground(Vector3 p,float wet,float snow);
    public abstract float Wet{get;}
    public abstract float Snow{get;}
    public abstract float Rain{get;}
    /// <summary>Picture of the whole world for the vehicle screens, north up.</summary>
    public abstract Texture2D Map{get;}
    public virtual NavSheet Sheet()=>null;
    /// <summary>Where the navigation points when no objective names a place.</summary>
    public abstract Vector3 Goal{get;}
    public abstract Vector3 Exit{get;}
}

public sealed class OperationField : DriveField
{
    readonly Land w;
    readonly LivingClimate climate;
    public OperationField(Land land,LivingClimate weather){w=land;climate=weather;}
    public override float Size=>w.cfg.Size;
    public override float Height(Vector3 p)=>w.Surface(p.x,p.z);
    public override Road Ground(Vector3 p,float wet,float snow)=>Spec.Ground(w,p.x,p.z,wet,snow);
    public override float Wet=>climate?climate.wet:0;
    public override float Snow=>climate?climate.snow:0;
    public override float Rain=>climate?climate.Rain:0;
    public override Texture2D Map=>NavMap.Overview(w);
    public override NavSheet Sheet()=>NavSheet.For(w);
    public override Vector3 Goal=>OperationTerrain.Point(w,w.goal);
    public override Vector3 Exit=>OperationTerrain.Point(w,w.exit);
}
