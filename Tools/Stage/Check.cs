// Runs the real map code twice, once with the original scenery and once with LivingStage, and compares what matters to the mission.
// stage <models.json> <out folder> [quality]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using UnityEngine;
using Operations;

static class Check
{
    sealed class Model { public float[] v{get;set;} public int[] t{get;set;} public float[][] c{get;set;} }
    static Dictionary<string,Model> models;
    static readonly Dictionary<string,UnityEngine.Object> cache=new();
    static bool refuse,broken;
    static int bad;
    static void Fail(string s){bad++;Console.WriteLine("HATA  "+s);}

    static UnityEngine.Object Load(string path,Type type)
    {
        if(refuse&&path.StartsWith("Living/"))return null;
        if(broken&&path=="Living/Terrain")return null;
        string key=type.Name+path;
        if(cache.TryGetValue(key,out var o))return o;
        if(type==typeof(Shader))o=File.Exists($"{Repo}/Assets/_Game/LivingWorld/Resources/{path}.shader")?new Shader{name=path}:null;
        else if(type==typeof(Texture2D))o=new[]{".png",".jpg"}.Any(e=>File.Exists($"{Repo}/Assets/_Game/LivingWorld/Resources/{path}{e}"))?new Texture2D{name=path}:null;
        else if(type==typeof(GameObject)&&path.StartsWith("Living/"))
        {
            var g=new GameObject(path);World.All.Remove(g);
            foreach(var (n,p) in new[]{("North",Vector3.forward),("Up",Vector3.up)}){var a=new GameObject(n);World.All.Remove(a);a.transform.SetParent(g.transform,false);a.transform.localPosition=p;}
            foreach(var (k,m) in models)if(k.StartsWith(path+"/")){var a=new GameObject(k.Substring(path.Length+1));World.All.Remove(a);a.transform.SetParent(g.transform,false);a.AddComponent<MeshFilter>().sharedMesh=Build(a.name,m);}
            o=g;
        }
        else if(type==typeof(GameObject)&&models.TryGetValue(path,out var m))
        {
            var g=new GameObject(path.Split('/').Last());World.All.Remove(g);g.AddComponent<MeshFilter>().sharedMesh=Build(path,m);g.AddComponent<MeshRenderer>().sharedMaterial=new Material(new Shader{name="Library"});o=g;
        }
        return cache[key]=o;
    }
    static Mesh Build(string name,Model m)
    {
        var v=new Vector3[m.v.Length/3];for(int i=0;i<v.Length;i++)v[i]=new Vector3(m.v[i*3],m.v[i*3+1],m.v[i*3+2]);
        var q=new Mesh{name=name,vertices=v,triangles=m.t};q.RecalculateBounds();return q;
    }

