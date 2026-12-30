using System;
using System.Collections.Generic;
using UnityEngine;
using Operations;

public sealed class OperationTerrain : MonoBehaviour
{
    public static readonly string[] Palette={"63794E","997042","CCD4D6","C69963","A86040","6A7163","689579","9E9A54","797D70"};
    public static readonly string[] Stone={"656356","67554A","717984","AE8153","89402D","525651","7B837D","776952","6B6862"};
    static readonly string[] Species={"tree_oak","tree_default","tree_pineTallB","cactus_tall","cactus_short","tree_pineRoundA","tree_palmTall","tree_oak","plant_bushLarge"};
    static readonly string[] Assets={"Cottage","PostOffice","Granary","Foundry","Store","Station","Barracks","Cave","Cave","Chapel","Mill"};
    public static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
    public static Vector3 Point(Land w,int i) => new Vector3(w.X(i)*w.step-w.cfg.Size*.5f,w.height[i]*.01f,w.Z(i)*w.step-w.cfg.Size*.5f);
    public Vector3 P(int i)=>Point(land,i);
    Land land;
    Transform viewer;
    Material ground;
    WorldKit kit;
    readonly List<Mesh> meshes=new();
    readonly List<(Vector3 center,MeshRenderer renderer)> chunks=new();
    readonly Dictionary<string,Stack<GameObject>> pool=new();
    readonly Dictionary<int,GameObject> visible=new();
    readonly List<int> retire=new();
    readonly HashSet<int> keep=new();
    readonly HashSet<int> reserved=new();
    readonly Dictionary<Material,Material> variants=new();
    readonly Dictionary<string,Mesh> distant=new();
    float refresh;
    bool preview, living;

    public static OperationTerrain Create(Transform root,Land w,bool miniature,Transform viewer)
    {
        var t=root.gameObject.AddComponent<OperationTerrain>();
        t.land=w;t.preview=miniature;t.viewer=viewer;
        t.kit=new WorldKit(root,(int)w.cfg.seed);
        var shader=Resources.Load<Shader>("OperationsTerrain");
        t.ground=new Material(shader);
        t.ground.SetColor("_Grass",Hex(Palette[w.cfg.Biome]));
        t.ground.SetColor("_Stone",Hex(Stone[w.cfg.Biome]));
        if(!miniature && w.cfg.version>=2 && viewer)
        {
            t.living=LivingRegion.Create(t,w,viewer,out var soil);
            if(t.living){Destroy(t.ground);t.ground=soil;}
        }
        int width=miniature ? w.n:16;
        for(int x=0;x<w.n;x+=width) for(int z=0;z<w.n;z+=width) t.Chunk(x,z,width);
        if(!t.living && w.cfg.v[7]!=0)
            t.kit.Box(new Vector3(0,w.Sea(w.n/2)*.01f-.1f,0),new Vector3(w.cfg.Size,.12f,w.cfg.Size),Hex("38606A"),0,false,null,false,.9f)
              .transform.rotation=Quaternion.Euler(-Mathf.Atan(.06f/w.step)*Mathf.Rad2Deg,0,0);
        if(!t.living)foreach(var b in w.buildings) t.Building(b);
        foreach(var g in w.guards) t.reserved.Add(g.cell);
        t.reserved.Add(w.cache); t.reserved.Add(w.document-w.stride);
        if(!miniature)
        {
            float h=w.cfg.Size*.5f;
            foreach(float sign in new[]{-1f,1f})
            {
                t.kit.InvisibleWall(new Vector3(sign*h,0,0),new Vector3(1,800,w.cfg.Size));
                t.kit.InvisibleWall(new Vector3(0,0,sign*h),new Vector3(w.cfg.Size,800,1));
            }
            if(!t.living)for(int x=1;x<w.n;x++)
            {
                int i=w.Cell(x,w.spine[x]);
                if(!w.water[i]) continue;
                t.kit.Box(t.P(i)-Vector3.up*.32f,new Vector3(w.step+.02f,.68f,7),Hex("858079"));
                foreach(int sign in new[]{-1,1})
                    t.kit.Box(t.P(i)+new Vector3(0,.44f,sign*3.4f),new Vector3(w.step,.86f,.28f),Hex("A09D8A"));
            }
        }
        else
        {
            t.kit.Cylinder(t.P(w.spawn),w.step*.8f,w.step*4,Color.cyan,false);
            t.kit.Cylinder(t.P(w.goal),w.step*.8f,w.step*5,UIKit.Gold,false);
            t.kit.Cylinder(t.P(w.exit),w.step*.7f,w.step*4,UIKit.Green,false);
        }
        t.enabled=!miniature;
        return t;
    }

