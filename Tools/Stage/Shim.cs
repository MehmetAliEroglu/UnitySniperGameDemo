// Just enough of UnityEngine to run the real WorldBuilder, WorldKit and LivingStage without Unity.
// Transforms, meshes, colliders, resources and draw calls behave; looks, physics steps and sound do not exist.
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public struct Vector2 { public float x,y; public Vector2(float a,float b){x=a;y=b;} public static Vector2 zero=>default; }
    public struct Vector2Int { public int x,y; public Vector2Int(int a,int b){x=a;y=b;} }
    public struct Vector4 { public float x,y,z,w; public Vector4(float a,float b,float c,float d){x=a;y=b;z=c;w=d;} public static implicit operator Vector3(Vector4 v)=>new Vector3(v.x,v.y,v.z); public static implicit operator Vector4(Vector3 v)=>new Vector4(v.x,v.y,v.z,0); public static Vector4 zero=>default; }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float a,float b,float c=0){x=a;y=b;z=c;}
        public static Vector3 zero=>default; public static Vector3 one=>new(1,1,1); public static Vector3 up=>new(0,1,0); public static Vector3 down=>new(0,-1,0);
        public static Vector3 right=>new(1,0,0); public static Vector3 forward=>new(0,0,1); public static Vector3 back=>new(0,0,-1); public static Vector3 left=>new(-1,0,0);
        public float sqrMagnitude=>x*x+y*y+z*z; public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized{get{float m=magnitude;return m>1e-5f?this/m:zero;}}
        public void Normalize(){this=normalized;}
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z); public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator-(Vector3 a)=>new(-a.x,-a.y,-a.z); public static Vector3 operator*(Vector3 a,float k)=>new(a.x*k,a.y*k,a.z*k); public static Vector3 operator*(float k,Vector3 a)=>a*k; public static Vector3 operator/(Vector3 a,float k)=>new(a.x/k,a.y/k,a.z/k);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z; public static Vector3 Cross(Vector3 a,Vector3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude; public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t); public static Vector3 Scale(Vector3 a,Vector3 b)=>new(a.x*b.x,a.y*b.y,a.z*b.z);
        public static Vector3 ClampMagnitude(Vector3 v,float m)=>v.magnitude>m?v.normalized*m:v;
        public static implicit operator Vector2(Vector3 v)=>new(v.x,v.y);
        public override string ToString()=>FormattableString.Invariant($"({x:0.##}, {y:0.##}, {z:0.##})");
    }
    public struct Color { public float r,g,b,a; public Color(float x,float y,float z,float w=1){r=x;g=y;b=z;a=w;} public static Color white=>new(1,1,1); public static Color red=>new(1,0,0); public static Color black=>new(0,0,0); public static Color operator*(Color c,float k)=>new(c.r*k,c.g*k,c.b*k,c.a*k); public static Color operator*(Color c,Color k)=>new(c.r*k.r,c.g*k.g,c.b*k.b,c.a*k.a); public static Color Lerp(Color a,Color b,float t)=>new(a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t,a.a+(b.a-a.a)*t); }
    public static class ColorUtility { public static string ToHtmlStringRGBA(Color c)=>FormattableString.Invariant($"{c.r:0.000}{c.g:0.000}{c.b:0.000}{c.a:0.0}"); public static string ToHtmlStringRGB(Color c)=>ToHtmlStringRGBA(c); }
    public struct Rect { public float xMin,yMin,width,height; public Rect(float a,float b,float w,float h){xMin=a;yMin=b;width=w;height=h;} public float xMax=>xMin+width; public float yMax=>yMin+height; public bool Contains(Vector2 p)=>p.x>=xMin&&p.x<xMax&&p.y>=yMin&&p.y<yMax; }
    public static class Mathf
    {
        public const float PI=MathF.PI,Deg2Rad=PI/180,Rad2Deg=180/PI;
        public static float Sin(float v)=>MathF.Sin(v); public static float Cos(float v)=>MathF.Cos(v); public static float Tan(float v)=>MathF.Tan(v); public static float Sqrt(float v)=>MathF.Sqrt(v); public static float Atan2(float a,float b)=>MathF.Atan2(a,b);
        public static float Abs(float v)=>Math.Abs(v); public static float Min(float a,float b)=>a<b?a:b; public static float Max(float a,float b)=>a>b?a:b; public static int Min(int a,int b)=>a<b?a:b; public static int Max(int a,int b)=>a>b?a:b;
        public static float Clamp(float v,float a,float b)=>v<a?a:v>b?b:v; public static int Clamp(int v,int a,int b)=>v<a?a:v>b?b:v; public static float Clamp01(float v)=>Clamp(v,0,1); public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static int RoundToInt(float v)=>(int)Math.Round(v); public static int CeilToInt(float v)=>(int)MathF.Ceiling(v); public static int FloorToInt(float v)=>(int)MathF.Floor(v); public static float Ceil(float v)=>MathF.Ceiling(v); public static float MoveTowards(float a,float b,float d)=>Math.Abs(b-a)<=d?b:a+Math.Sign(b-a)*d; public static float Sign(float v)=>v<0?-1:1;
    }
    public struct Quaternion
    {
        public float x,y,z,w; public Quaternion(float a,float b,float c,float d){x=a;y=b;z=c;w=d;}
        public static Quaternion identity=>new(0,0,0,1);
        static Quaternion Axis(Vector3 a,float deg){float h=deg*Mathf.Deg2Rad*.5f,s=MathF.Sin(h);return new(a.x*s,a.y*s,a.z*s,MathF.Cos(h));}
        public static Quaternion Euler(float x,float y,float z)=>Axis(Vector3.up,y)*Axis(Vector3.right,x)*Axis(Vector3.forward,z); public static Quaternion Euler(Vector3 e)=>Euler(e.x,e.y,e.z);
        public static Quaternion operator*(Quaternion a,Quaternion b)=>new(a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w,a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z);
        public static Vector3 operator*(Quaternion q,Vector3 v){var u=new Vector3(q.x,q.y,q.z);var t=Vector3.Cross(u,v)*2;return v+t*q.w+Vector3.Cross(u,t);}
        public static Quaternion Inverse(Quaternion q)=>new(-q.x,-q.y,-q.z,q.w); public static Quaternion RotateTowards(Quaternion a,Quaternion b,float d)=>b;
        public static Quaternion LookRotation(Vector3 f,Vector3? up=null)=>Basis(Vector3.Cross(up??Vector3.up,f).normalized,default,f.normalized);
        public static Quaternion Basis(Vector3 r,Vector3 _,Vector3 f)
        {
            var u=Vector3.Cross(f,r);float t=r.x+u.y+f.z;Quaternion q;
            if(t>0){float s=MathF.Sqrt(t+1)*2;q=new((u.z-f.y)/s,(f.x-r.z)/s,(r.y-u.x)/s,s/4);}
            else if(r.x>u.y&&r.x>f.z){float s=MathF.Sqrt(1+r.x-u.y-f.z)*2;q=new(s/4,(u.x+r.y)/s,(f.x+r.z)/s,(u.z-f.y)/s);}
            else if(u.y>f.z){float s=MathF.Sqrt(1+u.y-r.x-f.z)*2;q=new((u.x+r.y)/s,s/4,(f.y+u.z)/s,(f.x-r.z)/s);}
            else{float s=MathF.Sqrt(1+f.z-r.x-u.y)*2;q=new((f.x+r.z)/s,(f.y+u.z)/s,s/4,(r.y-u.x)/s);}
            return q;
        }
    }
    public struct Matrix4x4
    {
        public Vector3 a,b,c,d;       // columns; the last row is always 0 0 0 1
        public static Matrix4x4 identity=>TRS(default,Quaternion.identity,Vector3.one);
        public static Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s)=>new(){a=q*Vector3.right*s.x,b=q*Vector3.up*s.y,c=q*Vector3.forward*s.z,d=p};
        public static Matrix4x4 Translate(Vector3 p)=>TRS(p,Quaternion.identity,Vector3.one);
        public Vector3 MultiplyVector(Vector3 v)=>a*v.x+b*v.y+c*v.z; public Vector3 MultiplyPoint3x4(Vector3 v)=>MultiplyVector(v)+d;
        public static Matrix4x4 operator*(Matrix4x4 m,Matrix4x4 n)=>new(){a=m.MultiplyVector(n.a),b=m.MultiplyVector(n.b),c=m.MultiplyVector(n.c),d=m.MultiplyPoint3x4(n.d)};
        public Vector4 GetColumn(int i){var v=i==0?a:i==1?b:i==2?c:d;return new(v.x,v.y,v.z,i==3?1:0);}
        public Vector3 lossyScale=>new(a.magnitude,b.magnitude,c.magnitude); public Quaternion rotation=>Quaternion.Basis(a.normalized,b.normalized,c.normalized);
        public Matrix4x4 inverse{get{float det=Vector3.Dot(a,Vector3.Cross(b,c));var r=Vector3.Cross(b,c)/det;var s=Vector3.Cross(c,a)/det;var t=Vector3.Cross(a,b)/det;var m=new Matrix4x4{a=new(r.x,s.x,t.x),b=new(r.y,s.y,t.y),c=new(r.z,s.z,t.z)};m.d=-m.MultiplyVector(d);return m;}}
    }
    public struct Bounds
    {
        public Vector3 center,extents; public Bounds(Vector3 c,Vector3 s){center=c;extents=s*.5f;}
        public Vector3 size{get=>extents*2;set=>extents=value*.5f;} public Vector3 min=>center-extents; public Vector3 max=>center+extents;
        public void Encapsulate(Vector3 p){var a=min;var b=max;a=new(Math.Min(a.x,p.x),Math.Min(a.y,p.y),Math.Min(a.z,p.z));b=new(Math.Max(b.x,p.x),Math.Max(b.y,p.y),Math.Max(b.z,p.z));center=(a+b)*.5f;extents=(b-a)*.5f;}
        public void Expand(Vector3 v)=>extents+=v*.5f; public void Expand(float v)=>Expand(new Vector3(v,v,v));
        public float SqrDistance(Vector3 p){var d=p-center;var q=new Vector3(Math.Max(0,Math.Abs(d.x)-extents.x),Math.Max(0,Math.Abs(d.y)-extents.y),Math.Max(0,Math.Abs(d.z)-extents.z));return q.sqrMagnitude;}
    }
    public struct Plane { public Vector3 normal; public float distance; }
    public static class GeometryUtility
    {
        public static void CalculateFrustumPlanes(Camera c,Plane[] p)
        {
            var t=c.transform;var o=t.position;float v=MathF.Tan(c.fieldOfView*Mathf.Deg2Rad*.5f),h=v*c.aspect;
            Vector3 f=t.forward,r=t.right,u=t.up;var n=new[]{(f*h+r).normalized,(f*h-r).normalized,(f*v+u).normalized,(f*v-u).normalized,f,-f};
            for(int i=0;i<6;i++)p[i]=new(){normal=n[i],distance=i==5?Vector3.Dot(f,o)+c.farClipPlane:-Vector3.Dot(n[i],o)};
        }
        public static bool TestPlanesAABB(Plane[] p,Bounds b){foreach(var q in p)if(Vector3.Dot(q.normal,b.center)+q.distance+Math.Abs(q.normal.x)*b.extents.x+Math.Abs(q.normal.y)*b.extents.y+Math.Abs(q.normal.z)*b.extents.z<0)return false;return true;}
    }

    public class Object
    {
        string label=""; public virtual string name{get=>label;set=>label=value;} public bool gone;
        public static implicit operator bool(Object o)=>o is not null&&!o.gone;
        public static void Destroy(Object o){if(o is null)return;o.gone=true;if(o is GameObject g){World.Remove(g);foreach(var c in g.parts)c.Call("OnDestroy");}else if(o is Component c)c.gameObject.parts.Remove(c);}
        public static void DestroyImmediate(Object o)=>Destroy(o);
        public static T Instantiate<T>(T o,Transform parent=null) where T:Object{var g=World.Clone(o as GameObject);g.transform.SetParent(parent,false);return g as T;}
        public static T FindAnyObjectByType<T>() where T:Object=>World.All.SelectMany(g=>g.parts).OfType<T>().FirstOrDefault();
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T:Object=>World.All.SelectMany(g=>g.parts).OfType<T>().ToArray();
    }
    public enum FindObjectsSortMode { None }
    public static class World
    {
        public static readonly List<GameObject> All=new();
        public static void Remove(GameObject g){All.Remove(g);foreach(var t in g.transform.children.ToArray()){t.gameObject.gone=true;Remove(t.gameObject);}}
        public static GameObject Clone(GameObject s)
        {
            var g=new GameObject(s.name);var t=g.transform;var u=s.transform;t.localPosition=u.localPosition;t.localRotation=u.localRotation;t.localScale=u.localScale;
            foreach(var c in s.parts){if(c is MeshFilter f)g.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;if(c is MeshRenderer r)g.AddComponent<MeshRenderer>().sharedMaterial=r.sharedMaterial;}
            foreach(var k in u.children)Clone(k.gameObject).transform.SetParent(t,false);
            return g;
        }
    }
    public class Component : Object
    {
        public GameObject gameObject; public override string name{get=>gameObject.name;set=>gameObject.name=value;} public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>(); public bool TryGetComponent<T>(out T c) where T:class{c=GetComponent<T>();return c!=null;}
        public T[] GetComponentsInChildren<T>(bool all=false) where T:class=>gameObject.GetComponentsInChildren<T>(all); public T GetComponentInChildren<T>() where T:class=>GetComponentsInChildren<T>().FirstOrDefault();
        public void Call(string method){var m=GetType().GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.DeclaredOnly);if(m!=null)m.Invoke(this,null);}
    }
    public class Behaviour : Component { public bool enabled=true; }
    public class MonoBehaviour : Behaviour { public void Invoke(string m,float t){} }
    public class Transform : Component
    {
        public readonly List<Transform> children=new(); public Transform parent; public Vector3 localPosition,localScale=Vector3.one; public Quaternion localRotation=Quaternion.identity;
        public Matrix4x4 localToWorldMatrix{get{var m=Matrix4x4.TRS(localPosition,localRotation,localScale);return parent?parent.localToWorldMatrix*m:m;}}
        public Matrix4x4 worldToLocalMatrix=>localToWorldMatrix.inverse;
        public Vector3 position{get=>localToWorldMatrix.d;set=>localPosition=parent?parent.worldToLocalMatrix.MultiplyPoint3x4(value):value;}
        public Quaternion rotation{get=>parent?parent.rotation*localRotation:localRotation;set=>localRotation=parent?Quaternion.Inverse(parent.rotation)*value:value;}
        public Vector3 forward=>rotation*Vector3.forward; public Vector3 right=>rotation*Vector3.right; public Vector3 up=>rotation*Vector3.up;
        public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;}
        public void SetParent(Transform p,bool stay=true){if(stay)throw new NotSupportedException();if(parent)parent.children.Remove(this);parent=p;if(p is not null)p.children.Add(this);}
        public Transform Find(string n)=>children.FirstOrDefault(c=>c.gameObject.name==n);
    }
    public enum PrimitiveType { Cube,Sphere,Cylinder }
    public class GameObject : Object
    {
        public readonly List<Component> parts=new(); public readonly Transform transform; public int layer; public bool isStatic,active=true; public bool activeSelf=>active; public SceneManagement.Scene scene;
        public GameObject(string n="",params Type[] t){name=n;transform=new Transform{gameObject=this};World.All.Add(this);}
        public void SetActive(bool v)=>active=v;
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};parts.Add(c);if(c is ParticleSystem)parts.Add(new ParticleSystemRenderer{gameObject=this});return c;}
        public T GetComponent<T>() where T:class=>typeof(T)==typeof(Transform)?transform as T:parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool all=false) where T:class{var l=new List<T>();void Go(Transform t){l.AddRange(t.gameObject.parts.OfType<T>());foreach(var c in t.children)Go(c);}Go(transform);return l.ToArray();}
        public static GameObject CreatePrimitive(PrimitiveType t){var g=new GameObject(t.ToString());var m=Shapes.Get(t);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>();if(t==PrimitiveType.Cube)g.AddComponent<BoxCollider>();else g.AddComponent<MeshCollider>().sharedMesh=m;return g;}
    }
    static class Shapes
    {
        static readonly Dictionary<PrimitiveType,Mesh> cache=new();
        public static Mesh Get(PrimitiveType t)
        {
            if(cache.TryGetValue(t,out var m))return m;var v=new List<Vector3>();var i=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);i.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
            if(t==PrimitiveType.Cube)foreach(var (p,q,r) in new[]{(Vector3.right,Vector3.up,Vector3.forward),(Vector3.up,Vector3.forward,Vector3.right),(Vector3.forward,Vector3.right,Vector3.up)})foreach(float s in new[]{-.5f,.5f}){var a=p*s;Quad(a+(q+r)*-.5f,a+(q-r)*.5f,a+(q+r)*.5f,a+(r-q)*.5f);}
            else{int n=t==PrimitiveType.Sphere?24:20,w=t==PrimitiveType.Sphere?16:1;Vector3 P(int a,int b){float u=a*MathF.Tau/n;if(t==PrimitiveType.Cylinder)return new(MathF.Cos(u)*.5f,b==0?-1:1,MathF.Sin(u)*.5f);float h=MathF.PI*b/w;return new Vector3(MathF.Sin(h)*MathF.Cos(u),-MathF.Cos(h),MathF.Sin(h)*MathF.Sin(u))*.5f;}
                for(int b=0;b<w;b++)for(int a=0;a<n;a++)Quad(P(a,b),P(a,b+1),P(a+1,b+1),P(a+1,b));if(t==PrimitiveType.Cylinder)for(int a=0;a<n;a++)foreach(int b in new[]{0,1})Quad(P(a,b),P(a+1,b),new(0,b*2-1,0),new(0,b*2-1,0));}
            m=new Mesh{name=t.ToString()};m.vertices=v.ToArray();m.triangles=i.ToArray();m.RecalculateBounds();return cache[t]=m;
        }
    }
    public class Mesh : Object
    {
        public Vector3[] vertices=Array.Empty<Vector3>(),normals; public Color[] colors; public int[] triangles=Array.Empty<int>(); public Bounds bounds; public Rendering.IndexFormat indexFormat;
        public void SetVertices(List<Vector3> v)=>vertices=v.ToArray(); public void SetTriangles(List<int> t,int s)=>triangles=t.ToArray(); public void RecalculateNormals(){}
        public void RecalculateBounds(){if(vertices.Length==0)return;bounds=new(vertices[0],default);var a=vertices[0];var b=a;foreach(var p in vertices){a=new(Math.Min(a.x,p.x),Math.Min(a.y,p.y),Math.Min(a.z,p.z));b=new(Math.Max(b.x,p.x),Math.Max(b.y,p.y),Math.Max(b.z,p.z));}bounds=new((a+b)*.5f,b-a);}
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public Material sharedMaterial; public Material[] sharedMaterials=>new[]{sharedMaterial}; public Rendering.ShadowCastingMode shadowCastingMode; public MaterialPropertyBlock block; public void GetPropertyBlock(MaterialPropertyBlock b,int i){} public void SetPropertyBlock(MaterialPropertyBlock b,int i)=>block=new MaterialPropertyBlock{colour=b.colour}; }
    public class MaterialPropertyBlock { public Color? colour; public void SetColor(string n,Color c)=>colour=c; }
    public class MeshRenderer : Renderer {}
    public class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; }
    public class Collider : Component {}
    public class BoxCollider : Collider { public Vector3 center,size=Vector3.one; }
    public class MeshCollider : Collider { public Mesh sharedMesh; }
    public class Rigidbody : Component { public float mass; public void AddTorque(Vector3 v,ForceMode m){} }
    public enum ForceMode { Impulse }
    public class Shader : Object { public static Shader Find(string n)=>new(){name=n}; public static readonly Dictionary<string,object> Globals=new(); public static void SetGlobalVector(string n,Vector4 v)=>Globals[n]=v; public static void SetGlobalVectorArray(string n,Vector4[] v)=>Globals[n]=v; }
    [Flags] public enum MaterialGlobalIlluminationFlags { RealtimeEmissive=1 }
    public class Material : Object { public Color color=Color.white; public Color? glow; public bool enableInstancing; public MaterialGlobalIlluminationFlags globalIlluminationFlags; public readonly Dictionary<string,object> set=new(); public Material(Shader s){if(!s)throw new Exception("shader");name=s.name;} public void SetColor(string n,Color c){if(n=="_BaseColor")color=c;if(n=="_EmissionColor")glow=c;} public void SetFloat(string n,float v)=>set[n]=v; public void SetVector(string n,Vector4 v)=>set[n]=v; public void SetTexture(string n,Texture t){if(!t)throw new Exception("texture "+n);} public void EnableKeyword(string n){} }
    public class Texture : Object { public int width=1024,height=1024,mipmapCount=11,anisoLevel; public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public enum TextureWrapMode { Repeat } public enum FilterMode { Trilinear } public enum TextureFormat { DXT1 }
    public class Texture2D : Texture { public TextureFormat format; }
    public class Texture2DArray : Texture { public TextureFormat format; public Texture2DArray(int w,int h,int d,TextureFormat f,int m,bool l){width=w;height=h;format=f;mipmapCount=m;} public void Apply(bool a,bool b){} }
    public static class SystemInfo { public static bool supportsInstancing=true; public static Rendering.CopyTextureSupport copyTextureSupport=Rendering.CopyTextureSupport.DifferentTypes; }
    public static class Graphics
    {
        public static Action<Mesh,Matrix4x4,Material> Drawn;
        public static void CopyTexture(Texture a,int b,int c,Texture d,int e,int f){}
        public static void DrawMeshInstanced(Mesh m,int s,Material t,Matrix4x4[] a,int n,MaterialPropertyBlock b,Rendering.ShadowCastingMode c,bool r,int l,Camera k,Rendering.LightProbeUsage u){for(int i=0;i<n;i++)Drawn?.Invoke(m,a[i],t);}
        public static void DrawMesh(Mesh m,Matrix4x4 a,Material t,int l,Camera c,int s,MaterialPropertyBlock b,Rendering.ShadowCastingMode k)=>Drawn?.Invoke(m,a,t);
    }
    public class AsyncOperation { public bool isDone=true; } public class ResourceRequest : AsyncOperation {}
    public static class Resources
    {
        public static Func<string,Type,Object> Loader; public static T Load<T>(string p) where T:Object=>Loader(p,typeof(T)) as T; public static ResourceRequest LoadAsync<T>(string p) where T:Object{if(!Load<T>(p))throw new Exception("missing "+p);return new();}
    }
    public class Camera : Behaviour { public static Camera main; public float fieldOfView=60,aspect=16f/9,farClipPlane=1500; public CameraClearFlags clearFlags; public Texture targetTexture; }
    public enum CameraClearFlags { Skybox,SolidColor }
    public enum LightType { Point,Directional,Spot } public enum LightShadows { None,Hard,Soft }
    public class Light : Behaviour { public LightType type; public Color color; public float intensity,range,spotAngle; public LightShadows shadows; }
    public enum FogMode { ExponentialSquared=3 }
    public static class RenderSettings { public static Light sun; public static bool fog; public static FogMode fogMode; public static Color fogColor,ambientSkyColor,ambientEquatorColor,ambientGroundColor; public static float fogDensity; public static Rendering.AmbientMode ambientMode; public static Material skybox; }
    public static class DynamicGI { public static void UpdateEnvironment(){} }
    public static class StaticBatchingUtility { public static void Combine(GameObject g){} }
    public static class Time { public static float time=1,deltaTime=.02f; }
    public static class Input { public static bool GetKeyDown(KeyCode k)=>false; } public enum KeyCode { K }
    public static class Debug { public static bool Quiet; public static void LogError(object o){if(!Quiet)throw new Exception(o.ToString());} public static void Log(object o)=>Console.WriteLine(o); }
    public static class PlayerPrefs { public static int Quality=2; public static int GetInt(string k,int d)=>Quality; }
    public class Keyframe { public Keyframe(float a,float b){} } public class AnimationCurve { public AnimationCurve(params Keyframe[] k){} }
    public struct GradientColorKey { public GradientColorKey(Color c,float t){} } public struct GradientAlphaKey { public GradientAlphaKey(float a,float t){} } public class Gradient { public void SetKeys(GradientColorKey[] a,GradientAlphaKey[] b){} }
    public enum ParticleSystemSimulationSpace { World } public enum ParticleSystemShapeType { Cone,Box }
    public class ParticleSystem : Component
    {
        public struct MinMaxCurve { public float constant; public MinMaxCurve(float a){constant=a;} public MinMaxCurve(float a,float b){constant=b;} public MinMaxCurve(float a,AnimationCurve c){constant=a;} public static implicit operator MinMaxCurve(float v)=>new(v); }
        public struct MinMaxGradient { public static implicit operator MinMaxGradient(Color c)=>default; public static implicit operator MinMaxGradient(Gradient g)=>default; }
        public class MainModule { public MinMaxCurve startLifetime,startSpeed,startSize,startRotation; public int maxParticles; public MinMaxGradient startColor; public ParticleSystemSimulationSpace simulationSpace; }
        public class EmissionModule { public MinMaxCurve rateOverTime; } public class ShapeModule { public ParticleSystemShapeType shapeType; public float angle,radius; public Vector3 rotation,scale; }
        public class Size { public bool enabled; public MinMaxCurve size; } public class Drift { public bool enabled; public ParticleSystemSimulationSpace space; public MinMaxCurve x,y,z; } public class Fade { public bool enabled; public MinMaxGradient color; }
        public readonly MainModule main=new(); public readonly EmissionModule emission=new(); public readonly ShapeModule shape=new(); public readonly Size sizeOverLifetime=new(); public readonly Drift velocityOverLifetime=new(); public readonly Fade colorOverLifetime=new();
    }
    public class ParticleSystemRenderer : Renderer {}
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off,On } public enum LightProbeUsage { Off } public enum IndexFormat { UInt16,UInt32 } public enum AmbientMode { Trilight } [Flags] public enum CopyTextureSupport { DifferentTypes=8 } }
namespace UnityEngine.SceneManagement { public struct Scene { public static bool operator==(Scene a,Scene b)=>true; public static bool operator!=(Scene a,Scene b)=>false; public override bool Equals(object o)=>true; public override int GetHashCode()=>0; } public static class SceneManager { public static Scene GetActiveScene()=>default; } }

