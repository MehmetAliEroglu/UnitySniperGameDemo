using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Operations;

// Everything that seeded regions and the refreshed story maps have in common:
// asset catalogue, texture arrays, instanced batches, levels of detail, windows and collision hulls.
// Where things stand is decided by the derived class.
public abstract class LivingScenery : MonoBehaviour
{
    protected const string Pref="Living/";
    protected static readonly string[] Sheets={"Leaf_C","Leaf_N","Card_C","Card_N"};
    protected sealed class Batch
    {
        public Mesh mesh;
        public Matrix4x4 basis;
        public Material material;
        public int count;
        public ShadowCastingMode shadow=ShadowCastingMode.On;
        public readonly Matrix4x4[] buffer=new Matrix4x4[256];
        public void Add(Matrix4x4 m)
        {
            buffer[count++]=m*basis;
            if(count==buffer.Length)Flush();
        }
        public void Flush()
        {
            if(count==0)return;
            if(SystemInfo.supportsInstancing)Graphics.DrawMeshInstanced(mesh,0,material,buffer,count,null,shadow,true,0,null,LightProbeUsage.Off);
            else for(int j=0;j<count;j++)Graphics.DrawMesh(mesh,buffer[j],material,0,null,0,null,shadow);
            count=0;
        }
    }
    protected sealed class Entry
    {
        public Batch[] lod=new Batch[4];
        public Mesh solid;        // hand made collision hull (_LC)
        public bool tree,rock;
    }
    protected struct Item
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
    protected readonly Dictionary<string,Entry> models=new();
    protected readonly List<Batch> batches=new();
    protected readonly Plane[] planes=new Plane[6];
    protected readonly List<Mesh> ownMeshes=new();
    readonly List<Material> materials=new();
    Texture2DArray skin,relief;
    Camera replay;
    protected Camera cam;
    protected Transform eye;
    protected int tier;
    protected Material NewMat(string shader)
    {
        var mat=new Material(Resources.Load<Shader>(Pref+shader)){enableInstancing=true};
        materials.Add(mat);
        return mat;
    }
    // Every tiling surface shares two texture arrays, so a whole building is a single draw.
    // Slices are copied on the GPU; Low skips the largest mip and quarters the memory.
    Texture2DArray Stack(string suffix,bool linear)
    {
        Texture2DArray array=null;int skip=tier==0?1:0;
        for(int k=0;k<LivingPlans.Skins.Length;k++)
        {
            string path=Pref+"Skin/"+LivingPlans.Skins[k]+suffix;
            var t=Resources.Load<Texture2D>(path);
            if(!t)throw new InvalidOperationException("Skin "+path);
            if(!array)
            {
                array=new Texture2DArray(t.width>>skip,t.height>>skip,LivingPlans.Skins.Length,t.format,t.mipmapCount-skip,linear)
                    {name="Living"+suffix,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=tier==0?2:tier==1?4:8};
                array.Apply(false,true);
            }
            if(t.width>>skip!=array.width||t.format!=array.format||t.mipmapCount-skip!=array.mipmapCount)throw new InvalidOperationException("Skin import "+path);
            for(int mip=0;mip<array.mipmapCount;mip++)Graphics.CopyTexture(t,0,mip+skip,array,k,mip);
        }
        return array;
    }
    protected void Skins()
    {
        if((SystemInfo.copyTextureSupport&CopyTextureSupport.DifferentTypes)==0)throw new InvalidOperationException("Texture arrays unsupported");
        skin=Stack("_C",false);relief=Stack("_N",true);
        var traits=new Vector4[64];Array.Copy(LivingPlans.Traits,traits,LivingPlans.Traits.Length);
        Shader.SetGlobalVectorArray("_LWTrait",traits);
    }
    protected void Dress(Material m,int biome)
    {
        m.SetTexture("_Skin",skin);m.SetTexture("_Relief",relief);
        m.SetFloat("_Biome",biome);m.SetFloat("_Tier",tier);
    }
    protected Material Skin(int kind,int biome,string cards="Card")
    {
        var m=NewMat("Surface");Dress(m,biome);
        if(kind==6)foreach(string tail in new[]{"","N"})
        {
            string end=tail==""?"_C":"_N";
            m.SetTexture("_Leaf"+tail,Resources.Load<Texture2D>(Pref+"Leaf"+end));m.SetTexture("_Card"+tail,Resources.Load<Texture2D>(Pref+cards+end));
        }
        m.SetFloat("_Kind",kind);m.SetFloat("_Cull",kind==0||kind==5?2:0);
        return m;
    }
    // Registers every model of one FBX. The axis markers make the result independent of importer conventions.
    protected void Read(string file,Func<string,Material> pick)
    {
        var prefab=Resources.Load<GameObject>(Pref+file);
        if(!prefab)throw new InvalidOperationException("Models "+file);
        Transform root=prefab.transform;
        var north=root.Find("North").localPosition;var top=root.Find("Up").localPosition;
        var axis=Matrix4x4.TRS(Vector3.zero,Quaternion.Inverse(Quaternion.LookRotation(north,top)),Vector3.one/north.magnitude);
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            int k=f.name.LastIndexOf("_L",StringComparison.Ordinal);if(k<0)continue;
            string id=f.name.Substring(0,k);
            var m=pick(id);if(!m)continue;
            if(!models.TryGetValue(id,out var e))models[id]=e=new Entry{tree=id.StartsWith("Tree"),rock=id.StartsWith("Rock")};
            if(f.name[k+2]=='C'){e.solid=f.sharedMesh;continue;}
            int lod=f.name[k+2]-'0';
            var batch=new Batch{mesh=f.sharedMesh,basis=axis*root.worldToLocalMatrix*f.transform.localToWorldMatrix,material=m};
            // Shadow maps reach 50 m; distant detail and ground cover would only cost time there.
            if(lod>1||id=="Pane"||file=="Floor"&&(lod>0||tier<2))batch.shadow=ShadowCastingMode.Off;
            e.lod[lod]=batch;batches.Add(batch);
        }
    }
    protected void Complete()
    {
        foreach(var e in models.Values)foreach(var b in e.lod)if(b==null||!b.mesh)throw new InvalidOperationException("LOD missing");
    }
    public static int ShellLevel(float d)=>d<65?0:d<154?1:d<420?2:3;
    public static int DetailLevel(float metres,float zoom,bool floor)
    {
        float d=metres/Mathf.Max(1,zoom);
        return floor?(d<13?0:d<31?1:d<61?2:3):(d<43?0:d<119?1:d<295?2:3);
    }
    // The camera that is actually on screen: the bullet camera while it flies, the player's otherwise.
    protected float Look(out Vector3 pos)
    {
        Camera c=cam;
        var b=BulletCamera.Instance;
        if(b&&b.IsActive)
        {
            if(!replay||replay.gameObject!=b.gameObject)replay=b.GetComponent<Camera>();
            if(replay&&replay.enabled)c=replay;
        }
        pos=c.transform.position;
        GeometryUtility.CalculateFrustumPlanes(c,planes);
        return Mathf.Clamp(.57735f/Mathf.Tan(c.fieldOfView*Mathf.Deg2Rad*.5f),1,20);
    }
    protected GameObject Node(string id,Vector3 p)
    {
        var g=new GameObject(id);
        g.transform.SetParent(transform,false);g.transform.position=p;
        return g;
    }
    protected GameObject Prop(string id,Vector3 p,bool visible=true,bool solid=false)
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
    protected static void Box(GameObject g,Vector3 c,Vector3 size)
    {
        var b=g.AddComponent<BoxCollider>();b.center=c;b.size=size;
    }
    protected Light Bulb(Transform parent,Vector3 local,float radius)
    {
        var lamp=Node("Amber",Vector3.zero);
        lamp.transform.SetParent(parent,false);lamp.transform.localPosition=local;
        var l=lamp.AddComponent<Light>();l.color=new Color(1,.58f,.26f);l.range=radius;
        l.intensity=3;l.shadows=LightShadows.None;l.enabled=false;
        return l;
    }
    protected GameObject Hull(Entry e,Transform parent,Vector3 p,float yaw,float scale)
    {
        var hull=Node("Hull",Vector3.zero);var b=e.lod[0].basis;var turn=Quaternion.Euler(0,yaw,0);
        hull.transform.SetParent(parent,false);
        hull.transform.position=p+turn*(Vector3)b.GetColumn(3)*scale;
        hull.transform.rotation=turn*b.rotation;hull.transform.localScale=b.lossyScale*scale;
        hull.AddComponent<MeshCollider>().sharedMesh=e.solid;
        return hull;
    }
    // One pane and two gathered curtains. The curtains hang behind the glass, always on the room's side.
    protected void Window(Matrix4x4 home,LivingPlans.Opening o,bool broken,int level,bool drapes)
    {
        var turn=Quaternion.Euler(0,o.yaw,0);
        if(!broken)models["Pane"].lod[0].Add(home*Matrix4x4.TRS(o.p,turn,new Vector3(o.w,o.h,1)));
        if(!o.cloth||!drapes)return;
        Vector3 inward=turn*Vector3.forward;
        if(Vector3.Dot(inward,o.p-Vector3.up*o.p.y)>0)inward=-inward;
        Vector3 across=turn*Vector3.right;
        float wide=o.w*.30f;
        foreach(int side in new[]{-1,1})
        {
            Vector3 at=o.p+inward*.23f+across*(side*o.w*.40f-wide*.5f)-Vector3.up*(o.h*.5f+.10f);
            models["Curtain"].lod[level].Add(home*Matrix4x4.TRS(at,turn,new Vector3(wide/1.1f,(o.h+.2f)/1.52f,1)));
        }
    }
    // Same soft sprite that the weather already uses.
    protected Material SoftParticle()
    {
        var probe=WeatherFX.Create(WeatherFX.Kind.Dust,transform);
        var m=probe.GetComponentInChildren<ParticleSystemRenderer>().sharedMaterial;
        Destroy(probe.gameObject);return m;
    }
    protected void Dispose()
    {
        foreach(var m in materials)if(m)Destroy(m);
        foreach(var m in ownMeshes)if(m)Destroy(m);
        if(skin)Destroy(skin);if(relief)Destroy(relief);
    }
}
