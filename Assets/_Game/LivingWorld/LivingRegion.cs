using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Operations;

// Shared asset catalogue. All ecological placement runs on immutable Land data.
// Only the main thread touches Unity resources, transforms, lights and physics.
public sealed partial class LivingRegion : MonoBehaviour
{
    const string Pref="Living/", Option="Ops.Living.Quality";
    static readonly string[] Names={"Low","Medium","High","Ultra"};
    public static int Quality=>Mathf.Clamp(PlayerPrefs.GetInt(Option,2),0,3);
    public static string Profile=>Names[Quality];
    public static void Advance(){PlayerPrefs.SetInt(Option,(Quality+1)%4);PlayerPrefs.Save();}
    public static void Prefetch()
    {
        foreach(string name in new[]{"Grove","Floor","Village","Rooms","Street","Wild"})
            Resources.LoadAsync<GameObject>(Pref+name);
        foreach(string name in new[]{"Land","LandData","Folio","FolioData"})
            Resources.LoadAsync<Texture2D>(Pref+name);
    }
    sealed class Batch
    {
        public Mesh mesh;
        public Matrix4x4 basis;
        public Material material;
        public int count;
        public readonly Matrix4x4[] buffer=new Matrix4x4[128];
        public void Add(Matrix4x4 m)
        {
            buffer[count++]=m*basis;
            if(count==buffer.Length)Flush();
        }
        public void Flush()
        {
            if(count==0)return;
            if(SystemInfo.supportsInstancing)Graphics.DrawMeshInstanced(mesh,0,material,buffer,count,null,ShadowCastingMode.On,true,0,null,LightProbeUsage.Off);
            else for(int j=0;j<count;j++)Graphics.DrawMesh(mesh,buffer[j],material,0);
            count=0;
        }
    }
    sealed class Entry
    {
        public Batch[] lod=new Batch[4];
        public bool tree,rock;
    }
    struct Item
    {
        public Entry e;
        public Matrix4x4 matrix;
        public Vector3 p;
        public float scale;
        public Item(Entry model,Piece piece)
        {
            e=model;scale=piece.size;p=new Vector3(piece.x,piece.y,piece.z);
            matrix=Matrix4x4.TRS(p,Quaternion.Euler(0,piece.yaw,0),Vector3.one*scale);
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
    readonly Dictionary<string,Entry> models=new();
    readonly List<Batch> batches=new();
    readonly Stack<GameObject> pool=new();
    readonly List<Material> materials=new();
    readonly List<Mesh> ownMeshes=new();
    readonly Plane[] planes=new Plane[6];
    readonly List<Item> buildings=new();
    Land w;
    Camera cam;
    Transform eye;
    int tier;
    float range,detail,next;
    Material waterMat;
    LivingClimate climate;
    Vector3 P(int i)=>OperationTerrain.Point(w,i);
    Material NewMat(string shader)
    {
        var mat=new Material(Resources.Load<Shader>(Pref+shader)){enableInstancing=true};
        materials.Add(mat);
        return mat;
    }
    Material Skin(int kind)
    {
        var m=NewMat("Surface");string atlas=kind==1?"Land":"Folio";
        m.SetTexture("_BaseMap",Resources.Load<Texture2D>(Pref+atlas));
        m.SetTexture("_Data",Resources.Load<Texture2D>(Pref+atlas+"Data"));
        m.SetFloat("_Kind",kind);m.SetFloat("_Biome",w.cfg.Biome);m.SetFloat("_Tier",tier);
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
            soil=r.Skin(1);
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
    void Load()
    {
        Material main=Skin(0),cloth=Skin(2),wing=Skin(3),pane=Skin(4),legs=Skin(5);
        foreach(string file in new[]{"Grove","Floor","Village","Rooms","Street","Wild"})
        {
            var prefab=Resources.Load<GameObject>(Pref+file);
            Transform root=prefab.transform;
            var north=root.Find("North").localPosition;var top=root.Find("Up").localPosition;
            var axis=Matrix4x4.TRS(Vector3.zero,Quaternion.Inverse(Quaternion.LookRotation(north,top)),Vector3.one/north.magnitude);
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                int k=f.name.LastIndexOf("_L",StringComparison.Ordinal);if(k<0)continue;
                string id=f.name.Substring(0,k);int lod=f.name[k+2]-'0';
                if(!models.TryGetValue(id,out var e))models[id]=e=new Entry{tree=id.StartsWith("Tree"),rock=id.StartsWith("Rock")};
                var m=id=="Flag"||id=="Curtain"?cloth:id=="Pane"?pane:file=="Wild"?(id=="Hare"||id=="Deer"?legs:wing):main;
                var batch=new Batch{mesh=f.sharedMesh,basis=axis*root.worldToLocalMatrix*f.transform.localToWorldMatrix,material=m};
                e.lod[lod]=batch;batches.Add(batch);
            }
        }
        if(!Resources.Load<Shader>(Pref+"Current")||!Resources.Load<Shader>(Pref+"Horizon"))throw new InvalidOperationException("Weather shaders");
        if(models.Count!=139)throw new InvalidOperationException("Living catalog: "+models.Count);
        foreach(var e in models.Values)foreach(var b in e.lod)if(b==null||!b.mesh)throw new InvalidOperationException("LOD missing");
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
        return list;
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
    public static int DetailLevel(float metres,float zoom,bool floor)
    {
        float d=metres/Mathf.Max(1,zoom);
        return floor?(d<13?0:d<31?1:d<61?2:3):(d<43?0:d<119?1:d<295?2:3);
    }
    void LateUpdate()
    {
        if(!cam||!eye)return;
        Vector3 pos=cam.transform.position;
        float zoom=Mathf.Clamp(.57735f/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f),1,20);
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        if(!GameTime.Paused && Time.time>=next)
        {
            next=Time.time+.085f;
            Stream(pos,zoom);
            Local(eye.position);
        }
        foreach(var tile in tiles)
        {
            if(tile.items==null||!GeometryUtility.TestPlanesAABB(planes,tile.bounds))continue;
            foreach(var a in tile.items)
            {
                float d=Vector3.Distance(a.p,pos);
                if(d>(tile.floor?detail*Mathf.Min(zoom,4):Mathf.Min(1500,range*zoom)))continue;
                int l=DetailLevel(d,zoom,tile.floor);
                var matrix=a.matrix;
                if(l==3 && a.e.tree)
                    matrix=Matrix4x4.TRS(a.p,Quaternion.Euler(0,cam.transform.eulerAngles.y,0),Vector3.one*a.scale);
                a.e.lod[l].Add(matrix);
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
            if(d<1430)a.e.lod[d<65?0:d<154?1:d<420?2:3].Add(a.matrix);
        }
        Animate(eye.position);
        foreach(var b in batches)b.Flush();
    }
    void OnDestroy()
    {
        GameEvents.ShotFired-=Startle;
        foreach(var m in materials)if(m)Destroy(m);
        foreach(var m in ownMeshes)if(m)Destroy(m);
    }
}
