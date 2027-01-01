using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Operations;

// Living World look for a hand-made story map. WorldBuilder stays the single source of the layout:
// it calls the same helpers with the same random numbers, and WorldKit hands the results over to this class.
// Nothing is built before Raise, because the ground needs to know where the houses are.
public sealed class LivingStage : LivingScenery
{
    static readonly string[] Files={"Alpine","Street","Floor","Grove"};
    static LivingStage current;
    public static bool Refused;      // set after a failed build; the old scenery stays for the rest of the session
    public static bool Supports(WorldTheme theme)=>theme==WorldTheme.Snow;

    struct Placed { public string key; public Vector3 p; public float yaw,scale; public bool solid; }
    sealed class Home
    {
        public LivingPlans.Cabin plan;
        public Vector3 p;
        public float yaw;
        public Matrix4x4 place,sill;
        public Entry shell,room;
        public LivingFixture[] glass;
        public GameObject contents;
        public Transform door;
        public bool open;
        public Light lamp;
    }
    sealed class Patch
    {
        public Bounds bounds;
        public bool floor,any;
        public readonly List<Item> items=new();
        public void Add(Item i,float margin)
        {
            if(!any){bounds=new Bounds(i.p,Vector3.zero);any=true;}
            else bounds.Encapsulate(i.p);
            items.Add(i);reach=Mathf.Max(reach,margin);
        }
        public float reach;
    }
    readonly List<Placed> placed=new();
    readonly List<Home> homes=new();
    readonly List<Vector3> fires=new();
    readonly Dictionary<int,Patch> patches=new();
    readonly HashSet<string> cabins=new();
    StageLand land;
    GameObject marker;
    Material sky,oldSky,puff;
    WeatherFX snowfall;
    float flakes=-1;
    const float Sill=.14f;           // F0 in ArtSource/LivingWorld/alpine.py

    // Main menu: load in the background so that switching the preview does not stall.
    public static IEnumerator Prefetch(WorldTheme theme)
    {
        if(!Supports(theme))yield break;
        var wait=new List<ResourceRequest>();
        foreach(string f in Files)wait.Add(Resources.LoadAsync<GameObject>(Pref+f));
        foreach(string f in new[]{"Leaf_C","Leaf_N","Card_C","Card_N","Frost_C","Frost_N"})wait.Add(Resources.LoadAsync<Texture2D>(Pref+f));
        foreach(string f in LivingPlans.Skins){wait.Add(Resources.LoadAsync<Texture2D>(Pref+"Skin/"+f+"_C"));wait.Add(Resources.LoadAsync<Texture2D>(Pref+"Skin/"+f+"_N"));}
        foreach(var w in wait)while(!w.isDone)yield return null;
    }
    // Null means that the caller builds its old scenery.
    public static LivingStage Create(WorldTheme theme,int seed,Transform root)
    {
        if(Refused||!Supports(theme))return null;
        var go=new GameObject("Living stage");go.transform.SetParent(root,false);
        var s=go.AddComponent<LivingStage>();
        try
        {
            s.tier=LivingRegion.Quality;s.land=StageLand.SnowValley(seed);s.Load();
            s.marker=new GameObject("Placed by the living stage");s.marker.transform.SetParent(go.transform,false);
            return current=s;
        }
        catch(Exception ex)
        {
            Debug.LogError("Living stage assets missing, using the original scenery. "+ex);
            s.enabled=false;Destroy(go);return null;
        }
    }
    void Load()
    {
        Skins();
        // Biome 1 keeps the authored straw colours of the undergrowth; the snow comes from _LWAir.
        Material main=Skin(0,1),cloth=Skin(2,1),flora=Skin(6,1),firs=Skin(6,1,"Frost"),pane=NewMat("Pane");
        Read("Alpine",id=>id.StartsWith("Fir")?firs:main);
        Read("Street",id=>id=="Curtain"?cloth:id=="Pane"?pane:null);
        Read("Floor",id=>flora);
        Read("Grove",id=>id.StartsWith("Tree")||id.StartsWith("Rock")?null:flora);
        Complete();
        foreach(string id in LivingPlans.Alpine.Keys)
            if(!models.TryGetValue(id,out var a)||!a.solid||!models.TryGetValue("In"+id,out var b)||!b.solid)throw new InvalidOperationException("Cabin "+id);
        foreach(string id in new[]{"Fir5","Crag5","SnowCrate","Timber","Pen","PenEnd","Campfire","Mast","SandWall","CabinDoor","Sled","Guide","Plankway"})
            if(!models.ContainsKey(id))throw new InvalidOperationException("Model "+id);
        if(!Resources.Load<Shader>(Pref+"Horizon"))throw new InvalidOperationException("Sky");
    }