// Game classes that the layout only touches in passing.
public static class GameTime { public static bool Paused; }
public class WeatherFX : UnityEngine.MonoBehaviour { public enum Kind { None,Snow,Dust,Embers } public Kind kind; public static WeatherFX Create(Kind k,UnityEngine.Transform t){var g=new UnityEngine.GameObject("Weather");g.AddComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial=new UnityEngine.Material(UnityEngine.Shader.Find("p"));return g.AddComponent<WeatherFX>();} }
public static class Wind { public static UnityEngine.Vector3 Current=>new(2,0,.5f); }
public class BulletCamera : UnityEngine.MonoBehaviour { public static BulletCamera Instance; public bool IsActive; }
public class LightFlicker : UnityEngine.MonoBehaviour { public float baseIntensity,amount,speed; }
public class StairRamp : UnityEngine.MonoBehaviour {}
public static class LivingRegion { public static int Quality=>UnityEngine.PlayerPrefs.Quality; }
public interface IDamageable { void TakeDamage(float a); }
public class ConvoyPlan { public readonly System.Collections.Generic.List<UnityEngine.Vector3> path=new(); public UnityEngine.Vector3 checkpoint; public float stopTime,startDelay,cruiseSpeed,escapeSpeed; }
public class RangePlan { public UnityEngine.Vector3 firingLine,enemyDirection; }
public class SurvivalPlan { public UnityEngine.Vector3 center; public float breachRadius; public readonly System.Collections.Generic.List<UnityEngine.Vector3> spawns=new(),perches=new(); public readonly System.Collections.Generic.List<(UnityEngine.Vector3 from,UnityEngine.Vector3 to)> raidRoutes=new(); }
public class Spinner : UnityEngine.MonoBehaviour { public float degreesPerSecond; }
public class Searchlight : UnityEngine.MonoBehaviour { public float range; public void Setup(UnityEngine.Light l,float y){} }
public class MovingTarget : UnityEngine.MonoBehaviour { public void Setup(UnityEngine.Vector3 a,UnityEngine.Vector3 b){} }
public class SteelTarget : UnityEngine.MonoBehaviour { public static SteelTarget Build(UnityEngine.Transform t,UnityEngine.Vector3 p,UnityEngine.Vector3 d,float s,float m,bool f=true)=>new UnityEngine.GameObject("Steel").AddComponent<SteelTarget>(); }
