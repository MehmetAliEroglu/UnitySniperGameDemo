using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir alanı ağaç, çalı ya da kaya ile doldurur. Yollardan, sudan ve binalardan kendiliğinden uzak durur.</summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Orman")]
public sealed class KitGrove : MonoBehaviour
{
    public enum Kind { Karisik, Yaprakli, IgneYaprakli, KarliCam, Calilik, Kayalik }
    public Kind tur;
    [Tooltip("Yarım genişlik ve yarım uzunluk (m)")] public float genislik=35,uzunluk=35;
    [Range(.1f,3),Tooltip("1 normal orman")] public float siklik=1;
    [Range(.4f,2)] public float boy=1;
    public int tohum=1;
    public struct Plant { public string key; public Vector3 p; public float yaw,size; }
    [NonSerialized] public readonly List<Plant> plants=new();
    public const int Most=2500;
    int shown;
    public static string Title(Kind k)=>k switch{Kind.Karisik=>"Karışık orman",Kind.Yaprakli=>"Yapraklı orman",Kind.IgneYaprakli=>"Çam ormanı",Kind.KarliCam=>"Karlı çam ormanı",Kind.Calilik=>"Çalılık",_=>"Kayalık"};
    static float Spacing(Kind k)=>k==Kind.Calilik?3.2f:k==Kind.Kayalik?6.5f:4.6f;
    string Pick(float r)
    {
        int n=(int)(r*997);
        switch(tur)
        {
            case Kind.Yaprakli:return "Tree"+n%10;
            case Kind.IgneYaprakli:return "Tree"+(10+n%5);
            case Kind.KarliCam:return "Fir"+n%6;
            case Kind.Calilik:return "Shrub"+n%12;
            case Kind.Kayalik:return "Rock"+n%20;
            default:return "Tree"+n%15;
        }
    }
    void Fill(KitLand land)
    {
        plants.Clear();var r=land.relief;float a=Mathf.Max(3,genislik),b=Mathf.Max(3,uzunluk),gap=Spacing(tur)/Mathf.Sqrt(Mathf.Clamp(siklik,.1f,3));
        // A huge area keeps its shape and simply gets thinner instead of stalling the editor.
        float most=Mathf.PI*a*b/Most;if(gap*gap*1.1f<most)gap=Mathf.Sqrt(most/1.1f);
        var turn=Quaternion.Euler(0,transform.eulerAngles.y,0);var mid=transform.position-land.Origin;
        int nx=Mathf.CeilToInt(a/gap),nz=Mathf.CeilToInt(b/gap);
        for(int j=-nz;j<=nz;j++)for(int i=-nx;i<=nx;i++)
        {
            float U(int k)=>Kit.Maths.Unit(i*7+k,j*13-k*3,tohum*31+k);
            float u=(i+U(1)*.9f-.45f)*gap,v=(j+U(2)*.9f-.45f)*gap,e=u*u/(a*a)+v*v/(b*b);
            // Ragged edge: the last tenth thins out.
            if(e>1||e>.72f&&U(3)<(e-.72f)*3)continue;
            var p=mid+turn*new Vector3(u,0,v);if(!r.Contains(p.x,p.z))continue;
            int ix=Mathf.Clamp(Mathf.RoundToInt((p.x+r.size*.5f)/r.cell),0,r.n),iz=Mathf.Clamp(Mathf.RoundToInt((p.z+r.size*.5f)/r.cell),0,r.n),at=ix+iz*r.wide;
            if(r.busy[at]||r.road[at]>.22f)continue;
            float up=r.Normal(at).Y;if(up<(tur==Kind.Kayalik?.45f:.74f))continue;
            string key=Pick(U(4));float size=boy*(.72f+U(5)*.55f);if(tur==Kind.Kayalik)size*=.8f+U(7)*1.5f;
            float sink=tur==Kind.Kayalik?.35f*size:tur==Kind.Calilik?.05f:.13f;
            plants.Add(new Plant{key=key,p=new Vector3(p.x,r.Height(p.x,p.z)-sink,p.z)+land.Origin,yaw=U(6)*360,size=size});
        }
    }
    public void Show(KitLand land)
    {
        Fill(land);int h=17+(int)tur;unchecked{foreach(var q in plants)h=h*31+(int)(q.p.x*50)+(int)(q.p.y*50)*101+(int)(q.p.z*50)*10007+(int)(q.size*99);}
        if(h==shown)return;shown=h;KitGen.Clear(transform);if(plants.Count==0)return;
        var host=KitGen.World(transform,"bitkiler",Vector3.zero);
        if(Application.isPlaying){Solids(host);return;}          // the game draws them instanced, see KitMeadow
        foreach(var q in plants)
        {
            // In the editor every plant is one cheap mesh, so large woods stay easy to move.
            var at=new GameObject("~"+q.key).transform;at.SetParent(host,false);at.localPosition=q.p;at.localRotation=Quaternion.Euler(0,q.yaw,0);at.localScale=Vector3.one*q.size;
            KitShelf.Single(q.key,at,2,false);
        }
        KitGen.Mark(host.gameObject);
    }
    void Solids(Transform host)
    {
        if(tur==Kind.Calilik)return;
        foreach(var q in plants)
        {
            var m=KitShelf.Find(q.key);if(m==null)continue;
            var go=new GameObject("~gövde");go.transform.SetParent(host,false);go.transform.localPosition=q.p;go.transform.localRotation=Quaternion.Euler(0,q.yaw,0);go.transform.localScale=Vector3.one*q.size;
            KitShelf.Collide(go,m);
        }
    }
    public void Hide(){KitGen.Clear(transform);shown=0;}
    void OnEnable(){shown=0;KitSolver.Touch();}
    void OnDisable()=>KitSolver.Touch();
    void OnDestroy()=>KitGen.Free(transform);
    void OnValidate()=>KitSolver.Touch();
}