    // ------------------------------------------------------------------ called by WorldKit while the layout runs
    public void Put(string key,Vector3 p,float yaw,float scale=1,bool solid=true)=>placed.Add(new Placed{key=key,p=p,yaw=yaw,scale=scale,solid=solid});
    static readonly string[] Pines={"tree_pineTallA","tree_pineTallB","tree_pineTallC","tree_pineTallD","tree_pineRoundA","tree_pineRoundC"};
    static readonly float[] FirHeight={12.4f,10.8f,13.6f,9.4f,11.6f,12.9f};      // FIR in alpine.py
    // Takes over one of the old library models. Returns a marker so that the caller does not build its own fallback.
    public GameObject Take(string path,Vector3 p,float yaw,float size,ModelLibrary.Fit fit,bool solid)
    {
        string name=path.Substring(path.IndexOf('/')+1);
        int k=Array.IndexOf(Pines,name);
        if(k>=0)Put("Fir"+k,p,yaw,size/FirHeight[k],solid);
        else if(name.StartsWith("rock_large"))Put("Crag"+(name[name.Length-1]-'A')%6,p,yaw,size,solid);
        else if(name.StartsWith("stone_large"))Put("Crag"+(3+(name[name.Length-1]-'A')%3),p,yaw,size,solid);
        else if(name=="log_stack")Put("Timber",p,yaw,size/2.2f,solid);
        else if(name=="campfire_logs"){Put("Campfire",p,yaw,1,false);fires.Add(p);}
        else if(name=="box"||name=="box-large")Put("SnowCrate",p,yaw,size,solid);
        else return null;
        return marker;
    }
    public bool House(Vector3 p,Vector3 size,float yaw)
    {
        foreach(var c in LivingPlans.Alpine)
        {
            if(cabins.Contains(c.Key)||Mathf.Abs(c.Value.w-size.x)+Mathf.Abs(c.Value.h-size.y)+Mathf.Abs(c.Value.d-size.z)>.01f)continue;
            cabins.Add(c.Key);
            homes.Add(new Home{plan=c.Value,p=p,yaw=yaw,shell=models[c.Key],room=models["In"+c.Key]});
            land.pads.Add(new StageLand.Pad(p.x,p.z,yaw,size.x,size.z));
            return true;
        }
        return false;
    }
    public void Fence(Vector3 from,Vector3 to)
    {
        Vector3 d=to-from;d.y=0;float length=d.magnitude;int n=Mathf.Max(1,Mathf.RoundToInt(length/2.8f));
        float yaw=Mathf.Atan2(-d.z,d.x)*Mathf.Rad2Deg;
        for(int k=0;k<n;k++)Put("Pen",Vector3.Lerp(from,to,(k+.5f)/n),yaw,length/n/2.8f,false);
        Put("PenEnd",to,yaw,1,false);
    }
    public void Sandbags(Vector3 mid,float yaw)=>Put("SandWall",mid,yaw-90,1,false);

