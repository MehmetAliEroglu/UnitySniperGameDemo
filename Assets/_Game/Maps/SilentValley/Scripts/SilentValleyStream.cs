using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Runtime placement is in metres. Blender +Y and +Z are sampled from two exported empties.
public sealed class SilentValleyStream : MonoBehaviour
{
    const string Prefix = "SilentValley/";
    const int Tile = 128;

    [Serializable] sealed class Layout
    {
        public int x, z, size, step;
        public Item[] items;
    }

    [Serializable] sealed class Item
    {
        public string k;
        public float x,y,z,yaw,sx,sy,sz;
        public int solid;
        public Vector3 Position => new Vector3(x,y,z);
        public Vector3 Scale => new Vector3(sx,sy,sz);
        [NonSerialized] public Quaternion lean = Quaternion.identity; // dik yamaçtaki kaya zemine yatar
        public Quaternion Rotation => lean*Quaternion.Euler(0,yaw,0);
        public Matrix4x4 Matrix => Matrix4x4.TRS(Position,Rotation,Scale);
    }

    sealed class Model
    {
        public GameObject prefab;
        public Material mat;
        public Mesh[] mesh = new Mesh[3];
        public Matrix4x4[] basis = new Matrix4x4[3];
        public int kind; // 0 = masonry and props, 1 = tree, 2 = ground cover, 3 = outcrop
        public readonly Matrix4x4[][] batches = {new Matrix4x4[256],new Matrix4x4[256],new Matrix4x4[256]};
        public readonly int[] count = new int[3];

        public void Flush(int lod)
        {
            int n = count[lod];
            if (n == 0) return;
            var shadow = lod == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On;
            if (SystemInfo.supportsInstancing)
                Graphics.DrawMeshInstanced(mesh[lod],0,mat,batches[lod],n,null,shadow,true,0,null,LightProbeUsage.Off);
            else
                for (int i=0;i<n;i++) Graphics.DrawMesh(mesh[lod],batches[lod][i],mat,0);
            count[lod]=0;
        }
    }

    sealed class Cell
    {
        public Bounds bounds;
        public List<(Item item,Model model,Matrix4x4 matrix)> instances = new();
        public List<GameObject> colliders = new();
        public bool active;
        public float holdUntil;
    }

    Layout map;
    int side;
    float[] heights;
    bool preview;
    Camera viewer;
    Transform player;
    readonly Dictionary<string,Model> models = new();
    readonly Dictionary<Vector2Int,Cell> cells = new();
    readonly Dictionary<string,Stack<GameObject>> pool = new();
    readonly Plane[] planes = new Plane[6];

    public static SilentValleyStream Build(Transform root, bool preview, Vector3 focus)
    {
        var stream = root.gameObject.AddComponent<SilentValleyStream>();
        stream.preview=preview;
        stream.viewer=Camera.main;
        if (!preview)
        {
            var fps=FindAnyObjectByType<FixedControllerPro>();
            if (fps) stream.player=fps.transform;
        }
        stream.Load(focus);
        return stream;
    }

    static int Kind(string key) => key switch
    {
        "Fir" or "Spruce" or "Cedar" or "Larch" or "Maple" or "Aspen" or "Oak" or "Birch" => 1,
        "Heath" or "Grass" or "Fern" => 2,
        "Shale" or "Granite" or "Scree" or "Bluff" => 3,
        _ => 0
    };

    // Same factory for the Editor installer and a fresh checkout without generated prefabs.
    public static GameObject Prepare(GameObject asset,Material material)
    {
        var root=new GameObject(asset.name);
        var axis=new GameObject("Basis").transform;
        axis.SetParent(root.transform,false);
        var raw=Instantiate(asset,axis,false);
        var north=raw.transform.Find(asset.name+"_North");
        var top=raw.transform.Find(asset.name+"_Top");
        if (!north || !top || !material) throw new InvalidOperationException(asset.name+" eksik eksen veya materyal");
        var n=north.position-raw.transform.position;
        axis.localRotation=Quaternion.Inverse(Quaternion.LookRotation(n,top.position-raw.transform.position));
        axis.localScale=Vector3.one/n.magnitude;
        var lods=new LOD[3];
        foreach (var mf in raw.GetComponentsInChildren<MeshFilter>())
        {
            int index=mf.name[mf.name.Length-1]-'0';
            var r=mf.GetComponent<MeshRenderer>();
            r.sharedMaterial=material;
            lods[index]=new LOD(index==0?.105f:index==1?.026f:0f,new Renderer[]{r});
        }
        var group=root.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.RecalculateBounds();
        return root;
    }

