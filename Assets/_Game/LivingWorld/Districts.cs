using UnityEngine;
using Operations;
using System.Collections.Generic;
using UnityEngine.Rendering;

public sealed partial class LivingRegion
{
    sealed class Home
    {
        public Vector3 p;
        public Item[] rooms;                  // one per furnished storey
        public LivingPlans.Plan plan;
        public LivingFixture[] glass;
        public GameObject contents;           // colliders only, everything visible is instanced
        public Transform door,sign;
        public bool open;
        public Light lamp,inside;
        public LivingFixture fuse;
    }
    readonly List<Home> homes=new();
    readonly List<Item> garden=new();
    readonly List<Vector3> streams=new();
    Vector3 fall;
    static Vector3 Position(Piece p)=>new Vector3(p.x,p.y,p.z);
    GameObject Node(string id,Vector3 p)
    {
        var g=new GameObject(id);
        g.transform.SetParent(transform,false);g.transform.position=p;
        return g;
    }
    GameObject Prop(string id,Vector3 p,bool visible=true,bool solid=false)
    {
        var root=Node(id,p);
        var b=models[id].lod[0];
        var obj=Node(id+" mesh",p);
        obj.transform.SetParent(root.transform,false);
        obj.transform.localPosition=b.basis.GetColumn(3);
        obj.transform.localRotation=b.basis.rotation;
        obj.transform.localScale=b.basis.lossyScale;
        if(visible)
        {
            obj.AddComponent<MeshFilter>().sharedMesh=b.mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=b.material;
        }
        if(solid)obj.AddComponent<MeshCollider>().sharedMesh=models[id].solid?models[id].solid:models[id].lod[2].mesh;
        return root;
    }
    static void Box(GameObject g,Vector3 c,Vector3 size)
    {
        var b=g.AddComponent<BoxCollider>();b.center=c;b.size=size;
    }
    Light Bulb(Transform parent,Vector3 local,float radius)
    {
        var lamp=Node("Amber",Vector3.zero);
        lamp.transform.SetParent(parent,false);lamp.transform.localPosition=local;
        var l=lamp.AddComponent<Light>();l.color=new Color(1,.58f,.26f);l.range=radius;
        l.intensity=3;l.shadows=LightShadows.None;l.enabled=false;
        return l;
    }
    void Settle()
    {
        var poles=new Dictionary<int,Vector3>();
        foreach(var b in w.buildings)
        {
            Vector3 p=P(b.cell);
            string id=w.House(b);
            buildings.Add(new Item(models[id],new Piece(id,p.x,p.y,p.z)));
            Prop(id,p,false,true);
            var interior=w.Interior(b);
            if(w.Room(b)=="")continue;
            if(id=="Depot"||id=="Mill"||id=="Power"||id=="Hangar")
                ModelLibrary.Spawn("Industrial/detail-tank",p+new Vector3(2.4f,0,5.56f),0,2.41f,ModelLibrary.Fit.Largest,transform);
            if(id=="Barn"||id=="Farm")
                ModelLibrary.Spawn("Survival/workbench",p+new Vector3(-2.71f,0,4.71f),180,1.78f,ModelLibrary.Fit.Largest,transform);
            var home=new Home{p=p,plan=LivingPlans.All[id],rooms=new Item[interior.Count]};homes.Add(home);
            for(int k=0;k<interior.Count;k++)
                home.rooms[k]=new Item(models[interior[k].room],new Piece(interior[k].room,p.x,p.y+Sill+Storey*interior[k].storey,p.z));
            if(home.plan.door)
            {
                var door=Prop("Door",p+new Vector3(-.94f,Sill,-3.51f));
                Box(door,new Vector3(.94f,1.31f,0),new Vector3(1.88f,2.38f,.14f));
                home.door=door.transform;
            }
            home.glass=new LivingFixture[home.plan.openings.Length];
            for(int k=0;k<home.glass.Length;k++)
            {
                var o=home.plan.openings[k];
                var glass=Node("Pane",p+o.p);glass.transform.rotation=Quaternion.Euler(0,o.yaw,0);
                Box(glass,Vector3.zero,new Vector3(o.w,o.h,.034f));
                home.glass[k]=glass.AddComponent<LivingFixture>();home.glass[k].type=LivingFixture.Kind.Glass;
            }
            home.inside=Bulb(transform,p+new Vector3(1.15f,2.52f,.1f),5.8f);
            foreach(var piece in w.Yard(b))
            {
                var point=Position(piece);
                switch(piece.key)
                {
                    case "Lamp":
                        var lamp=Prop(piece.key,point);lamp.transform.rotation=Quaternion.Euler(0,180,0);
                        Box(lamp,new Vector3(0,2.2f,0),new Vector3(.19f,4.4f,.19f));
                        Box(lamp,new Vector3(0,4.6f,.72f),new Vector3(.73f,.45f,.72f));
                        home.fuse=lamp.AddComponent<LivingFixture>();home.fuse.type=LivingFixture.Kind.Lamp;
                        home.lamp=Bulb(lamp.transform,new Vector3(0,4.23f,.72f),10);
                        break;
                    case "Barrel": case "Bin":
                        var loose=Prop(piece.key,point);
                        Box(loose,Vector3.up*.5f,new Vector3(.7f,1,.7f));
                        loose.AddComponent<LivingFixture>().type=LivingFixture.Kind.Loose;
                        break;
                    case "Sign": home.sign=Prop("Sign",point).transform;break;
                    default:
                        if(piece.key.StartsWith("Grass")||piece.key.StartsWith("Flower"))
                            garden.Add(new Item(models[piece.key],piece));
                        else buildings.Add(new Item(models[piece.key],piece));
                        if(piece.key=="Pole")
                        {
                            Vector3 high=point+Vector3.up*6;
                            if(poles.TryGetValue(b.town,out var other))Cable(other,high);
                            poles[b.town]=high;
                        }
                        if(piece.key=="Wreck")Box(Node("Wreck hit",point),Vector3.up*.78f,new Vector3(1.75f,1.56f,3.93f));
                        break;
                }
            }
        }
        for(int x=1;x<w.n;x++)
        {
            int i=w.Cell(x,w.spine[x]);if(!w.water[i])continue;
            var go=Prop("Bridge",P(i));
            go.transform.localScale=new Vector3(w.step/10.44f,1,1);
            foreach(float s in new[]{-1f,1f})Box(go,new Vector3(0,.5f,s*3.48f),new Vector3(10.44f,1,.35f));
        }
        foreach(var t in w.towns)
        {
            if(t.kind!=3 && t.kind!=6)continue;
            int i=t.cell+2-2*w.stride;
            if(w.Dry(i)&&w.road[i]==0){var p=P(i);buildings.Add(new Item(models["Tower"],new Piece("Tower",p.x,p.y,p.z)));}
        }
    }
    const float Sill=.14f,Storey=3.1f;      // must match F0 and FH in ArtSource/LivingWorld/village.py
    // Rooms, curtains and panes appear whenever the shell still has real openings, so a scope looks into lived-in houses.
    void Furnish(Vector3 pos,float zoom)
    {
        var glass=models["Pane"];var cloth=models["Curtain"];
        foreach(var h in homes)
        {
            float d=Vector3.Distance(h.p,pos)/zoom;
            int shell=ShellLevel(d);
            if(shell>1)continue;
            if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(h.p+Vector3.up*4,new Vector3(11,18,11))))continue;
            int level=d<15?0:d<42?1:2;
            foreach(var room in h.rooms)
            {
                // Cellars have no windows; they only matter to somebody close enough to walk down.
                if(room.p.y<h.p.y&&d>16)continue;
                room.e.lod[level].Add(room.matrix);
            }
            for(int k=0;k<h.glass.Length;k++)
            {
                var o=h.plan.openings[k];
                var turn=Quaternion.Euler(0,o.yaw,0);
                if(!h.glass[k].broken)glass.lod[0].Add(Matrix4x4.TRS(h.p+o.p,turn,new Vector3(o.w,o.h,1)));
                if(!o.cloth||tier==0&&d>30)continue;
                // Two gathered curtains hang behind the glass, always on the room's side.
                Vector3 inward=turn*Vector3.forward;
                if(Vector3.Dot(inward,o.p-Vector3.up*o.p.y)>0)inward=-inward;
                Vector3 across=turn*Vector3.right;
                float wide=o.w*.30f;
                foreach(int side in new[]{-1,1})
                {
                    Vector3 at=h.p+o.p+inward*.23f+across*(side*o.w*.40f-wide*.5f)-Vector3.up*(o.h*.5f+.10f);
                    cloth.lod[level].Add(Matrix4x4.TRS(at,turn,new Vector3(wide/1.1f,(o.h+.2f)/1.52f,1)));
                }
            }
        }
    }
    void Cable(Vector3 a,Vector3 b)
    {
        var line=Node("Distribution",a).AddComponent<LineRenderer>();
        line.sharedMaterial=WorldKit.Mat(new Color(.055f,.048f,.04f));
        line.startWidth=line.endWidth=.035f;line.positionCount=17;
        line.shadowCastingMode=ShadowCastingMode.Off;
        for(int i=0;i<=16;i++)
        {
            float u=i/16f;
            line.SetPosition(i,Vector3.Lerp(a,b,u)-Vector3.up*(4.6f*u*(1-u)));
        }
    }
    void Local(Vector3 p)
    {
        bool indoors=false;
        foreach(var h in homes)
        {
            Vector3 d=p-h.p;
            float r=d.sqrMagnitude;
            if(r<220 && Mathf.Abs(d.x)<3.88f && Mathf.Abs(d.z)<3.4f && d.y>(h.plan.cellar?-3.2f:-1) &&
                d.y<Storey*(h.plan.storeys+(h.plan.attic?1:0))+.4f)indoors=true;
            if(r<42*42 && !h.contents)
            {
                h.contents=Node("Furniture",h.p);
                foreach(var room in h.rooms)
                {
                    var hull=Node("Hull",Vector3.zero);var b=room.e.lod[0].basis;
                    hull.transform.SetParent(h.contents.transform,false);
                    hull.transform.position=room.p+(Vector3)b.GetColumn(3);
                    hull.transform.rotation=b.rotation;hull.transform.localScale=b.lossyScale;
                    hull.AddComponent<MeshCollider>().sharedMesh=room.e.solid;
                }
            }
            if(h.contents&&h.contents.activeSelf!=r<55*55)h.contents.SetActive(r<55*55);
            bool lit=climate && climate.dark && r<10000;
            h.lamp.enabled=lit&&!h.fuse.broken;h.inside.enabled=lit;
        }
        if(climate)climate.indoors=indoors;
    }
    void Doors(Vector3 p)
    {
        foreach(var h in homes)
        {
            if((h.p-p).sqrMagnitude>900)continue;
            if(h.sign)h.sign.localRotation=Quaternion.Euler(0,Mathf.Sin(Time.time*1.9f)*Mathf.Min(11,2+Wind.Speed),0);
            if(!h.door)continue;
            if((h.door.position+Vector3.right*.94f-p).sqrMagnitude<7.84f && Input.GetKeyDown(KeyCode.K))h.open=!h.open;
            h.door.localRotation=Quaternion.RotateTowards(h.door.localRotation,Quaternion.Euler(0,h.open?-98:0,0),Time.deltaTime*148);
        }
    }
    readonly List<Vector4> stones=new();
    readonly Vector4[] nearStones=new Vector4[16];
    void Water()
    {
        if(w.cfg.v[7]==0)return;
        var v=new List<Vector3>();var tris=new List<int>();var data=new List<Color>();var uv=new List<Vector2>();
        void Quad(int a,int b,int c,int d){tris.Add(a);tris.Add(b);tris.Add(c);tris.Add(c);tris.Add(b);tris.Add(d);}
        int Vertex(Vector3 p,Color c,Vector2 t){v.Add(p);data.Add(c);uv.Add(t);return v.Count-1;}
        Vector3 Sea(int i){var p=P(i);p.y=w.Sea(w.Z(i))*.01f;return p;}
        // The channel's centre line gives the current; open water (sea, wide lakes) hardly moves.
        var middle=new float[w.n+1];var wide=new int[w.n+1];
        for(int z=0;z<=w.n;z++)
        {
            float sum=0;int count=0;
            for(int x=0;x<=w.n;x++)if(w.water[w.Cell(x,z)]){sum+=x;count++;}
            wide[z]=count;middle[z]=count>0?sum/count:-1;
        }
        Color Flow(int x,int z)
        {
            int a=Mathf.Max(0,z-1),b=Mathf.Min(w.n,z+1);
            float bend=middle[a]>=0&&middle[b]>=0?(middle[b]-middle[a])/(b-a):0;
            var d=new Vector2(Mathf.Clamp(bend,-2,2),1).normalized*(w.Sea(b)<=w.Sea(a)?1:-1);
            float speed=Mathf.Clamp01(4.5f/Mathf.Max(1,wide[z]))*(wide[z]>w.n/7?.18f:1);
            // Water runs fastest in the middle and drags along the banks.
            speed*=Mathf.Lerp(1,.45f,Mathf.Clamp01(Mathf.Abs(x-middle[z])/Mathf.Max(1,wide[z]*.5f)));
            return new Color(d.x*speed*.5f+.5f,d.y*speed*.5f+.5f,0,speed>.7f?.22f:0);
        }
        var shared=new Dictionary<int,int>();
        int Corner(int x,int z)
        {
            int i=w.Cell(x,z);
            if(!shared.TryGetValue(i,out int k))shared[i]=k=Vertex(Sea(i),Flow(x,z),Vector2.zero);
            return k;
        }
        for(int z=0;z<w.n;z++)for(int x=0;x<w.n;x++)
        {
            int i=w.Cell(x,z);
            if(!w.water[i]&&!w.water[i+1]&&!w.water[i+w.stride]&&!w.water[i+w.stride+1])continue;
            Quad(Corner(x,z),Corner(x,z+1),Corner(x+1,z),Corner(x+1,z+1));
            if(!w.water[i]||w.road[i]!=0)continue;
            if(x%2==0 && z%3==0)streams.Add(Sea(i));
            Boulders(i,Sea(i));
        }
        Cascade();
        if(v.Count==0)return;
        var m=new Mesh{name="Watershed",indexFormat=IndexFormat.UInt32};ownMeshes.Add(m);
        m.SetVertices(v);m.SetColors(data);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateBounds();
        var surface=Node("River",Vector3.zero);surface.AddComponent<MeshFilter>().sharedMesh=m;
        waterMat=NewMat("Current");waterMat.SetFloat("_Tier",tier);waterMat.SetTexture("_Ripple",Resources.Load<Texture2D>(Pref+"Ripple"));
        var renderer=surface.AddComponent<MeshRenderer>();renderer.sharedMaterial=waterMat;renderer.shadowCastingMode=ShadowCastingMode.Off;

        // Half drowned boulders. The shader bends the current around the ones near the camera.
        void Boulders(int i,Vector3 at)
        {
            var r=w.Stream(StreamId.DetailsSeed,-3000000-i);
            if(r.Pick(100)>=34||wide[w.Z(i)]>w.n/7)return;
            for(int k=r.Pick(3);k>=0;k--)
            {
                float size=.8f+r.Pick(120)*.01f;
                var p=at+new Vector3((r.Pick(100)-50)*.008f*w.step,0,(r.Pick(100)-50)*.008f*w.step);
                p.y=w.Surface(p.x,p.z);
                // The bed lies 1.1 m below the surface; only stones that break it matter to the flow.
                p.y=Mathf.Max(p.y,at.y-1.1f)-.12f*size;
                string id="Rock"+r.Pick(20);float yaw=r.Pick(360);
                buildings.Add(new Item(models[id],new Piece(id,p.x,p.y,p.z,yaw,size*1.5f)));
                var hit=Node("River stone",p);hit.transform.rotation=Quaternion.Euler(0,yaw,0);
                Box(hit,Vector3.up*.45f*size,new Vector3(1.5f,1.1f,1.2f)*size);
                stones.Add(new Vector4(p.x,at.y,p.z,.72f*size));
            }
        }
        // The route and its rocks come from the seed (Land.Falls); this only turns them into a surface.
        void Cascade()
        {
            var route=w.Falls(out float lane,out var rocks);
            if(route.Count==0)return;
            const float half=1.5f;int last=-1;bool wasFall=true;float tallest=0;
            void Row(float x,float y,Color c,float u,bool sheet,float wide)
            {
                int first=v.Count;
                for(int j=0;j<=10;j++)
                {
                    float s=j*.1f;
                    Vertex(new Vector3(x+(sheet?.10f*Mathf.Sin(s*17)*Mathf.Min(1,u):0),y,lane+(s*2-1)*half*wide),c,new Vector2(s,u));
                }
                if(last>=0)for(int j=0;j<10;j++)Quad(last+j,last+j+1,first+j,first+j+1);
                last=first;
            }
            for(int k=0;k<route.Count;k++)
            {
                var a=route[k];float way=Mathf.Sign(a.x1-a.x0);
                bool after=k>0&&route[k-1].fall,before=k+1<route.Count&&route[k+1].fall;
                if(a.fall)
                {
                    last=-1;float drop=a.y0-a.y1;int rows=Mathf.Clamp(Mathf.CeilToInt(drop*3),6,30);
                    for(int j=0;j<=rows;j++)
                    {
                        float d=drop*j/rows;
                        Row(a.x0+way*Land.Throw*Mathf.Sqrt(d),a.y0-d,new Color(1,.5f,1,1),d,true,1+.12f*d/drop);
                    }
                    if(drop>tallest){tallest=drop;fall=new Vector3(a.x1,a.y1,lane);}
                    if(drop>2)Mist(new Vector3(a.x1,a.y1,lane),drop);
                }
                else
                {
                    if(last<0||wasFall){last=-1;Row(a.x0-(after?way*.8f:0),a.y0,new Color(1,.5f,0,after?1:.4f),0,false,after?1.3f:1);}
                    Row(a.x1,a.y1,new Color(1,.5f,0,before?.9f:.45f),0,false,1);
                }
                wasFall=a.fall;
            }
            foreach(var p in rocks)
            {
                var item=new Item(models[p.key],p);buildings.Add(item);
                var hit=Node("Ledge",new Vector3(p.x,p.y,p.z));hit.transform.rotation=Quaternion.Euler(0,p.yaw,0);
                Box(hit,Vector3.up*.42f*p.size,new Vector3(1.1f,.8f,1f)*p.size);
            }
        }
    }
    void Mist(Vector3 at,float height)
    {
        if(tier==0)return;
        var go=Node("Spray",at);var p=go.AddComponent<ParticleSystem>();
        var main=p.main;main.startLifetime=1.9f;main.startSpeed=.9f;main.startSize=new ParticleSystem.MinMaxCurve(.7f,1.7f);
        main.maxParticles=90;main.gravityModifier=.05f;main.startColor=new Color(.86f,.92f,.95f,.10f);
        var e=p.emission;e.rateOverTime=12*Mathf.Clamp(height,2,6)/3;
        var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(.8f,.2f,2.6f);shape.rotation=new Vector3(-90,0,0);
        var fade=p.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.25f),new GradientAlphaKey(0,1)});
        fade.color=g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial=SoftParticle();
    }
    // Same soft sprite that the weather already uses.
    Material SoftParticle()
    {
        var probe=WeatherFX.Create(WeatherFX.Kind.Dust,transform);
        var m=probe.GetComponentInChildren<ParticleSystemRenderer>().sharedMaterial;
        Destroy(probe.gameObject);return m;
    }
    void NearStones(Vector3 p)
    {
        if(stones.Count==0)return;
        stones.Sort((a,b)=>((a.x-p.x)*(a.x-p.x)+(a.z-p.z)*(a.z-p.z)).CompareTo((b.x-p.x)*(b.x-p.x)+(b.z-p.z)*(b.z-p.z)));
        for(int k=0;k<16;k++)nearStones[k]=k<stones.Count?stones[k]:Vector4.zero;
        Shader.SetGlobalVectorArray("_LWStone",nearStones);
    }
}