    // ---------------------------------------------------------------- geometry
    sealed class Solid { public string name; public int layer; public bool ground; public Vector3[] v; public int[] t; public Bounds box; }
    static List<Solid> Solids()
    {
        var list=new List<Solid>();var cube=Take(GameObject.CreatePrimitive(PrimitiveType.Cube));
        foreach(var g in World.All)foreach(var c in g.parts)
        {
            Mesh m;Matrix4x4 w=g.transform.localToWorldMatrix;
            if(c is BoxCollider b){m=cube;w=w*Matrix4x4.TRS(b.center,Quaternion.identity,b.size);}
            else if(c is MeshCollider mc)m=mc.sharedMesh;else continue;
            var s=new Solid{name=g.name+"/"+m.name,layer=g.layer,v=m.vertices.Select(p=>w.MultiplyPoint3x4(p)).ToArray(),t=m.triangles};
            if(s.v.Length==0)continue;
            s.box=new Bounds(s.v[0],Vector3.zero);foreach(var p in s.v)s.box.Encapsulate(p);
            s.ground=s.box.size.x>60||s.box.size.z>60;list.Add(s);
        }
        return list;
    }
    static Mesh Take(GameObject g){var m=g.GetComponent<MeshFilter>().sharedMesh;World.All.Remove(g);return m;}
    static bool Slab(Bounds b,Vector3 o,Vector3 d)
    {
        float lo=0,hi=1;
        for(int k=0;k<3;k++)
        {
            float p=k==0?o.x:k==1?o.y:o.z,q=k==0?d.x:k==1?d.y:d.z,a=k==0?b.min.x:k==1?b.min.y:b.min.z,c=k==0?b.max.x:k==1?b.max.y:b.max.z;
            if(Math.Abs(q)<1e-9f){if(p<a||p>c)return false;continue;}
            float u=(a-p)/q,v=(c-p)/q;if(u>v)(u,v)=(v,u);lo=Math.Max(lo,u);hi=Math.Min(hi,v);if(lo>hi)return false;
        }
        return true;
    }
    static float Hit(Vector3 a,Vector3 e1,Vector3 e2,Vector3 o,Vector3 d)
    {
        var p=Vector3.Cross(d,e2);float det=Vector3.Dot(e1,p);if(Math.Abs(det)<1e-10f)return 9;
        var t=o-a;float u=Vector3.Dot(t,p)/det;if(u<0||u>1)return 9;var q=Vector3.Cross(t,e1);float v=Vector3.Dot(d,q)/det;if(v<0||u+v>1)return 9;
        return Vector3.Dot(e2,q)/det;
    }
    static Solid Ray(List<Solid> all,Vector3 a,Vector3 b,out float at)
    {
        at=1;Solid best=null;var d=b-a;
        foreach(var s in all)
        {
            if(s.layer==2||!Slab(s.box,a,d))continue;
            for(int i=0;i<s.t.Length;i+=3){var p=s.v[s.t[i]];float h=Hit(p,s.v[s.t[i+1]]-p,s.v[s.t[i+2]]-p,a,d);if(h>0&&h<at){at=h;best=s;}}
        }
        return best;
    }
    static float Distance(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
    {
        Vector3 ab=b-a,ac=c-a,n=Vector3.Cross(ab,ac);float nn=n.sqrMagnitude;
        if(nn>1e-12f){var q=p-n*(Vector3.Dot(p-a,n)/nn);if(Vector3.Dot(Vector3.Cross(ab,q-a),n)>=0&&Vector3.Dot(Vector3.Cross(c-b,q-b),n)>=0&&Vector3.Dot(Vector3.Cross(a-c,q-c),n)>=0)return(p-q).magnitude;}
        float E(Vector3 u,Vector3 v){var d=v-u;return(p-u-d*Mathf.Clamp01(Vector3.Dot(p-u,d)/Math.Max(1e-9f,d.sqrMagnitude))).magnitude;}
        return Math.Min(E(a,b),Math.Min(E(b,c),E(c,a)));
    }
    static (float,string) Clear(List<Solid> all,Vector3 foot)
    {
        float best=9;string who="";
        foreach(var s in all)
        {
            if(s.ground||s.name.StartsWith("Boundary")||s.box.SqrDistance(foot+Vector3.up)>4)continue;
            foreach(float h in new[]{.45f,1f,1.6f})for(int i=0;i<s.t.Length;i+=3){float d=Distance(foot+Vector3.up*h,s.v[s.t[i]],s.v[s.t[i+1]],s.v[s.t[i+2]]);if(d<best){best=d;who=s.name;}}
        }
        return (best,who);
    }

    // ---------------------------------------------------------------- runs
    sealed class Run { public WorldLayout layout; public List<Solid> solids; public LivingStage stage; public StageLand land; public Dictionary<string,Vector3> spots; public List<GameObject> all; }
    static Run Make(WorldTheme theme,int seed,bool old)
    {
        World.All.Clear();refuse=old;UnityEngine.Debug.Quiet=old;
        var root=new GameObject("World");var r=new Run();
        r.layout=WorldBuilder.Build(theme,seed,root.transform,false);WorldBuilder.ApplyAtmosphere(theme);
        refuse=false;UnityEngine.Debug.Quiet=false;
        r.stage=UnityEngine.Object.FindAnyObjectByType<LivingStage>();
        if(r.stage)r.land=(StageLand)typeof(LivingStage).GetField("land",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(r.stage);
        r.solids=Solids();r.all=World.All.ToList();r.spots=new();
        int k=0;
        foreach(var s in r.layout.soldiers)
        {
            var way=s.route??new[]{s.position};k++;
            for(int i=0;i<way.Length;i++)
            {
                Vector3 a=way[i],b=way[(i+1)%way.Length];int n=Math.Max(1,(int)(b-a).magnitude);
                for(int j=0;j<n;j++){var p=Vector3.Lerp(a,b,j/(float)n);if(r.land!=null&&r.land.Hill(p.x,p.z)<0)p.y=r.land.Surface(p.x,p.z);r.spots[$"asker{k}/{i}/{j}"]=p;}
            }
        }
        for(int i=0;i<r.layout.coverPoints.Count;i++)r.spots["siper"+i]=r.layout.coverPoints[i];
        return r;
    }
    static string Repo;
    static readonly JsonSerializerOptions Json=new(){NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals};
    static float[] M(Matrix4x4 m)=>new[]{m.a,m.b,m.c,m.d}.SelectMany(v=>new[]{v.x,v.y,v.z}).Select(f=>MathF.Round(f,4)).ToArray();

    static int Main(string[] a)
    {
        models=JsonSerializer.Deserialize<Dictionary<string,Model>>(File.ReadAllText(a[0]));string dir=a[1];Repo=Directory.GetCurrentDirectory();Resources.Loader=Load;
        PlayerPrefs.Quality=a.Length>2?int.Parse(a[2]):3;var theme=WorldTheme.Snow;const int seed=7;
        foreach(var c in new[]{1})LivingStageSmoke(theme);
        var o=Make(theme,seed,true);var clock=System.Diagnostics.Stopwatch.StartNew();var n=Make(theme,seed,false);
        Console.WriteLine($"Yeni harita {clock.ElapsedMilliseconds} ms · çarpışma {n.solids.Count} parça, {n.solids.Sum(s=>s.t.Length)/3} üçgen (eski {o.solids.Count}, {o.solids.Sum(s=>s.t.Length)/3})");
        if(o.stage||!n.stage)Fail("eski/yeni kurulum karıştı");

        // 1. Same random sequence, same places.
        string Old(string s)=>s.Contains("pine")?"Fir":s.StartsWith("rock")||s.StartsWith("stone")?"Crag":s.StartsWith("box")?"SnowCrate":s=="log_stack"?"Timber":"Campfire";
        var was=o.all.First(g=>g.name=="Props").transform.children.Select(t=>(Old(t.gameObject.name),t.position,t.localToWorldMatrix,t.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.y*t.localScale.y)).ToList();
        var now=((System.Collections.IEnumerable)typeof(LivingStage).GetField("placed",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(n.stage)).Cast<object>().Select(q=>{var t=q.GetType();return((string)t.GetField("key").GetValue(q),(Vector3)t.GetField("p").GetValue(q),(float)t.GetField("scale").GetValue(q));}).Where(q=>new[]{"Fir","Crag","SnowCrate","Timber","Campfire"}.Any(k=>q.Item1.StartsWith(k))).ToList();
        if(was.Count!=now.Count)Fail($"parça sayısı {was.Count} / {now.Count}");
        float shift=0;for(int i=0;i<Math.Min(was.Count,now.Count);i++){var d=was[i].Item2-now[i].Item2;d.y=0;shift=Math.Max(shift,d.magnitude);if(!now[i].Item1.StartsWith(was[i].Item1))Fail($"{i}: {was[i].Item1} yerine {now[i].Item1}");}
        if(shift>.001f)Fail("kayma "+shift);
        Console.WriteLine($"Yerleşim: {was.Count} parça aynı sırada, en büyük yatay kayma {shift:0.0000} m");
        if((o.layout.playerSpawn-n.layout.playerSpawn).magnitude>0||o.spots.Count!=n.spots.Count)Fail("başlangıç veya rota farkı");

        // 2. Ground.
        float low=9,high=-9,steep=0;foreach(var p in n.spots.Values){low=Math.Min(low,p.y);high=Math.Max(high,p.y);}
        float hill=0;for(float x=-30;x<=30;x+=.5f)for(float z=-28;z<=24;z+=.5f){float h=-6+12*MathF.Sqrt(Math.Max(0,1-x*x/1296-(z+2)*(z+2)/961));if(h>.8f)hill=Math.Max(hill,Math.Abs(h-n.land.Surface(x,z)));}
        for(float x=-158;x<=158;x+=2)for(float z=-108;z<=258;z+=2){if(n.land.Hill(x,z)>-1.5f)continue;float s=Math.Max(Math.Abs(n.land.Surface(x+1,z)-n.land.Surface(x-1,z)),Math.Abs(n.land.Surface(x,z+1)-n.land.Surface(x,z-1)))*.5f;steep=Math.Max(steep,s);}
        Console.WriteLine($"Zemin: rotalarda y {low:0.00}..{high:0.00} m, tepe farkı en çok {hill:0.00} m, oyun alanında en dik eğim {MathF.Atan(steep)*57.3f:0}°");
        if(high-low>.6f)Fail("rota zemini düz değil");if(hill>.35f)Fail("tepe biçimi değişti");if(MathF.Atan(steep)*57.3f>42)Fail("oyun alanında yürünemez eğim");

        // Trees, rocks and houses stay out of the ice; the old positions win, the stream has to go around.
        foreach(var q in now)if(q.Item1.StartsWith("Fir")||q.Item1.StartsWith("Crag")){float d=n.land.Stream(q.Item2.x,q.Item2.z);if(d<n.land.half+.3f)Fail($"derede: {q.Item1} {q.Item2} eksene {d:0.0} m");}

        // 3. Line of sight from the firing position.
        var eyes=new[]{new Vector3(0,7.7f,0),new Vector3(-2.5f,7.7f,2.2f),new Vector3(2.5f,7.7f,2.2f),new Vector3(0,7.05f,2.6f)};
        var keys=n.spots.Keys.ToArray();var res=new (int same,int lost,int won,string note)[keys.Length];
        Parallel.For(0,keys.Length,i=>
        {
            foreach(var e in eyes)foreach(float h in new[]{.5f,1f,1.6f})
            {
                bool s=Ray(o.solids,e,o.spots[keys[i]]+Vector3.up*h,out _)==null;var by=Ray(n.solids,e,n.spots[keys[i]]+Vector3.up*h,out _);bool t=by==null;
                if(s==t)res[i].same++;else if(s){res[i].lost++;res[i].note=by.name;}else res[i].won++;
            }
        });
        int same=res.Sum(r=>r.same),lost=res.Sum(r=>r.lost),won=res.Sum(r=>r.won),total=same+lost+won;
        Console.WriteLine($"Görüş: {total} ışın, aynı {same} (%{100f*same/total:0.0}), kapanan {lost}, açılan {won}");
        foreach(var g in res.Where(r=>r.lost>0).GroupBy(r=>r.note).OrderByDescending(g=>g.Sum(r=>r.lost)))Console.WriteLine($"   kapatan {g.Key}: {g.Sum(r=>r.lost)}");
        if(a.Contains("-v"))for(int i=0;i<keys.Length;i++)if(res[i].lost+res[i].won>0)Console.WriteLine($"   {keys[i]} {n.spots[keys[i]]} kapanan {res[i].lost} açılan {res[i].won} {res[i].note}");
        if(lost+won>total*.03f)Fail("görüş hatları %3'ten fazla değişti");

        // 4. Room to walk.
        var places=n.spots.ToDictionary(p=>p.Key,p=>(o.spots[p.Key],p.Value));
        places["başlangıç"]=(o.layout.playerSpawn,n.layout.playerSpawn);places["kaçış"]=(o.layout.extraction.Value,n.layout.extraction.Value);
        int tight=0;foreach(var (k,p) in places){var c=Clear(n.solids,p.Item2);var d=Clear(o.solids,p.Item1);if(c.Item1<.42f&&c.Item1<d.Item1-.02f){tight++;Console.WriteLine($"   dar: {k} {p.Item2} {c.Item1:0.00} m {c.Item2} (eski {d.Item1:0.00} m)");}}
        if(tight>0)Fail(tight+" nokta daraldı");else Console.WriteLine($"Açıklık: {places.Count} noktanın hepsinde asker kapsülüne yer var ya da eskisiyle aynı");
        // Every door: straight through the opening and out again.
        foreach(var h in ((System.Collections.IEnumerable)typeof(LivingStage).GetField("homes",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(n.stage)).Cast<object>())
        {
            var t=h.GetType();var place=(Matrix4x4)t.GetField("place").GetValue(h);var plan=(LivingPlans.Cabin)t.GetField("plan").GetValue(h);float d=9;string who="";
            foreach(float z in new[]{-1.6f,-1.2f,-.8f,-.4f,0,.4f,.9f}){var c=Clear(n.solids.Where(s=>!s.name.StartsWith("CabinDoor")).ToList(),place.MultiplyPoint3x4(new Vector3(0,.2f,-plan.d*.5f+z)));if(c.Item1<d)(d,who)=c;}
            if(d<.40f)Fail($"kapı dar {d:0.00} {who}");
        }

        // 5. What the cameras would draw.
        var cams=new (string,Vector3,Vector3,float)[]{("oyuncu",new(0,7.7f,0),new(0,2,139),60),("durbun",new(0,7.7f,0),new(0,2.2f,146),12),("koy",new(-3.5f,1.7f,113),new(3,3.2f,150),60),("dere",new(9,2.2f,63),new(-14,1.2f,82),60),("kus",new(-75,62,62),new(6,0,146),55),("ev",new(16.1f,1.75f,128.0f),new(12.5f,1.45f,124.2f),75),("vadi",new(-20,26,-70),new(10,16,130),60)};
        var info=new Dictionary<string,int>();foreach(string g in new[]{"Alpine","Street","Floor","Grove"})foreach(var (k,v) in JsonSerializer.Deserialize<Dictionary<string,int>>(File.ReadAllText($"{Repo}/ArtSource/LivingWorld/{g}.json")))info[k]=v;
        World.All.Clear();World.All.AddRange(n.all);
        var eye=new GameObject("Main Camera");var cam=eye.AddComponent<Camera>();Camera.main=cam;
        foreach(var (name,p,q,fov) in cams)
        {
            eye.transform.SetPositionAndRotation(p,Quaternion.LookRotation(q-p));cam.fieldOfView=fov;
            var draws=new List<(string,Matrix4x4)>();Graphics.Drawn=(m,w,_)=>draws.Add((m.name,w));Time.time+=1;
            n.stage.Call("Update");n.stage.Call("LateUpdate");
            long tri=draws.Sum(d=>(long)info[d.Item1]);Console.WriteLine($"Kamera {name,-7} {draws.Count,6} parça {tri/1000,6} bin üçgen · {draws.Select(d=>d.Item1).Distinct().Count()} çizim türü");
            if(tri>9_000_000)Fail(name+" çok ağır");
            foreach(var g in World.All)if(g.GetComponent<MeshRenderer>() is MeshRenderer r&&g.GetComponent<MeshFilter>().sharedMesh.name.Contains("_L"))draws.Add((g.GetComponent<MeshFilter>().sharedMesh.name,g.transform.localToWorldMatrix));
            File.WriteAllText($"{dir}/{name}.json",JsonSerializer.Serialize(new{cam=new{p=new[]{p.x,p.y,p.z},q=new[]{q.x,q.y,q.z},fov},items=draws.GroupBy(d=>d.Item1).ToDictionary(g=>g.Key,g=>g.Select(d=>M(d.Item2)).ToArray())}));
        }
        // 6. Files for the before and after pictures.
        var l=n.land;var mask=new float[l.H.Length*4];
        Parallel.For(0,l.Nz,j=>{for(int i=0;i<l.Nx;i++){int k=(i+j*l.Nx)*4;l.Paint(l.X[i],l.Z[j],out mask[k],out mask[k+1],out mask[k+2],out mask[k+3]);}});
        File.WriteAllText($"{dir}/land.json",JsonSerializer.Serialize(new{x=l.X,z=l.Z,h=l.H,mask}));
        var before=o.all.Where(g=>g.GetComponent<MeshRenderer>()!=null).Select(g=>{var m=g.GetComponent<MeshFilter>().sharedMesh;var r=g.GetComponent<MeshRenderer>();models.TryGetValue(m.name,out var lib);
            return new{m=m.name,w=M(g.transform.localToWorldMatrix),c=new[]{r.sharedMaterial.color.r,r.sharedMaterial.color.g,r.sharedMaterial.color.b},glow=r.sharedMaterial.glow.HasValue,tint=r.block?.colour is Color t?new[]{t.r,t.g,t.b}:null};}).ToArray();
        var shapes=o.all.Select(g=>g.GetComponent<MeshFilter>()?.sharedMesh).Where(m=>m is not null).Distinct().ToDictionary(m=>m.name,m=>new{v=m.vertices.SelectMany(p=>new[]{p.x,p.y,p.z}).ToArray(),m.triangles,c=models.TryGetValue(m.name,out var lib)?lib.c:null});
        File.WriteAllText($"{dir}/before.json",JsonSerializer.Serialize(new{items=before,shapes}));
        n.stage.Call("OnDestroy");
        // 7. If the new scenery breaks half way, the old map must still come up complete.
        broken=true;UnityEngine.Debug.Quiet=true;World.All.Clear();var home=new GameObject("World");var spare=WorldBuilder.Build(theme,seed,home.transform,false);broken=false;LivingStage.Refused=false;
        var solid=Solids();if(solid.Count!=o.solids.Count||spare.soldiers.Count!=o.layout.soldiers.Count||UnityEngine.Object.FindAnyObjectByType<LivingStage>())Fail($"yedek harita eksik: {solid.Count}/{o.solids.Count}");else Console.WriteLine("Yedek: yeni görünüm yarıda kalırsa eski harita eksiksiz kuruluyor");
        Console.WriteLine(bad==0?"TAMAM: 0 hata":$"{bad} HATA");return bad==0?0:1;
    }
    // The menu loads in the background first; walk through that path as well.
    static void LivingStageSmoke(WorldTheme t){var e=LivingStage.Prefetch(t);while(e.MoveNext()){}}
}
