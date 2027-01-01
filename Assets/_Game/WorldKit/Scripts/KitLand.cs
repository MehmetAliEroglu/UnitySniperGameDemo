using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Kit;

/// <summary>
/// Dünyanın zemini. Arazi şekillerini, fırça izlerini, yolları ve binaların altındaki düzlükleri tek yüzeyde toplar.
/// Elle taşınmaz; merkezi dünyanın merkezidir.
/// </summary>
[ExecuteAlways,DisallowMultipleComponent,AddComponentMenu("Dünya Kurucu/Arazi")]
public sealed class KitLand : MonoBehaviour
{
    [Tooltip("Kenar uzunluğu (m)")] public int boyut=600;
    [Range(1.5f,4),Tooltip("Arazi noktalarının aralığı (m). Küçüldükçe ayrıntı ve yük artar.")] public float ayrinti=2;
    [Range(0,20),Tooltip("Boş arazinin dalgalanması (m)")] public float dalga=3;
    [Range(40,400)] public float dalgaBoyu=130;
    [Range(0,1),Tooltip("Orman altı örtüsü ve çimenin sıklığı")] public float yesillik=.5f;
    public int tohum=7;
    [Range(0,260),Tooltip("Sınırın ardındaki dağların yüksekliği (m)")] public float ufukDaglari=120;
    [HideInInspector] public string firca="";          // brush strokes, compressed
    [NonSerialized] public Sculpt sculpt;
    [NonSerialized] public Relief relief;
    string loaded;
    sealed class Chunk { public int i0,j0,i1,j1; public Mesh mesh; public int hash; }
    readonly List<Chunk> chunks=new();
    string shape="",rim="";
    public Vector3 Origin=>transform.position;
    public int Cells=>Mathf.Clamp(Mathf.RoundToInt(Size/Mathf.Clamp(ayrinti,1.5f,4)),40,900);
    public float Size=>Mathf.Clamp(boyut,100,1600);