    Model Get(string key)
    {
        if (models.TryGetValue(key,out var result)) return result;
        var prefab=Resources.Load<GameObject>(Prefix+"Built/"+key);
        if (!prefab)
        {
            bool tool=Array.IndexOf("Drum Cargo Pallet Bench Sign Fence Grid Lamp Pole Van".Split(' '),key)>=0;
            prefab=Prepare(Resources.Load<GameObject>(Prefix+key),Resources.Load<Material>(Prefix+(tool?"Tools":"Works")));
            prefab.SetActive(false);
            prefab.transform.SetParent(transform,false);
        }
        result=new Model{prefab=prefab,kind=Kind(key)};
        foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            int i=filter.name[filter.name.Length-1]-'0';
            result.mesh[i]=filter.sharedMesh;
            result.basis[i]=prefab.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            result.mat=filter.GetComponent<MeshRenderer>().sharedMaterial;
        }
        models.Add(key,result);
        return result;
    }

    public void Place(string key,Vector3 point,float yaw=0,Vector3? scale=null,bool solid=false)
    {
        var go=Instantiate(Get(key).prefab,transform,false);
        go.transform.localPosition=point;
        go.transform.localRotation=Quaternion.Euler(0,yaw,0);
        go.transform.localScale=scale??Vector3.one;
        if (solid && !preview)
            foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.name.EndsWith("_D1")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
        go.SetActive(true);
    }

    void Load(Vector3 focus)
    {
        map=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>(Prefix+"Layout").text);
        side=map.size/map.step+1;
        heights=new float[side*side];
        Buffer.BlockCopy(Resources.Load<TextAsset>(Prefix+"Height").bytes,0,heights,0,heights.Length*4);
        var ground=Resources.Load<Material>(Prefix+"Earth");
        for (int z=map.z;z<map.z+map.size;z+=Tile)
        for (int x=map.x;x<map.x+map.size;x+=Tile)
        {
            bool close=(new Vector2(x+64-focus.x,z+64-focus.z)).sqrMagnitude<510*510;
            if (preview && !close) continue;
            bool playable=x>=-1024 && x<1024 && z>=-1024 && z<1024;
            TerrainTile(x,z,playable?2:8,ground,playable&&!preview);
        }
        foreach (var i in map.items)
        {
            if (preview && (i.Position-focus).sqrMagnitude>420*420) continue;
            var m=Get(i.k);
            if (m.kind==0)
            {
                Place(i.k,i.Position,i.yaw,i.Scale,i.solid!=0);
                continue;
            }
            if (m.kind==3) i.lean=Quaternion.FromToRotation(Vector3.up,Normal(i.x,i.z));
            var index=new Vector2Int(Mathf.FloorToInt(i.x/Tile),Mathf.FloorToInt(i.z/Tile));
            if (!cells.TryGetValue(index,out var cell))
                cells[index]=cell=new Cell{bounds=new Bounds(i.Position,Vector3.zero)};
            cell.bounds.Encapsulate(i.Position);
            cell.instances.Add((i,m,i.Matrix));
        }
        map.items=null;
        foreach (var cell in cells.Values) cell.bounds.Expand(54);
    }

    float Sample(int a,int b) => heights[Mathf.Clamp(b,0,side-1)*side+Mathf.Clamp(a,0,side-1)];

    Vector3 Normal(float x,float z) => new Vector3(Ground(x-2,z).y-Ground(x+2,z).y,4,Ground(x,z-2).y-Ground(x,z+2).y).normalized;

    public Vector3 Ground(float x,float z)
    {
        float a=(x-map.x)/map.step, b=(z-map.z)/map.step;
        int i=Mathf.FloorToInt(a),j=Mathf.FloorToInt(b);
        a-=i;b-=j;
        float h=a+b<=1 ? Sample(i,j)*(1-a-b)+Sample(i+1,j)*a+Sample(i,j+1)*b :
            Sample(i+1,j+1)*(a+b-1)+Sample(i+1,j)*(1-b)+Sample(i,j+1)*(1-a);
        return new Vector3(x,h+.06f,z);
    }

    // Only the silhouette and the sampled height field are permanent outside mission areas.
    // Keep exact 2 m perimeter vertices even on coarse tiles to prevent cracks.
    sealed class TerrainCell
    {
        public int x,z;
        public bool detailed;
        public MeshFilter filter;
        public MeshCollider collider;
    }
    readonly List<TerrainCell> terrain = new();
    int cursor;

    Mesh Surface(int x0,int z0,int step)
    {
        int row=Tile/step+1;
        var v=new List<Vector3>(row*row);
        var normals=new List<Vector3>(row*row);
        var uv=new List<Vector2>(row*row);
        var indices=new List<int>(6*row*row);
        int Vertex(int x,int z)
        {
            int a=(x-map.x)/map.step,b=(z-map.z)/map.step;
            v.Add(new Vector3(x,Sample(a,b),z));
            normals.Add(new Vector3(Sample(a-1,b)-Sample(a+1,b),map.step*2,Sample(a,b-1)-Sample(a,b+1)).normalized);
            uv.Add(new Vector2(x-map.x,z-map.z)/map.size);
            return v.Count-1;
        }
        void Tri(int a,int b,int c)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        void Edge(int center,int a,int b,bool refine)
        {
            int prev=a;
            if(refine)
            {
                for(int k=map.step;k<step;k+=map.step)
                {
                    Vector3 p=Vector3.Lerp(v[a],v[b],(float)k/step);
                    int next=Vertex(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
                    Tri(center,prev,next);
                    prev=next;
                }
            }
            Tri(center,prev,b);
        }
        for(int j=0;j<row;j++)
            for(int i=0;i<row;i++) Vertex(x0+i*step,z0+j*step);
        int end=row-2;
        for (int j=0;j<=end;j++)
        for (int i=0;i<=end;i++)
        {
            int t=j*row+i, x=x0+step*i,z=z0+step*j;
            if (x>=-680 && x< -664 && z>=-168 && z< -104) continue;
            if(step>map.step && (i==0||i==end||j==0||j==end))
            {
                int center=Vertex(x+step/2,z+step/2);
                Edge(center,t,t+row,i==0);
                Edge(center,t+row,t+row+1,j==end);
                Edge(center,t+row+1,t+1,i==end);
                Edge(center,t+1,t,j==0);
            }
            else
            {
                Tri(t,t+row,t+1);
                Tri(t+1,t+row,t+row+1);
            }
        }
        var mesh=new Mesh{name="Terrain "+x0+" "+z0};
        mesh.SetVertices(v);
        mesh.SetNormals(normals);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateTangents();
        return mesh;
    }

    void SetSurface(TerrainCell cell,bool detailed)
    {
        var old=cell.filter.sharedMesh;
        var mesh=Surface(cell.x,cell.z,detailed?2:8);
        cell.filter.sharedMesh=mesh;
        if (cell.collider) cell.collider.sharedMesh=mesh;
        cell.detailed=detailed;
        mesh.UploadMeshData(true);
        if(old) Destroy(old);
    }

    readonly List<TerrainCell> streaming=new();

    void TerrainTile(int x0,int z0,int step,Material mat,bool solid)
    {
        var tile=new GameObject("Tile "+x0+" "+z0);
        tile.transform.SetParent(transform,false);
        tile.AddComponent<MeshRenderer>().sharedMaterial=mat;
        var cell=new TerrainCell{x=x0,z=z0,filter=tile.AddComponent<MeshFilter>()};
        if(solid)cell.collider=tile.AddComponent<MeshCollider>();
        terrain.Add(cell);
        bool stream=solid && !MissionTile(x0+64,z0+64);
        if(stream)streaming.Add(cell);
        SetSurface(cell,!stream && step==2);
    }

    void UpdateTerrain(Vector3 observer)
    {
        // At most one recook per frame. A hysteresis band prevents flicker on the edge.
        for(int j=0;j<streaming.Count;j++)
        {
            var cell=streaming[cursor];
            cursor=(cursor+1)%streaming.Count;
            float dx=observer.x-cell.x-64, dz=observer.z-cell.z-64;
            bool fine=dx*dx+dz*dz<(cell.detailed?765*765:670*670);
            if(cell.detailed==fine)continue;
            SetSurface(cell,fine);
            break;
        }
    }

    static bool MissionTile(int x,int z)
    {
        // Keep the tunnel, bridge decks, patrol pads and the initial village sightline exact.
        if (x>=-704 && x<=-192 && z>=-192 && z<=576) return true;
        if (Mathf.Abs(x)<128 || Mathf.Abs(z)<128) return true;
        if (x>=192 && x<=448 && z>=-448 && z<=448) return true;
        if (x< -192 && x>=-576 && z>=-704 && z<=-448) return true;
        return x>=448 && x<832 && z>=-64 && z<=192;
    }

    void Activate(Cell cell,bool active)
    {
        if (active==cell.active) return;
        cell.active=active;
        if(!active)
        {
            foreach(var go in cell.colliders)
            {
                go.SetActive(false);
                pool[go.name].Push(go);
            }
            cell.colliders.Clear();
            return;
        }
        foreach(var entry in cell.instances)
        {
            Item i=entry.item;
            if(i.solid==0)continue;
            if(!pool.TryGetValue(i.k,out var stack))pool[i.k]=stack=new Stack<GameObject>();
            GameObject go;
            if(stack.Count!=0) go=stack.Pop();
            else
            {
                go=new GameObject(i.k);
                go.transform.SetParent(transform,false);
                if(entry.model.kind==1)
                {
                    var trunk=go.AddComponent<CapsuleCollider>();
                    trunk.radius=.24f;trunk.height=7;trunk.center=Vector3.up*3.25f;
                }
                else
                {
                    var m=entry.model;
                    var shape=new GameObject("Rock").transform;
                    shape.SetParent(go.transform,false);
                    shape.localRotation=m.basis[2].rotation;
                    shape.localScale=m.basis[2].lossyScale;
                    shape.gameObject.AddComponent<MeshCollider>().sharedMesh=m.mesh[2];
                }
            }
            go.transform.localPosition=i.Position;
            go.transform.localRotation=i.Rotation;
            go.transform.localScale=i.Scale;
            go.SetActive(true);
            cell.colliders.Add(go);
        }
    }

    void LateUpdate()
    {
        if (!viewer || !viewer.isActiveAndEnabled) viewer=Camera.main;
        if (!viewer) return;
        Vector3 eye=viewer.transform.position;
        Vector3 observer=player?player.position:eye;
        UpdateTerrain(observer);
        float zoom=Mathf.Clamp(60f/viewer.fieldOfView,1,5);
        GeometryUtility.CalculateFrustumPlanes(viewer,planes);
        Ray sight=viewer.ViewportPointToRay(new Vector3(.5f,.5f));
        foreach (var cell in cells.Values)
        {
            float near=cell.bounds.SqrDistance(observer);
            if (!preview)
            {
                // Retain distant cover along a scoped shot while a round is in flight.
                if (near<=1100*1100 && cell.bounds.IntersectRay(sight))
                    cell.holdUntil=Time.time+4f;
                Activate(cell,near<(cell.active?220*220:180*180) || cell.holdUntil>Time.time);
            }
            if (near>1100*1100 || (near>90*90&&!GeometryUtility.TestPlanesAABB(planes,cell.bounds))) continue;
            foreach (var e in cell.instances)
            {
                var model=e.model;
                bool small=model.kind==2;
                float dist=(e.item.Position-eye).sqrMagnitude/(zoom*zoom);
                if(dist>(small?125*125:1080*1080)) continue;
                int lod=dist<(small?14*14:33*33)?0:dist<(small?45*45:152*152)?1:2;
                var matrix=e.matrix;
                if (model.kind<3 && lod<2)
                    matrix.m01+=(small?.067f:.006f)*Mathf.Sin(Time.time*1.75f+matrix.m03*.45f+matrix.m23*.33f);
                model.batches[lod][model.count[lod]++]=matrix*model.basis[lod];
                if(model.count[lod]==256) model.Flush(lod);
            }
        }
        foreach(var model in models.Values)
            for(int i=0;i<3;i++) model.Flush(i);
    }

    void OnDestroy()
    {
        foreach(var cell in terrain) if(cell.filter && cell.filter.sharedMesh) Destroy(cell.filter.sharedMesh);
    }
}