    // ------------------------------------------------------------------ after the layout
    public void Raise(WorldLayout layout)
    {
        land.Grid();
        Terrain();
        foreach(var h in homes)Settle(h);
        Extras();
        foreach(var a in placed)
        {
            // Things on the hill carry their own height; everything else was laid out on a flat y=0.
            Vector3 p=a.p;if(land.Hill(p.x,p.z)<0)p.y+=land.Surface(p.x,p.z);
            var e=models[a.key];
            Plant(new Item(e,new Piece(a.key,p.x,p.y,p.z,a.yaw,a.scale)),false,a.key.StartsWith("Fir")?8:3);
            if(a.solid&&e.solid)Hull(e,transform,p,a.yaw,a.scale);
        }
        foreach(var p in land.Forest(new[]{34,52,72,90}[tier]))Plant(new Item(models[p.key],p),false,8);
        foreach(var p in land.Scrub(new[]{25,50,80,100}[tier]))
        {
            bool grass=p.key.StartsWith("Grass")||p.key=="Twig";
            Plant(new Item(models[p.key],p),grass,2);
        }
        foreach(var p in fires)Fire(p+Vector3.up*land.Surface(p.x,p.z));
        // Routes and cover keep their x and z; only their height follows the ground.
        Vector3 Lay(Vector3 p){if(land.Hill(p.x,p.z)<0)p.y+=land.Surface(p.x,p.z);return p;}
        foreach(var s in layout.soldiers)
        {
            s.position=Lay(s.position);
            if(s.route!=null)for(int k=0;k<s.route.Length;k++)s.route[k]=Lay(s.route[k]);
        }
        for(int k=0;k<layout.coverPoints.Count;k++)layout.coverPoints[k]=Lay(layout.coverPoints[k]);
        if(layout.extraction.HasValue)layout.extraction=Lay(layout.extraction.Value);
    }
    // Decoration that the old map did not have. Kept away from routes, cover points and the line of sight.
    void Extras()
    {
        Put("Sled",new Vector3(20.6f,0,122.6f),35);
        Put("Guide",new Vector3(-11.2f,0,113.4f),0);
        // The path from the hill to the village crosses the frozen stream here.
        Put("Plankway",new Vector3(-.4f,0,72.4f),-4);
    }
    void Plant(Item item,bool floor,float margin)
    {
        int size=floor?24:48,key=(Mathf.FloorToInt(item.p.x/size)+500)*2000+(Mathf.FloorToInt(item.p.z/size)+500)*2+(floor?1:0);
        if(!patches.TryGetValue(key,out var patch))patches[key]=patch=new Patch{floor=floor};
        patch.Add(item,margin*Mathf.Max(1,item.scale));
    }
    void Terrain()
    {
        int nx=land.Nx,nz=land.Nz;
        var soil=NewMat("Terrain");Dress(soil,1);
        soil.SetVector("_Cast",new Vector4(1,3,4,6));soil.SetVector("_Road",new Vector4(12,11,0,0));soil.SetFloat("_Frozen",1);
        var v=new Vector3[nx*nz];var n=new Vector3[nx*nz];var c=new Color[nx*nz];
        System.Threading.Tasks.Parallel.For(0,nz,j=>
        {
            for(int i=0;i<nx;i++)
            {
                int k=i+j*nx;float x=land.X[i],z=land.Z[j];
                v[k]=new Vector3(x,land.H[k],z);
                land.Normal(i,j,out float a,out float b,out float d);n[k]=new Vector3(a,b,d);
                land.Paint(x,z,out float road,out float litter,out float moist,out float ice);c[k]=new Color(road,litter,moist,ice);
            }
        });
        // Same diagonal as StageLand.Surface.
        int[] Quads(int x0,int x1,int z0,int z1,int wide,int ox,int oz)
        {
            var t=new int[(x1-x0)*(z1-z0)*6];int k=0;
            for(int j=z0;j<z1;j++)for(int i=x0;i<x1;i++)
            {
                int a=(i-ox)+(j-oz)*wide;
                t[k++]=a;t[k++]=a+wide;t[k++]=a+1;t[k++]=a+1;t[k++]=a+wide;t[k++]=a+wide+1;
            }
            return t;
        }
        // One collider for everything: tactics ignores colliders wider than 60 m when it looks for cover.
        var solid=new Mesh{name="Valley floor",indexFormat=IndexFormat.UInt32};ownMeshes.Add(solid);
        solid.vertices=v;solid.triangles=Quads(0,nx-1,0,nz-1,nx,0,0);solid.RecalculateBounds();
        var ground=Node("Ground",Vector3.zero);ground.AddComponent<MeshCollider>().sharedMesh=solid;
        const int step=36;
        for(int z=0;z<nz-1;z+=step)for(int x=0;x<nx-1;x+=step)
        {
            int x1=Mathf.Min(nx-1,x+step),z1=Mathf.Min(nz-1,z+step),wide=x1-x+1,tall=z1-z+1;
            var a=new Vector3[wide*tall];var b=new Vector3[wide*tall];var d=new Color[wide*tall];
            for(int j=0;j<tall;j++)
            {
                Array.Copy(v,x+(z+j)*nx,a,j*wide,wide);Array.Copy(n,x+(z+j)*nx,b,j*wide,wide);Array.Copy(c,x+(z+j)*nx,d,j*wide,wide);
            }
            var m=new Mesh{name="Valley "+x+" "+z};ownMeshes.Add(m);
            m.vertices=a;m.normals=b;m.colors=d;m.triangles=Quads(x,x1,z,z1,wide,x,z);m.RecalculateBounds();
            var go=Node("Snowfield",Vector3.zero);go.AddComponent<MeshFilter>().sharedMesh=m;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=soil;
            bool far=land.Outside(land.X[x],land.Z[z])>40&&land.Outside(land.X[x1],land.Z[z1])>40;
            if(far)r.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
    void Settle(Home h)
    {
        var turn=Quaternion.Euler(0,h.yaw,0);
        h.place=Matrix4x4.TRS(h.p,turn,Vector3.one);h.sill=Matrix4x4.TRS(h.p+Vector3.up*Sill,turn,Vector3.one);
        Hull(h.shell,transform,h.p,h.yaw,1);
        var door=Prop("CabinDoor",h.place.MultiplyPoint3x4(new Vector3(-.505f,Sill,-h.plan.d*.5f+.12f)));
        door.transform.rotation=turn;
        Box(door,new Vector3(.505f,1.02f,0),new Vector3(1.01f,2.04f,.09f));
        h.door=door.transform;
        h.glass=new LivingFixture[h.plan.openings.Length];
        for(int k=0;k<h.glass.Length;k++)
        {
            var o=h.plan.openings[k];
            var g=Node("Pane",h.place.MultiplyPoint3x4(o.p));g.transform.rotation=turn*Quaternion.Euler(0,o.yaw,0);
            Box(g,Vector3.zero,new Vector3(o.w,o.h,.034f));
            h.glass[k]=g.AddComponent<LivingFixture>();h.glass[k].type=LivingFixture.Kind.Glass;
        }
        h.lamp=Bulb(transform,h.place.MultiplyPoint3x4(new Vector3(0,2.25f,.1f)),Mathf.Max(h.plan.w,h.plan.d)*.62f);
        h.lamp.intensity=3.2f;h.lamp.enabled=true;
        Smoke(h.place.MultiplyPoint3x4(h.plan.chimney),.55f,4.5f,3.2f,new Color(.72f,.74f,.78f,.20f));
    }

    // ------------------------------------------------------------------ smoke and fire
    ParticleSystem Smoke(Vector3 at,float size,float life,float rate,Color tint)
    {
        if(tier==0)return null;
        if(!puff)puff=SoftParticle();
        var go=Node("Smoke",at);var p=go.AddComponent<ParticleSystem>();
        var main=p.main;main.startLifetime=life;main.startSpeed=.9f;main.startSize=new ParticleSystem.MinMaxCurve(size*.7f,size*1.3f);
        main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
        main.maxParticles=60;main.startColor=tint;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var e=p.emission;e.rateOverTime=rate;
        var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=7;shape.radius=.08f;shape.rotation=new Vector3(-90,0,0);
        var grow=p.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.45f),new Keyframe(1,2.6f)));
        var drift=p.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;
        var wind=Vector3.ClampMagnitude(Wind.Current,3)*.35f;
        drift.x=new ParticleSystem.MinMaxCurve(wind.x);drift.y=new ParticleSystem.MinMaxCurve(.25f);drift.z=new ParticleSystem.MinMaxCurve(wind.z);
        var fade=p.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});
        fade.color=g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial=puff;
        return p;
    }
    void Fire(Vector3 at)
    {
        Smoke(at+Vector3.up*.7f,.5f,3.6f,4,new Color(.42f,.42f,.44f,.22f));
        var flame=Smoke(at+Vector3.up*.16f,.34f,.55f,26,new Color(1,.46f,.10f,.75f));
        if(!flame)return;
        var shape=flame.shape;shape.radius=.22f;
        var size=flame.sizeOverLifetime;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.8f),new Keyframe(1,.15f)));
    }

    // ------------------------------------------------------------------ light and air
    // Replaces the sky and tunes the light that WorldBuilder has just set. Does nothing on maps without a stage.
    public static void Atmosphere(WorldTheme theme)
    {
        if(!current||!current.enabled||!Supports(theme))return;
        current.Relight();
    }
    void Relight()
    {
        Light sun=RenderSettings.sun;
        if(sun){sun.color=new Color(1,.93f,.84f);sun.intensity=.95f;}
        RenderSettings.fogColor=new Color(.76f,.81f,.88f);
        RenderSettings.fogDensity=.0042f;
        RenderSettings.ambientSkyColor=new Color(.60f,.68f,.80f);
        RenderSettings.ambientEquatorColor=new Color(.50f,.55f,.63f);
        RenderSettings.ambientGroundColor=new Color(.42f,.45f,.51f);
        if(!sky){oldSky=RenderSettings.skybox;sky=new Material(Resources.Load<Shader>(Pref+"Horizon")){name="Sky_Stage"};}
        RenderSettings.skybox=sky;
        Air();
        DynamicGI.UpdateEnvironment();
    }
    void Air()
    {
        Light sun=RenderSettings.sun;Vector3 l=sun?-sun.transform.forward:Vector3.up,p=cam?cam.transform.position:Vector3.zero;
        Shader.SetGlobalVector("_LWSun",new Vector4(l.x,l.y,l.z,1));
        Shader.SetGlobalVector("_LWAir",new Vector4(0,.62f,.75f,0));
        Shader.SetGlobalVector("_LWEye",new Vector4(p.x,p.y,p.z,1));
        Shader.SetGlobalVector("_LWWind",Wind.Current);
    }
    // True under a cabin roof. The walls are hollow now, so soldiers must not mistake a room for the back of a house.
    public static bool Indoors(Vector3 p)
    {
        if(!current)return false;
        foreach(var h in current.homes)if(Inside(h,p,0))return true;
        return false;
    }
    static bool Inside(Home h,Vector3 p,float margin)
    {
        Vector3 q=Quaternion.Euler(0,-h.yaw,0)*(p-h.p);
        return Mathf.Abs(q.x)<h.plan.w*.5f+margin&&Mathf.Abs(q.z)<h.plan.d*.5f+margin&&q.y>-1&&q.y<h.plan.h+2;
    }

    // ------------------------------------------------------------------ every frame
    float next;
    void Local(Vector3 p)
    {
        bool indoors=false;
        foreach(var h in homes)
        {
            float r=(p-h.p).sqrMagnitude;
            if(r<200&&Inside(h,p,-.2f))indoors=true;
            if(r<42*42&&!h.contents)
            {
                h.contents=Node("Furniture",h.p);
                Hull(h.room,h.contents.transform,h.p+Vector3.up*Sill,h.yaw,1);
            }
            if(h.contents&&h.contents.activeSelf!=r<55*55)h.contents.SetActive(r<55*55);
        }
        if(!snowfall){snowfall=FindAnyObjectByType<WeatherFX>();flakes=-1;if(snowfall&&snowfall.kind!=WeatherFX.Kind.Snow)snowfall=null;}
        if(!snowfall||!snowfall.TryGetComponent(out ParticleSystem s))return;
        var e=s.emission;if(flakes<0)flakes=e.rateOverTime.constant;
        e.rateOverTime=indoors?0:flakes;
    }
    void Update()
    {
        if(!cam){cam=Camera.main;if(!cam)return;eye=cam.transform;}
        if(GameTime.Paused)return;
        Vector3 p=eye.position;
        if(Time.time>=next){next=Time.time+.15f;Local(p);}
        foreach(var h in homes)
        {
            if((h.p-p).sqrMagnitude>900)continue;
            if((h.door.position+h.door.right*.5f-p).sqrMagnitude<6&&Input.GetKeyDown(KeyCode.K))h.open=!h.open;
            h.door.localRotation=Quaternion.RotateTowards(h.door.localRotation,Quaternion.Euler(0,h.yaw+(h.open?-98:0),0),Time.deltaTime*148);
        }
    }
    void LateUpdate()
    {
        if(!cam)return;
        Air();
        float zoom=Look(out Vector3 pos),near=new[]{32,54,86,126}[tier]*Mathf.Min(zoom,4),far=new[]{420,600,900,1300}[tier]*zoom;
        foreach(var patch in patches.Values)
        {
            var box=patch.bounds;box.Expand(new Vector3(patch.reach,patch.reach*4,patch.reach));
            float limit=patch.floor?near:far;
            if(box.SqrDistance(pos)>limit*limit||!GeometryUtility.TestPlanesAABB(planes,box))continue;
            foreach(var a in patch.items)
            {
                float d=Vector3.Distance(a.p,pos);
                if(d<limit)a.e.lod[DetailLevel(d,zoom,patch.floor)].Add(a.matrix);
            }
        }
        foreach(var h in homes)
        {
            float d=Vector3.Distance(h.p,pos)/zoom;
            if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(h.p+Vector3.up*3.5f,new Vector3(17,12,17))))continue;
            int shell=ShellLevel(d);h.shell.lod[shell].Add(h.place);
            if(shell>1)continue;
            int level=d<15?0:d<42?1:2;
            h.room.lod[level].Add(h.sill);
            for(int k=0;k<h.glass.Length;k++)Window(h.place,h.plan.openings[k],h.glass[k].broken,level,tier>0||d<=30);
        }
        foreach(var b in batches)b.Flush();
    }
    void OnDestroy()
    {
        if(current==this)current=null;
        if(sky){if(RenderSettings.skybox==sky)RenderSettings.skybox=oldSky;Destroy(sky);}
        Dispose();
    }
}
