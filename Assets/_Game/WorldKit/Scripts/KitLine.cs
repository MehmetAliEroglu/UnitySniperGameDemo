using System;
using System.Collections.Generic;
using UnityEngine;
using Kit;

/// <summary>
/// Noktalarla çizilen her şey: asfalt, toprak yol, demiryolu, nehir, siper, çit, tel örgü, kum torbası hattı, elektrik hattı.
/// Uçları birbirine değen ya da kesişen yollar kendiliğinden kavşak olur.
/// </summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Yol ve hat")]
public sealed class KitLine : MonoBehaviour
{
    [Serializable] public struct Point
    {
        [Tooltip("x ve z: bu objeye göre yer. y: araziden yükseklik (köprü, sokulma)")] public Vector3 yer;
        [Tooltip("Bu noktadan sonrası köprü")] public bool kopru;
        public Point(float x,float z,bool b=false){yer=new Vector3(x,0,z);kopru=b;}
    }
    public LineKind tur=LineKind.Asphalt;
    public List<Point> noktalar=new(){new Point(0,-20),new Point(0,20)};
    [Tooltip("Son nokta ilk noktaya bağlanır")] public bool kapali;
    [Range(.4f,12),Tooltip("Yalnızca nehir için")] public float genislik=1;
    public static string Title(LineKind k)=>LineStyle.Of(k).title;
    [NonSerialized] public Line solved;
    int shown;

    public Vector3 World(int i){var p=noktalar[i].yer;var w=transform.TransformPoint(new Vector3(p.x,0,p.z));w.y=KitSolver.Soil(w)+p.y;return w;}
    public void SetWorld(int i,Vector3 w)
    {
        var q=noktalar[i];var l=transform.InverseTransformPoint(w);q.yer=new Vector3(l.x,q.yer.y,l.z);noktalar[i]=q;
    }
    public LineSpec Spec(Vector3 land)
    {
        var s=new LineSpec{kind=tur,closed=kapali&&noktalar.Count>2,width=genislik};Vector3 last=Vector3.one*1e9f;
        foreach(var p in noktalar)
        {
            var w=transform.TransformPoint(new Vector3(p.yer.x,0,p.yer.z))-land;
            if((new Vector2(w.x-last.x,w.z-last.z)).sqrMagnitude<.01f)continue;      // two points on one spot have no direction
            last=w;s.points.Add(new System.Numerics.Vector3(w.x,p.yer.y,w.z));s.bridge.Add(p.kopru);
        }
        return s;
    }
    // Everything visible is rebuilt only when it really changed, so dragging one road does not flicker the others.
    public void Show(Line l,Vector3 origin)
    {
        solved=l;int key=Hash(l,origin);if(key==shown)return;
        shown=key;KitGen.Clear(transform);
        var mat=KitLook.Get(KitLook.Cloth.Main);
        KitGen.Show(transform,l.solid,"yüzey",mat,true,l.style.family==Family.Follower||Lifted(l),origin);
        KitGen.Show(transform,l.loose,"ayrıntı",mat,false,false,origin);
        KitGen.Show(transform,l.water,"su",KitLook.Water,false,false,origin);
        if(l.modules.Count==0)return;
        var host=KitGen.World(transform,"parçalar",origin);
        foreach(var m in l.modules)
        {
            var go=KitShelf.Build(m.key,host);if(!go)continue;
            go.transform.localPosition=KitGen.V(m.p);go.transform.localRotation=Quaternion.Euler(0,m.yaw,0)*Quaternion.Euler(0,0,m.pitch);
            go.transform.localScale=new Vector3(m.stretch,1,1);
        }
        KitGen.Mark(host.gameObject);
    }
    static bool Lifted(Line l){foreach(bool b in l.air)if(b)return true;return false;}
    static int Hash(Line l,Vector3 o)
    {
        unchecked
        {
            int h=17*31+o.GetHashCode();
            foreach(var s in new[]{l.solid,l.loose,l.water})
            {
                h=h*31+s.v.Count;h=h*31+s.t.Count;
                for(int i=0;i<s.v.Count;i++){var p=s.v[i];h=h*31+(int)(p.X*200);h=h*31+(int)(p.Y*200);h=h*31+(int)(p.Z*200);}
            }
            foreach(var m in l.modules){h=h*31+(int)(m.p.X*200);h=h*31+(int)(m.p.Y*200);h=h*31+(int)(m.p.Z*200);h=h*31+(int)(m.yaw*10);h=h*31+(int)(m.stretch*500);}
            return h==0?1:h;
        }
    }
    public void Hide(){KitGen.Clear(transform);shown=0;solved=null;}
    void OnEnable(){shown=0;KitSolver.Touch();}
    void OnDisable()=>KitSolver.Touch();
    void OnDestroy()=>KitGen.Free(transform);
    void OnValidate()
    {
        if(noktalar==null||noktalar.Count==0)noktalar=new List<Point>{new Point(0,-20),new Point(0,20)};
        KitSolver.Touch();
    }
}
