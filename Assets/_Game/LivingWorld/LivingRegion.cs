using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Operations;

// Shared asset catalogue. All ecological placement runs on immutable Land data.
// Only the main thread touches Unity resources, transforms, lights and physics.
public sealed partial class LivingRegion : LivingScenery
{
    const string Option="Ops.Living.Quality";
    static readonly string[] Files={"Grove","Floor","Village","Rooms","Street","Wild"};
    static readonly string[] Names={"Low","Medium","High","Ultra"};
    public static int Quality=>Mathf.Clamp(PlayerPrefs.GetInt(Option,2),0,3);
    public static string Profile=>Names[Quality];
    public static void Advance(){PlayerPrefs.SetInt(Option,(Quality+1)%4);PlayerPrefs.Save();}
    public static void Prefetch()
    {
        foreach(string name in Files)
            Resources.LoadAsync<GameObject>(Pref+name);
        foreach(string name in Sheets)Resources.LoadAsync<Texture2D>(Pref+name);
        foreach(string name in LivingPlans.Skins)
        {
            Resources.LoadAsync<Texture2D>(Pref+"Skin/"+name+"_C");Resources.LoadAsync<Texture2D>(Pref+"Skin/"+name+"_N");
        }
    }
    class Tile
    {
        public int x,z;
        public Bounds bounds;
        public Item[] items;
        public List<GameObject> solids;
        public bool floor;
        public Task<List<Piece>> pending;
    }
    readonly List<Tile> tiles=new();
    readonly Stack<GameObject> pool=new();
    readonly List<Item> buildings=new();
    Land w;
    float range,detail,next,scopeZoom=1,stoneNext;
    Material waterMat;
    LivingClimate climate;
    Vector3 P(int i)=>OperationTerrain.Point(w,i);
    // Sward, litter, soil and bank slices for each biome, then track and highway.
    static readonly int[,] Ground=
    {
        {0,2,4,5,12,11},{1,2,4,5,12,11},{0,3,4,6,12,11},{7,1,6,7,12,11},{7,4,6,7,12,11},
        {0,1,6,5,6,11},{0,9,7,7,12,11},{0,1,4,5,12,10},{1,0,6,5,6,11}
    };
    Material Soil()
    {
        int b=w.cfg.Biome;var m=NewMat("Terrain");Dress(m,b);
        m.SetVector("_Cast",new Vector4(Ground[b,0],Ground[b,1],Ground[b,2],Ground[b,3]));
        m.SetVector("_Road",new Vector4(Ground[b,4],Ground[b,5],0,0));
        return m;
    }
    public static bool Create(OperationTerrain owner,Land land,Transform viewer,out Material soil)
    {
        var r=owner.gameObject.AddComponent<LivingRegion>();
        r.w=land;r.eye=viewer;r.tier=Quality;
        r.range=new[]{360,560,850,1250}[r.tier];r.detail=new[]{32,54,86,126}[r.tier];
        soil=null;
        try
        {
            r.Load();
            soil=r.Soil();
        }
        catch(Exception ex)
        {
            Debug.LogError("Living World assets missing, using Operations scenery. "+ex);
            r.enabled=false;Destroy(r);return false;
        }
        r.Horizon(soil);
        r.Settle();
        r.Water();
        r.Grid();
        return true;
    }
    public const int Models=154;
    void Load()
    {
        Skins();
        int biome=w.cfg.Biome;
        Material main=Skin(0,biome),cloth=Skin(2,biome),wing=Skin(3,biome),legs=Skin(5,biome),flora=Skin(6,biome),pane=NewMat("Pane");
        foreach(string file in Files)
            Read(file,id=>id=="Flag"||id=="Curtain"?cloth:id=="Pane"?pane:file=="Wild"?(id=="Hare"||id=="Deer"?legs:wing):file=="Grove"||file=="Floor"?flora:main);
        legs.SetVector("_North",models["Deer"].lod[0].basis.inverse.MultiplyVector(Vector3.forward));
        if(!Resources.Load<Shader>(Pref+"Current")||!Resources.Load<Shader>(Pref+"Horizon"))throw new InvalidOperationException("Weather shaders");
        if(models.Count!=Models)throw new InvalidOperationException("Living catalog: "+models.Count);
        Complete();
        foreach(var plan in LivingPlans.All.Keys)if(!models.TryGetValue(plan,out var shell)||!shell.solid)throw new InvalidOperationException("Shell "+plan);
    }
    void Horizon(Material ground)
    {
        // The perimeter is a visual continuation only. No changes to playable bounds.
        var verts=new List<Vector3>();var tris=new List<int>();var mask=new List<Color>();
        for(int edge=0;edge<4;edge++)
        {
            int start=verts.Count;
            for(int j=0;j<=w.n;j++)
            {
                var p=P(edge==0?w.Cell(0,j):edge==1?w.Cell(j,w.n):edge==2?w.Cell(w.n,w.n-j):w.Cell(w.n-j,0));
                var direction=p;direction.y=0;direction.Normalize();
                int key=(edge*w.n+j)%(w.n*4);
                var r=w.Stream(StreamId.TerrainSeed,key+1000000);
                for(int k=0;k<=5;k++)
                {
                    float crest=120+52*Mathf.Sin(key*.143f+k)+r.Pick(77);
                    var q=p+direction*(k*98);
                    if(k>0)q.y=Mathf.Lerp(p.y,crest+35*k,k*.2f);
                    verts.Add(q);mask.Add(new Color(0,.21f,.14f,0));
                    if(j==0||k==0)continue;
                    int a=start+j*6+k;
                    tris.Add(a-7);tris.Add(a-1);tris.Add(a);
                    tris.Add(a-7);tris.Add(a);tris.Add(a-6);
                }
            }
        }
        var mesh=new Mesh{name="Distant ridges"};ownMeshes.Add(mesh);
        mesh.SetVertices(verts);mesh.SetColors(mask);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        var horizon=Node("Beyond the valley",Vector3.zero);
        horizon.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=horizon.AddComponent<MeshRenderer>();renderer.sharedMaterial=ground;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
    public void StartClimate(Camera lens)
    {
        cam=lens?lens:Camera.main;
        if(!cam)return;
        climate=gameObject.AddComponent<LivingClimate>();
        climate.Begin(w,cam,tier,fall);
        GameEvents.ShotFired+=Startle;
        CreateFauna();
    }
    void Grid()
    {
        for(int z=0;z<w.n;z+=8)for(int x=0;x<w.n;x+=8)
        {
            Bounds b=new Bounds(P(w.Cell(x,z)),Vector3.zero);
            for(int j=z;j<=z+8;j++)for(int i=x;i<=x+8;i++)b.Encapsulate(P(w.Cell(i,j)));
            b.Expand(52);
            tiles.Add(new Tile{x=x,z=z,bounds=b});
            tiles.Add(new Tile{x=x,z=z,bounds=b,floor=true});
        }
        var spawn=P(w.spawn);
        tiles.Sort((a,b)=>a.bounds.SqrDistance(spawn).CompareTo(b.bounds.SqrDistance(spawn)));
    }
    static List<Piece> Populate(Land land,int x,int z,bool floor)
    {
        var list=new List<Piece>();
        for(int a=x;a<x+8;a++)for(int b=z;b<z+8;b++)
            list.AddRange(land.Growth(land.Cell(a,b),floor));
        if(floor)Thicken(land,x,z,Quality,list);
        return list;
    }
    // Extra sward between the seeded pieces. Purely visual: nothing in the simulation reads it,
    // so the quality setting may change its density without changing the world.
    static void Thicken(Land land,int x,int z,int level,List<Piece> list)
    {
        int copies=new[]{0,2,5,9}[level],seeds=list.Count;
        if(copies==0)return;
        var r=land.Stream(StreamId.DetailsSeed,-7000000-land.Cell(x,z));
        for(int k=0;k<seeds;k++)
        {
            var p=list[k];
            bool grass=p.key.StartsWith("Grass"),litter=p.key=="Litter"||p.key=="Moss"||p.key=="Twig";
            if(!grass&&!litter)continue;
            int n=grass?copies:(copies+1)/3;
            for(int j=0;j<n;j++)
            {
                float a=r.Pick(628)*.01f,d=land.step*(.06f+r.Pick(100)*.0036f);
                float u=p.x+Mathf.Cos(a)*d,v=p.z+Mathf.Sin(a)*d;
                int cx=Mathf.RoundToInt(u/land.step)+land.n/2,cz=Mathf.RoundToInt(v/land.step)+land.n/2;
                if(cx<1||cz<1||cx>=land.n||cz>=land.n)continue;
                int cell=land.Cell(cx,cz);
                if(land.water[cell]||land.road[cell]>0||land.lot[cell])continue;
                list.Add(new Piece(grass&&j%3==2?"Grass"+r.Pick(15):p.key,u,land.Surface(u,v)-.03f,v,r.Pick(360),p.size*(.7f+r.Pick(50)*.01f)));
            }
        }
    }
    void Release(Tile tile)
    {
        if(tile.solids==null)return;
        foreach(var go in tile.solids){go.SetActive(false);pool.Push(go);}
        tile.solids=null;
    }
    void Activate(Tile tile)
    {
        tile.solids=new List<GameObject>();
        foreach(var item in tile.items)
        {
            bool tree=item.e.tree;
            var go=pool.Count>0?pool.Pop():new GameObject("Cover",typeof(BoxCollider));
            go.transform.SetParent(transform,false);
            go.transform.position=item.p;go.transform.localScale=Vector3.one*item.scale;
            var b=go.GetComponent<BoxCollider>();
            b.size=tree?new Vector3(.28f,4,.28f):new Vector3(1.44f,1.12f,1.12f);
            b.center=Vector3.up*b.size.y*.5f;
            go.SetActive(true);tile.solids.Add(go);
        }
    }
    int pending;
    void Stream(Vector3 pos,float zoom)
    {
        int newTiles=0;
        foreach(var tile in tiles)
        {
            float dist=Mathf.Sqrt(tile.bounds.SqrDistance(pos));
            bool scope=zoom>1.25f && GeometryUtility.TestPlanesAABB(planes,tile.bounds);
            float radius=tile.floor?detail*(scope?Mathf.Min(zoom,4):1):scope?1500:range;
            if(tile.pending!=null && tile.pending.IsCompleted)
            {
                pending--;
                if(tile.pending.IsFaulted)Debug.LogException(tile.pending.Exception);
                else
                {
                    var data=tile.pending.Result;
                    tile.items=new Item[data.Count];
                    for(int j=0;j<data.Count;j++)tile.items[j]=new Item(models[data[j].key],data[j]);
                }
                tile.pending=null;
            }
            if(dist>radius+48){Release(tile);tile.items=null;continue;}
            if(tile.items==null)
            {
                if(tile.pending==null && dist<radius && pending<10 && (dist<120||newTiles<6))
                {
                    var land=w;int x=tile.x,z=tile.z;bool floor=tile.floor;
                    tile.pending=Task.Run(()=>Populate(land,x,z,floor));pending++;newTiles++;
                }
                continue;
            }
            if(tile.floor)continue;
            if(dist<124 && tile.solids==null)Activate(tile);
            if(dist>164)Release(tile);
        }
    }
    void LateUpdate()
    {
        if(!cam||!eye)return;
        float zoom=Look(out Vector3 pos);
        if(!GameTime.Paused && Time.time>=next)
        {
            next=Time.time+.085f;
            Stream(pos,zoom);
            Local(eye.position);
            if(Time.time>=stoneNext){stoneNext=Time.time+1.1f;NearStones(eye.position);}
        }
        foreach(var tile in tiles)
        {
            if(tile.items==null||!GeometryUtility.TestPlanesAABB(planes,tile.bounds))continue;
            foreach(var a in tile.items)
            {
                float d=Vector3.Distance(a.p,pos);
                if(d>(tile.floor?detail*Mathf.Min(zoom,4):Mathf.Min(1500,range*zoom)))continue;
                int l=DetailLevel(d,zoom,tile.floor);
                a.e.lod[l].Add(a.matrix);
            }
        }
        foreach(var a in garden)
        {
            float d=Vector3.Distance(pos,a.p)/zoom;
            if(d<detail)a.e.lod[DetailLevel(d,1,true)].Add(a.matrix);
        }
        foreach(var a in buildings)
        {
            float d=Vector3.Distance(a.p,pos)/zoom;
            if(d<1430)a.e.lod[ShellLevel(d)].Add(a.matrix);
        }
        Furnish(pos,zoom);
        scopeZoom=zoom;Animate(eye.position);
        foreach(var b in batches)b.Flush();
    }
    void OnDestroy()
    {
        GameEvents.ShotFired-=Startle;
        Dispose();
    }
}
