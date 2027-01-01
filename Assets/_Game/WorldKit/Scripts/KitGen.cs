using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Kit;

// Helpers for everything that is computed and never saved: names start with "~", meshes die with their object.
public static class KitGen
{
    // DontSave objects outlive a scene change, so the running game must not use the flag.
    public static HideFlags Flags=>Application.isPlaying?HideFlags.None:HideFlags.DontSave|HideFlags.NotEditable;
    public static HideFlags MeshFlags=>Application.isPlaying?HideFlags.None:HideFlags.DontSave;
    public static void Kill(Object o)
    {
        if(!o)return;
        if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);
    }
    /// Removes generated children, also those that a duplicated object or a script reload left behind.
    public static void Clear(Transform host)
    {
        for(int i=host.childCount-1;i>=0;i--)
        {
            var c=host.GetChild(i);if(c.name.Length>0&&c.name[0]=='~')Drop(c.gameObject);
        }
    }
    public static void Drop(GameObject go)
    {
        if(!go)return;
        foreach(var f in go.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh&&f.sharedMesh.name.Length>0&&f.sharedMesh.name[0]=='~')Kill(f.sharedMesh);
        if(Application.isPlaying)go.transform.SetParent(null,false);
        Kill(go);
    }
    /// For OnDestroy: the children go with their parent, their meshes would stay.
    public static void Free(Transform host)
    {
        foreach(var f in host.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh&&f.sharedMesh.name.Length>0&&f.sharedMesh.name[0]=='~')Kill(f.sharedMesh);
    }
    public static Transform Node(Transform host,string name)
    {
        var go=new GameObject("~"+name){hideFlags=Flags};go.transform.SetParent(host,false);return go.transform;
    }
    public static void Mark(GameObject go){foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.hideFlags=Flags;}
    /// The look of a game prefab while the world is being built: nothing on it runs, shines or sounds.
    public static GameObject Preview(GameObject prefab,Transform host,string name)
    {
        var go=Object.Instantiate(prefab,host,false);go.name="~"+name;go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;
        foreach(var b in go.GetComponentsInChildren<Behaviour>(true))if(b is MonoBehaviour||b is Light||b is Camera||b is AudioSource)b.enabled=false;
        foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var r in go.GetComponentsInChildren<Rigidbody>(true))r.isKinematic=true;
        Mark(go);return go;
    }
    public static Vector3 V(System.Numerics.Vector3 p)=>new Vector3(p.X,p.Y,p.Z);
    public static Mesh ToMesh(Shape s,string name)
    {
        int n=s.v.Count;if(n==0||s.t.Count==0)return null;
        var v=new Vector3[n];var m=new Vector3[n];var uv=new Vector2[n];var code=new Vector2[n];var c=new Color[n];
        for(int i=0;i<n;i++)
        {
            v[i]=V(s.v[i]);m[i]=V(s.n[i]);uv[i]=new Vector2(s.uv[i].X,s.uv[i].Y);code[i]=new Vector2(s.code[i].X,s.code[i].Y);
            var t=s.tint[i];c[i]=new Color(t.X,t.Y,t.Z,t.W);
        }
        var mesh=new Mesh{name="~"+name,indexFormat=n>65000?IndexFormat.UInt32:IndexFormat.UInt16,hideFlags=MeshFlags};
        mesh.vertices=v;mesh.normals=m;mesh.uv=uv;mesh.uv2=code;mesh.colors=c;mesh.SetTriangles(s.t,0);mesh.RecalculateBounds();
        return mesh;
    }
    /// Generated geometry is written in the land's own frame, whatever the object that owns it has been turned or scaled by.
    public static Transform World(Transform host,string name,Vector3 origin)
    {
        var t=Node(host,name);t.SetPositionAndRotation(origin,Quaternion.identity);
        var s=host.lossyScale;t.localScale=new Vector3(1/Safe(s.x),1/Safe(s.y),1/Safe(s.z));return t;
    }
    static float Safe(float v)=>Mathf.Abs(v)<1e-4f?1:v;
    public static Transform Show(Transform host,Shape s,string name,Material mat,bool solid,bool shadow,Vector3 origin)
    {
        var mesh=ToMesh(s,name);if(!mesh)return null;
        var t=World(host,name,origin);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;if(!shadow)r.shadowCastingMode=ShadowCastingMode.Off;
        if(solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
        return t;
    }
}
