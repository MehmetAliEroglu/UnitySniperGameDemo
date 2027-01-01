using System;
using System.Collections.Generic;
using UnityEngine;

// Every model the kit can use, whichever FBX it comes from. Builds an object with four levels of detail,
// the same way for the saved prefabs and for fence panels that a line repeats while it is being drawn.
public static class KitShelf
{
    public sealed class Model
    {
        public string id;
        public readonly Mesh[] lod=new Mesh[4];
        public Mesh solid;
        public Matrix4x4 basis;
        public Bounds box;                       // metres, after the axis correction
        public KitLook.Cloth cloth;
        public bool tree,rock;
    }
    public static readonly string[] Files={"Living/Grove","Living/Floor","Living/Village","Living/Rooms","Living/Street","Living/Alpine","Kit/Front"};
    static readonly Dictionary<string,Model> models=new();
    static bool loaded;
    public static void Forget(){models.Clear();loaded=false;}
    public static IEnumerable<string> Ids{get{Load();return models.Keys;}}
    public static Model Find(string id){Load();return models.TryGetValue(id,out var m)&&m.lod[0]?m:null;}
    static void Load()
    {
        if(loaded)return;
        bool all=true;
        foreach(string file in Files)all&=Read(file);
        loaded=all&&models.Count>0;
    }
    static bool Read(string file)
    {
        var prefab=Resources.Load<GameObject>(file);if(!prefab)return false;
        var root=prefab.transform;var n=root.Find("North");var u=root.Find("Up");if(!n||!u)return false;
        // The axis markers make the result independent of importer conventions.
        var axis=Matrix4x4.TRS(Vector3.zero,Quaternion.Inverse(Quaternion.LookRotation(n.localPosition,u.localPosition)),Vector3.one/n.localPosition.magnitude);
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            int k=f.name.LastIndexOf("_L",StringComparison.Ordinal);if(k<0||!f.sharedMesh)continue;
            string id=f.name.Substring(0,k);
            if(!models.TryGetValue(id,out var m))
            {
                bool flora=file=="Living/Grove"||file=="Living/Floor";
                models[id]=m=new Model{id=id,tree=id.StartsWith("Tree")||id.StartsWith("Fir"),rock=id.StartsWith("Rock")||id.StartsWith("Crag"),
                    cloth=id=="Flag"||id=="Curtain"?KitLook.Cloth.Fabric:id=="Pane"?KitLook.Cloth.Pane:id.StartsWith("Fir")?KitLook.Cloth.Frost:flora?KitLook.Cloth.Flora:KitLook.Cloth.Main};
            }
            if(f.name[k+2]=='C'){m.solid=f.sharedMesh;continue;}
            int level=f.name[k+2]-'0';if(level<0||level>3)continue;
            m.lod[level]=f.sharedMesh;
            if(level!=0)continue;
            m.basis=axis*root.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var b=f.sharedMesh.bounds;m.box=new Bounds(m.basis.MultiplyPoint3x4(b.center),Vector3.zero);
            for(int c=0;c<8;c++)m.box.Encapsulate(m.basis.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((c&1)*2-1,(c&2)-1,(c&4)*.5f-1))));
        }
        return true;
    }
    static Transform Child(Transform parent,string name,Model m)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);
        t.localPosition=m.basis.GetColumn(3);t.localRotation=m.basis.rotation;t.localScale=m.basis.lossyScale;
        return t;
    }
    // Distances in metres at which a cheaper version takes over, and the one at which the model disappears.
    public static LODGroup Levels(GameObject root,Model m,float[] metres)
    {
        var lods=new LOD[4];float size=Mathf.Max(m.box.size.x,Mathf.Max(m.box.size.y,m.box.size.z)),last=1;
        var mat=KitLook.Get(m.cloth);
        for(int k=0;k<4;k++)
        {
            var t=Child(root.transform,"L"+k,m);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m.lod[k]?m.lod[k]:m.lod[0];
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            if(k>1||m.cloth==KitLook.Cloth.Pane)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            float h=Mathf.Min(last*.9f,size/(1.1547f*metres[k]));lods[k]=new LOD(h,new Renderer[]{r});last=h;
        }
        var g=root.AddComponent<LODGroup>();g.SetLODs(lods);g.localReferencePoint=m.box.center;g.size=size;
        return g;
    }
    static float[] Reach(Model m)
    {
        float size=Mathf.Max(m.box.size.x,Mathf.Max(m.box.size.y,m.box.size.z));
        if(m.tree)return new[]{43f,119,295,1700};
        if(size>6)return new[]{65f,154,420,2200};
        float f=Mathf.Clamp(size/1.6f,.3f,1);
        return new[]{43*f,119*f,295*f,Mathf.Clamp(size*420,130,1400)};
    }
    public enum Solid { None, Model, Trunk }
    /// Null when the model is not there. The object carries no script; callers add what it needs.
    public static GameObject Build(string id,Transform parent,Solid solid=Solid.Model)
    {
        var m=Find(id);if(m==null)return null;
        var root=new GameObject(id);root.transform.SetParent(parent,false);
        Levels(root,m,Reach(m));
        if(solid!=Solid.None)Collide(root,m);
        return root;
    }
    public static void Collide(GameObject root,Model m)
    {
        if(m.tree)
        {
            var c=root.AddComponent<CapsuleCollider>();c.radius=.17f;c.height=4.4f;c.center=Vector3.up*2;
        }
        else if(m.solid)
        {
            var t=Child(root.transform,"Katı",m);t.gameObject.AddComponent<MeshCollider>().sharedMesh=m.solid;
        }
        else
        {
            var c=root.AddComponent<BoxCollider>();c.center=m.box.center;c.size=Vector3.Scale(m.box.size,m.rock?new Vector3(.78f,.9f,.78f):Vector3.one);
        }
    }
    /// Hull and mesh without detail levels: room colliders, edit-time forests.
    public static GameObject Single(string id,Transform parent,int level,bool hull)
    {
        var m=Find(id);if(m==null)return null;
        var t=Child(parent,id,m);
        if(hull){if(m.solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=m.solid;return t.gameObject;}
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=m.lod[level]?m.lod[level]:m.lod[0];
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=KitLook.Get(m.cloth);
        return t.gameObject;
    }
}