    void Chunk(int x,int z,int width)
    {
        int side=width+1;
        var v=new Vector3[side*side];var normals=new Vector3[v.Length];var masks=new Color32[v.Length];
        var tris=new List<int>(width*width*6);
        var extra=new List<(Vector3 p,Vector3 n,Color32 c)>();        // rims of cellar openings
        for(int b=0;b<side;b++) for(int a=0;a<side;a++)
        {
            int i=land.Cell(x+a,z+b),k=a+side*b;
            v[k]=P(i);
            if(living && land.water[i])v[k].y=land.Sea(land.Z(i))*.01f-1.1f;
            var normal=land.Inside(i) ? Vector3.Cross(P(i+land.stride)-P(i-land.stride),P(i+1)-P(i-1)).normalized:Vector3.up;
            normals[k]=normal;
            masks[k]=new Color(land.road[i]==3?1:land.road[i]==2?.75f:land.road[i]==1?.54f:0,
                land.cover[i]/255f,Mathf.Clamp01(v[k].y/70),1);
            if(living)
            {
                bool field=false;
                foreach(var t in land.towns)
                    if(t.kind==2 && Mathf.Abs(land.X(i)-land.X(t.cell))<=5 && Mathf.Abs(land.Z(i)-land.Z(t.cell))<=5){field=true;break;}
                masks[k]=new Color(masks[k].r/255f,land.cover[i]/255f,land.moisture[i]/255f,field?1:0);
            }
            if(a==width||b==width)continue;
            if(living && Cellar(i,k,side,v,normals,masks,tris,extra))continue;
            tris.Add(k);tris.Add(k+side);tris.Add(k+1);
            tris.Add(k+1);tris.Add(k+side);tris.Add(k+side+1);
        }
        if(extra.Count>0)
        {
            int start=v.Length;
            Array.Resize(ref v,start+extra.Count);Array.Resize(ref normals,v.Length);Array.Resize(ref masks,v.Length);
            for(int j=0;j<extra.Count;j++){v[start+j]=extra[j].p;normals[start+j]=extra[j].n;masks[start+j]=extra[j].c;}
        }
        var mesh=new Mesh{name="Operation terrain",indexFormat=v.Length>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
        meshes.Add(mesh);
        mesh.vertices=v;mesh.normals=normals;mesh.colors32=masks;mesh.SetTriangles(tris,0);
        var go=new GameObject("Sector "+x+" "+z);
        go.transform.SetParent(transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=ground;
        if(!preview)
        {
            Mesh collision=mesh;
            if(living)
            {
                bool deck=false;
                for(int b=0;b<side;b++)for(int a=0;a<side;a++)
                {
                    int i=land.Cell(x+a,z+b);
                    if(!land.water[i]||land.road[i]!=3)continue;
                    v[a+side*b]=P(i);deck=true;
                }
                if(deck){collision=new Mesh{name="Crossing"};collision.vertices=v;collision.SetTriangles(tris,0);meshes.Add(collision);}
            }
            go.AddComponent<MeshCollider>().sharedMesh=collision;
        }
        chunks.Add((mesh.bounds.center,go.GetComponent<MeshRenderer>()));
    }

    // Houses with a cellar stand on a cell corner whose surroundings are level. The four quads that touch it
    // are cut back to the inside of the foundation wall; outer edges keep their vertices, so no seams appear.
    const float HoleX=3.6f,HoleZ=3.2f;
    HashSet<int> cellars;
    bool Cellar(int i,int k,int side,Vector3[] v,Vector3[] normals,Color32[] masks,List<int> tris,List<(Vector3,Vector3,Color32)> extra)
    {
        if(cellars==null)
        {
            cellars=new HashSet<int>();
            foreach(var b in land.buildings)
                if(LivingPlans.All.TryGetValue(land.House(b),out var plan)&&plan.cellar)cellars.Add(b.cell);
        }
        for(int corner=0;corner<4;corner++)
        {
            int cx=corner&1,cz=corner>>1,cell=i+cx+cz*land.stride;
            if(!cellars.Contains(cell))continue;
            int a=k+cx+cz*side,b=k+(1-cx)+cz*side,c=k+(1-cx)+(1-cz)*side,d=k+cx+(1-cz)*side;
            float sx=cx==0?1:-1,sz=cz==0?1:-1;
            int e=v.Length+extra.Count;
            foreach(var o in new[]{new Vector3(sx*HoleX,0,0),new Vector3(sx*HoleX,0,sz*HoleZ),new Vector3(0,0,sz*HoleZ)})
                extra.Add((v[a]+o,normals[a],masks[a]));
            bool flip=sx*sz<0;
            void Tri(int p,int q,int r){tris.Add(p);tris.Add(flip?q:r);tris.Add(flip?r:q);}
            Tri(e,b,c);Tri(e,c,e+1);Tri(e+1,c,d);Tri(e+1,d,e+2);
            return true;
        }
        return false;
    }

    void Building(Plot b)
    {
        int k=b.kind;
        Vector3 p=P(b.cell);
        var wall=Hex(Stone[land.cfg.Biome]);
        float side=6.8f;
        if(preview)
        {
            kit.BoxOnGround(p,new Vector3(side, k==9?12:5,side),wall,0,false);
            return;
        }
        // The operations archive always has an open south door. No opaque prefab may replace it.
        if(k==11)
        {
            foreach(int s in new[]{-1,1})
            {
                kit.BoxOnGround(p+Vector3.right*s*3,new Vector3(.25f,3,6),wall);
                kit.BoxOnGround(p+new Vector3(s*2,0,-3),new Vector3(2,3,.22f),wall);
            }
            kit.BoxOnGround(p+Vector3.forward*3,new Vector3(6,3,.25f),wall);
            kit.Box(p+Vector3.up*3,new Vector3(6.7f,.28f,6.7f),Hex("373B39"));
            kit.BoxOnGround(p+Vector3.forward*1.4f,new Vector3(2,.8f,.9f),Hex("684734"));
            kit.Box(p+new Vector3(0,.85f,1.4f),new Vector3(.46f,.06f,.32f),UIKit.Gold,0,false);
            kit.LampPost(p+new Vector3(3,0,-4),UIKit.Gold);
            return;
        }
        var prefab=Resources.Load<GameObject>("SilentValley/Built/"+Assets[k]);
        if(prefab && k!=7)
        {
            var go=Instantiate(prefab,kit.propRoot,false);
            var bounds=ModelLibrary.LocalBounds(go);
            float scale=side/Mathf.Max(.1f,bounds.size.x,bounds.size.z);
            go.transform.localScale=Vector3.one*scale;
            go.transform.position=p-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            if(!go.GetComponentInChildren<Collider>()) go.AddComponent<BoxCollider>().center=bounds.center;
            var box=go.GetComponent<BoxCollider>();if(box)box.size=bounds.size;
        }
        else if(k==7||k==8)
        {
            foreach(int s in new[]{-1,1}) kit.BoxOnGround(p+Vector3.right*s*2.5f,new Vector3(1.3f,3.4f,6.6f),wall);
            kit.Box(p+Vector3.up*3.6f,new Vector3(side,.76f,side),wall);
            if(k==8) kit.BoxOnGround(p+Vector3.forward*3,new Vector3(6,3.6f,1),wall);
        }
        else if (k>=3 && k<=6) kit.ModelBox("Industrial/building-a",p,0,new Vector3(side,5,side));
        else kit.House(p,new Vector3(side,k==9?8:k==1?6:4,side),0,wall,Hex("48362C"),land.cfg.Biome!=3);
        if(k==5)
        {
            for(int j=-4;j<=4;j++)kit.Box(p+new Vector3(j*1.3f,.07f,-4.8f),new Vector3(.3f,.12f,1.65f),wall,0,false);
            for(int rail=0;rail<2;rail++)kit.Box(p+new Vector3(0,.16f,-5.4f+rail*1.2f),new Vector3(11,.1f,.12f),Hex("534644"),0,false);
        }
        if(k==10)
        {
            kit.Barrel(p+new Vector3(-3.4f,0,-4),Hex("7C4C39"));
            kit.Fence(p+new Vector3(0,0,-4),p+new Vector3(2.5f,0,-4),1,wall);
        }
        if(k==6) kit.Sandbags(p+new Vector3(-3,0,-4),p+new Vector3(-1,0,-4),.8f,wall);
    }

    void Update()
    {
        if(!viewer||GameTime.Paused||Time.time<refresh)return;
        refresh=Time.time+.15f;
        Vector3 eye=viewer.position;
        foreach(var tile in chunks)
        {
            bool on=(tile.center-eye).sqrMagnitude<1750*1750;
            var renderer=tile.renderer; if(renderer.enabled!=on)renderer.enabled=on;
        }
        if(living)return;
        keep.Clear();retire.Clear();
        int cx=Mathf.RoundToInt(eye.x/land.step)+land.n/2,cz=Mathf.RoundToInt(eye.z/land.step)+land.n/2;
        int radius=Mathf.CeilToInt(260/land.step);
        int added=0;
        int here=land.Cell(cx,cz);
        if(visible.ContainsKey(here))keep.Add(here);
        for(int ring=1;ring<=radius;ring++)
            for(int edge=0;edge<4;edge++) for(int s=-ring;s<ring;s++)
            {
                int x=cx+(edge==0?s:edge==1?ring:edge==2?-s:-ring);
                int z=cz+(edge==0?-ring:edge==1?s:edge==2?ring:-s);
                if(x<2||z<2||x>=land.n-1||z>=land.n-1)continue;
                int i=land.Cell(x,z);
                if(!land.Dry(i)||land.road[i]>0||reserved.Contains(i))continue;
                // Do not materialize a collider on a player crossing a sector edge.
                if(!visible.ContainsKey(i) && (P(i)-eye).sqrMagnitude<16)continue;
                var r=land.Stream(StreamId.VegetationSeed,i);
                int biome=land.cfg.Biome;
                bool rock=land.Slope(i)>land.step*46 || land.height[i]>4500 || r.Pick(9)==0;
                int limit=rock ? 19 : land.cover[i]*land.cfg.v[4]/26;
                if (r.Pick(100)>=limit || (biome==3||biome==4) && !rock && r.Pick(3)>0)continue;
                if(keep.Count>=640)break;
                keep.Add(i);
                if(visible.ContainsKey(i)||added>=32)continue;
                string key=rock ? "rock_large"+(char)('A'+biome%6) : Species[biome];
                if(!pool.TryGetValue(key,out var stack))pool[key]=stack=new Stack<GameObject>();
                var go=stack.Count>0?stack.Pop():NewProp(key,rock);
                if(!go)continue;
                go.transform.position=P(i)-Vector3.up*.18f;
                go.transform.rotation=Quaternion.Euler(0,r.Pick(360),0);
                go.transform.localScale=Vector3.one*(.78f+.01f*r.Pick(49));
                go.SetActive(true);visible[i]=go;added++;
            }
        foreach(var pair in visible) if(!keep.Contains(pair.Key))retire.Add(pair.Key);
        foreach(int i in retire)
        {
            var go=visible[i];go.SetActive(false);
            pool[go.name].Push(go);visible.Remove(i);
        }
    }

    GameObject NewProp(string key,bool rock)
    {
        var root=new GameObject(key); root.transform.SetParent(transform,false);
        float size=rock?2.8f:key.StartsWith("tree")?8:1.7f;
        var child=ModelLibrary.Spawn("Nature/"+key,Vector3.zero,0,size,ModelLibrary.Fit.Largest,root.transform,false);
        if(!child){Destroy(root);return null;}
        var renderers=child.GetComponentsInChildren<Renderer>();
        foreach(var r in renderers)
        {
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                var src=mats[i]; if(!src)continue;
                if(!variants.TryGetValue(src,out var mat))
                {
                    variants[src]=mat=new Material(src){enableInstancing=true};
                    if(mat.HasProperty("_BaseColor"))mat.color=Color.Lerp(mat.color,Hex(Palette[land.cfg.Biome]),.32f);
                }
                mats[i]=mat;
            }
            r.sharedMaterials=mats;
        }
        var group=root.AddComponent<LODGroup>();
        // At long range the same two shared silhouettes are instanced, never recooked per prop.
        var low=new GameObject("Distant"); low.transform.SetParent(root.transform,false);
        if(!distant.TryGetValue(key,out var proxy))
        {
            proxy=Proxy(size,rock); distant.Add(key,proxy);meshes.Add(proxy);
        }
        low.AddComponent<MeshFilter>().sharedMesh=proxy;
        var far=low.AddComponent<MeshRenderer>();
        var srcFar=WorldKit.Mat(Hex((rock?Stone:Palette)[land.cfg.Biome])*.72f);
        if(!variants.TryGetValue(srcFar,out var farMat))variants[srcFar]=farMat=new Material(srcFar){enableInstancing=true};
        far.sharedMaterial=farMat;
        far.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        group.SetLODs(new[]{new LOD(.066f,renderers),new LOD(.006f,new Renderer[]{far})});group.RecalculateBounds();
        var box=root.AddComponent<BoxCollider>();
        box.size=rock?new Vector3(2,1.4f,2):new Vector3(.4f,size*.6f,.4f);
        box.center=Vector3.up*(box.size.y*.5f);
        return root;
    }
    static Mesh Proxy(float height,bool stone)
    {
        const int count=7;
        var vertices=new Vector3[3*count+2];
        var triangles=new List<int>();
        float width=height*(stone?.46f:.28f);
        for(int i=0;i<count;i++)
        {
            int j=(i+1)%count;
            Vector3 axis=Quaternion.Euler(0,360f*i/count,0)*Vector3.forward;
            vertices[i]=axis*width*(stone?.96f:.09f);
            vertices[i+count]=axis*width+Vector3.up*height*(stone?.26f:.47f);
            vertices[i+count*2]=axis*width*.6f+Vector3.up*height*(stone?.5f:.8f);
            for(int k=0;k<=count;k+=count)
                triangles.AddRange(new[]{i+k,j+k,i+k+count,i+k+count,j+k,j+k+count});
            triangles.AddRange(new[]{i+count*2,j+count*2,count*3,count*3+1,j,i});
        }
        vertices[3*count]=Vector3.up*height*(stone?.58f:1);
        var mesh=new Mesh{name="Operations distant"};
        mesh.vertices=vertices;mesh.triangles=triangles.ToArray();mesh.RecalculateNormals();return mesh;
    }

    void OnDestroy()
    {
        foreach(var m in meshes)Destroy(m);
        foreach(var m in variants.Values)Destroy(m);
        if(ground && !living)Destroy(ground);
    }
}
