using System;
using System.Collections.Generic;
using UnityEngine;
using Kit;

// Turns what the user placed into ground and roads. In the editor it runs after a change, in the game once at the start.
public static class KitSolver
{
    public static bool Suspended;                    // while prefabs are being written
    public static bool Dirty{get;private set;}=true;
    public static readonly HashSet<KitPiece> Loose=new();
    public static KitLand Land{get;private set;}
    public static Network Net{get;private set;}
    static Deck deck;
    public static event Action Solved;
    public static float Milliseconds{get;private set;}
    public static void Touch(){Dirty=true;}
    public static void Touch(KitPiece p){Loose.Add(p);}
    /// Something that does not shape the ground was moved: cheap, runs every frame while dragging.
    public static void Settle()
    {
        foreach(var p in Loose)if(p&&Land&&p.gameObject.scene==Land.gameObject.scene)p.Settle();
        Loose.Clear();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){Dirty=true;Loose.Clear();Land=null;Net=null;deck=null;Solved=null;Suspended=false;}

    public static bool Ground(Vector3 p,out float y,out Vector3 normal)
    {
        y=0;normal=Vector3.up;if(!Land||Land.relief==null)return false;
        var q=p-Land.Origin;if(!Land.relief.Contains(q.x,q.z))return false;
        // A bridge far above is a roof, not the ground: what was put below it stays there.
        y=Deck.Stand(Land.relief,deck,q.x,q.z,q.y+2,out var n)+Land.Origin.y;normal=KitGen.V(n);return true;
    }
    /// What a tyre that touches the ground here rolls on.
    public static Sole Sole(Vector3 p)
    {
        if(!Land||Land.relief==null)return Kit.Sole.Soil;
        var q=p-Land.Origin;return Deck.Under(Land.relief,deck,q.x,q.y,q.z);
    }
    public static float Height(Vector3 p)=>Ground(p,out float y,out _)?y:p.y;
    /// The soil itself, without roads and bridges: lines are measured from it.
    public static float Soil(Vector3 p)
    {
        if(!Land||Land.relief==null)return p.y;
        var q=p-Land.Origin;return Land.relief.Height(q.x,q.z)+Land.Origin.y;
    }
    static T[] All<T>(KitLand land) where T:Component
    {
        var list=UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
        var mine=Array.FindAll(list,c=>c.gameObject.scene==land.gameObject.scene&&(c is not Behaviour b||b.enabled));
        // Found in no particular order; the result must not depend on it.
        Array.Sort(mine,(a,b)=>{int s=Path(a.transform).CompareTo(Path(b.transform));return s;});
        return mine;
    }
    static long Path(Transform t)
    {
        long k=0;int depth=0;for(var p=t;p&&depth<4;p=p.parent,depth++)k=k/4096+((long)Mathf.Min(4095,p.GetSiblingIndex())<<36);
        return k;
    }
    public static bool Solve()
    {
        if(Suspended)return false;
        Dirty=false;
        var land=UnityEngine.Object.FindAnyObjectByType<KitLand>();Land=land;
        if(!land||!land.isActiveAndEnabled)return false;
        if(!KitLook.Ready()){Dirty=true;return false;}                 // textures are still being imported
        var clock=System.Diagnostics.Stopwatch.StartNew();
        land.transform.rotation=Quaternion.identity;land.transform.localScale=Vector3.one;
        var world=UnityEngine.Object.FindAnyObjectByType<KitWorld>();KitLook.Climate(world?(int)world.iklim:0);
        var origin=land.Origin;var relief=land.Begin();
        foreach(var f in All<KitForm>(land))relief.forms.Add(f.Data(origin));
        var pieces=All<KitPiece>(land);
        foreach(var p in pieces)if(p.Padded)relief.pads.Add(p.Pad(origin));
        var lines=new List<KitLine>();var specs=new List<LineSpec>();
        foreach(var l in All<KitLine>(land))
        {
            var s=l.Spec(origin);
            if(s.points.Count<2){l.Hide();continue;}
            lines.Add(l);specs.Add(s);
        }
        foreach(var l in UnityEngine.Object.FindObjectsByType<KitLine>(FindObjectsSortMode.None))if(!l.enabled)l.Hide();
        relief.Raise();
        var net=new Network(relief,specs);net.Solve();Net=net;deck=new Deck(net);
        land.Show();
        for(int i=0;i<lines.Count;i++)lines[i].Show(net.lines[i],origin);
        foreach(var p in pieces)p.Settle();
        foreach(var g in All<KitGrove>(land))g.Show(land);
        foreach(var s in All<KitSoldier>(land))s.Settle();
        foreach(var m in All<KitMark>(land))m.Settle();
        foreach(var c in All<KitCar>(land))c.Settle();
        foreach(var c in All<KitSupply>(land))c.Settle();
        Loose.Clear();Milliseconds=(float)clock.Elapsed.TotalMilliseconds;
        Solved?.Invoke();return true;
    }
}