    public Sculpt Brush(bool create)
    {
        if(loaded!=firca||sculpt==null&&create){sculpt=Sculpt.Load(firca);loaded=firca;if(sculpt==null&&create)sculpt=new Sculpt();}
        return sculpt;
    }
    public void Store(){firca=sculpt==null?"":sculpt.Save();loaded=firca;}
    public Relief Begin()
    {
        int n=Cells;
        if(relief==null||relief.n!=n||relief.size!=Size)relief=new Relief(Size,n);
        relief.forms.Clear();relief.pads.Clear();relief.seed=tohum;relief.swell=dalga;relief.swellSize=Mathf.Max(20,dalgaBoyu);relief.green=yesillik;
        relief.sculpt=Brush(false);return relief;
    }
    public void Show()
    {
        var mat=KitLook.Soil;if(!mat||relief==null)return;
        string key=relief.n+"/"+relief.size+"/"+Application.isPlaying;
        if(key!=shape)
        {
            KitGen.Clear(transform);chunks.Clear();shape=key;rim="";
            // Wider than 60 m: tactics then knows that a tile is ground and not cover.
            int per=Mathf.CeilToInt(63/relief.cell);var host=KitGen.Node(transform,"zemin");
            for(int z=0;z<relief.n;z+=per)for(int x=0;x<relief.n;x+=per)
            {
                // A thin last strip would look like an obstacle to the soldiers, so it joins its neighbour.
                if(relief.n-x<per&&x>0||relief.n-z<per&&z>0)continue;
                int x1=relief.n-x-per<per?relief.n:x+per,z1=relief.n-z-per<per?relief.n:z+per;
                var go=new GameObject("~parça");go.transform.SetParent(host,false);
                var mesh=new Mesh{name="~zemin",indexFormat=IndexFormat.UInt32,hideFlags=KitGen.MeshFlags};mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                chunks.Add(new Chunk{i0=x,j0=z,i1=x1,j1=z1,mesh=mesh});
            }
            KitGen.Mark(host.gameObject);
        }
        var todo=new List<Chunk>();
        foreach(var c in chunks){int h=Hash(c);if(h!=c.hash){c.hash=h;todo.Add(c);}}
        var made=new (Vector3[] v,Vector3[] n,Color[] c,List<int> t)[todo.Count];
        System.Threading.Tasks.Parallel.For(0,todo.Count,k=>
        {
            var c=todo[k];var v=new List<System.Numerics.Vector3>();var n=new List<System.Numerics.Vector3>();var m=new List<System.Numerics.Vector4>();var t=new List<int>();
            relief.Surface(c.i0,c.j0,c.i1,c.j1,v,n,m,t);
            var a=new Vector3[v.Count];var b=new Vector3[v.Count];var d=new Color[v.Count];
            for(int i=0;i<a.Length;i++){a[i]=KitGen.V(v[i]);b[i]=KitGen.V(n[i]);var q=m[i];d[i]=new Color(q.X,q.Y,q.Z,q.W);}
            made[k]=(a,b,d,t);
        });
        for(int k=0;k<todo.Count;k++)
        {
            var m=todo[k].mesh;var q=made[k];m.Clear();m.vertices=q.v;m.normals=q.n;m.colors=q.c;m.SetTriangles(q.t,0);m.RecalculateBounds();
        }
        // Colliders are only needed while playing; tools ask the height field itself.
        if(Application.isPlaying&&todo.Count>0)
            foreach(var f in GetComponentsInChildren<MeshFilter>())
                if(f.sharedMesh&&f.sharedMesh.name=="~zemin"&&!f.TryGetComponent<MeshCollider>(out _))f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        Rim(mat);
    }
    int Hash(Chunk c)
    {
        unchecked
        {
            int h=17;int w=relief.wide;
            for(int j=Mathf.Max(0,c.j0-1);j<=Mathf.Min(relief.n,c.j1+1);j++)for(int i=Mathf.Max(0,c.i0-1);i<=Mathf.Min(relief.n,c.i1+1);i++)
            {
                int k=i+j*w;h=h*31+(int)(relief.H[k]*256);h=h*31+(int)(relief.road[k]*99)+(int)(relief.cover[k]*99)*101+(int)(relief.moist[k]*99)*10007+(int)(relief.field[k]*99)*100003;
            }
            h=h*31+relief.Marks(c.i0,c.j0,c.i1,c.j1);
            return h==0?1:h;
        }
    }
    // Mountains beyond the border, and a wall nobody sees. Neither changes the playable area.
    void Rim(Material mat)
    {
        int n=relief.n,w=relief.wide;float half=relief.size*.5f;
        int H(int k)=>Mathf.RoundToInt(relief.H[k]*20);
        int sum=0;unchecked{for(int k=0;k<=n;k++)sum=sum*31+H(k)*3+H(k+n*w)*5+H(k*w)*7+H(k*w+n)*11;}
        string key=sum+"/"+ufukDaglari+"/"+tohum;if(key==rim)return;rim=key;
        for(int i=transform.childCount-1;i>=0;i--)if(transform.GetChild(i).name=="~ufuk")KitGen.Drop(transform.GetChild(i).gameObject);
        var host=KitGen.Node(transform,"ufuk");
        if(ufukDaglari>0)
        {
            const int rows=6;int step=Mathf.Max(1,Mathf.RoundToInt(8/relief.cell)),per=n/step+1;
            var v=new List<Vector3>();var t=new List<int>();var c=new List<Color>();int lap=0;
            for(int e=0;e<4;e++)for(int j=0;j<per;j++,lap++)
            {
                int q=Mathf.Min(n,j*step);if(j==per-1)q=n;
                int i=e==0?q*w:e==1?q+n*w:e==2?n+(n-q)*w:n-q;
                var p=new Vector3(relief.X(i),relief.H[i],relief.Z(i));var d=new Vector3(p.x,0,p.z).normalized;
                for(int r=0;r<=rows;r++)
                {
                    var o=p+d*(r*r*22+r*40);
                    if(r>0)
                    {
                        float ridge=Maths.Ridged(o.x*.0042f,o.z*.0042f,tohum+40,5),far=r/(float)rows;
                        o.y=Mathf.Lerp(p.y,ufukDaglari*(.35f+.95f*ridge)*(.45f+.75f*far),Mathf.Clamp01(far*1.9f));
                    }
                    v.Add(o);c.Add(new Color(0,.24f,.14f,0));
                }
                if(lap==0)continue;
                int b=lap*(rows+1),a=b-rows-1;
                for(int r=0;r<rows;r++){t.Add(a+r);t.Add(b+r);t.Add(a+r+1);t.Add(a+r+1);t.Add(b+r);t.Add(b+r+1);}
            }
            var mesh=new Mesh{name="~ufuk",indexFormat=IndexFormat.UInt32,hideFlags=KitGen.MeshFlags};
            mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject("~sıra");go.transform.SetParent(host,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var m=go.AddComponent<MeshRenderer>();m.sharedMaterial=mat;m.shadowCastingMode=ShadowCastingMode.Off;
        }
        if(Application.isPlaying)
        {
            var wall=new GameObject("~sınır"){layer=2};wall.transform.SetParent(host,false);      // layer 2: bullets and eyes pass
            for(int s=0;s<4;s++)
            {
                var b=wall.AddComponent<BoxCollider>();bool x=s<2;float o=(s&1)==0?half-1:1-half;
                b.center=new Vector3(x?o:0,200,x?0:o);b.size=new Vector3(x?2:relief.size,900,x?relief.size:2);
            }
        }
        KitGen.Mark(host.gameObject);if(Application.isPlaying)foreach(Transform q in host)if(q.name=="~sınır")q.gameObject.layer=2;
    }
    /// Where a ray meets the ground, without any collider.
    public bool Ray(Ray ray,out Vector3 hit)
    {
        hit=default;if(relief==null)return false;
        var o=ray.origin-Origin;float t=0,step=Mathf.Max(.5f,relief.cell*.5f),limit=relief.size*3;bool was=false;float last=0;
        for(;t<limit;t+=step*Mathf.Max(1,t*.01f))
        {
            var p=o+ray.direction*t;bool inside=relief.Contains(p.x,p.z);
            if(!inside){was=false;last=t;continue;}
            float gap=p.y-relief.Height(p.x,p.z);
            if(gap<=0&&was)
            {
                float a=last,b=t;
                for(int k=0;k<14;k++){float m=(a+b)*.5f;var q=o+ray.direction*m;if(q.y>relief.Height(q.x,q.z))a=m;else b=m;}
                hit=o+ray.direction*b+Origin;return true;
            }
            was=gap>0;last=t;
        }
        return false;
    }
    void OnEnable(){shape=rim="";KitSolver.Touch();}
    void OnDestroy()=>KitGen.Free(transform);
    void OnValidate(){boyut=Mathf.Clamp(boyut,100,1600);KitSolver.Touch();}
}
