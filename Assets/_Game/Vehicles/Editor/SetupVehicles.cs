using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Roaming;
using Object=UnityEngine.Object;

public sealed class VehicleAssets : AssetPostprocessor
{
    const string Path="Assets/_Game/Vehicles/Resources/Drive/";
    void OnPreprocessModel()
    {
        if(!assetPath.StartsWith(Path))return;
        var m=(ModelImporter)assetImporter;m.importAnimation=false;m.isReadable=true;
        m.importNormals=ModelImporterNormals.Import;m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importCameras=m.importLights=false;m.addCollider=false;
    }
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith(Path))return;
        var tex=(TextureImporter)assetImporter;
        tex.maxTextureSize=4096;tex.mipmapEnabled=true;tex.wrapMode=TextureWrapMode.Clamp;
        tex.sRGBTexture=assetPath.EndsWith("Finish.png");
        if(assetPath.EndsWith("Detail.png"))tex.textureType=TextureImporterType.NormalMap;
    }
}
public static class SetupVehicles
{
    const string Root="Assets/_Game/Vehicles/Resources/Drive/";
    const string Built=Root+"Built/";
    const string MeshDir="Assets/_Game/Vehicles/Geometry/";
    static readonly Dictionary<string,Material> finishes=new();
    [MenuItem("Tools/Sniper Game/Setup Vehicles")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!AssetDatabase.IsValidFolder(Built.TrimEnd('/')))AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Built");
        if(!AssetDatabase.IsValidFolder(MeshDir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/_Game/Vehicles","Geometry");
        finishes.Clear();
        foreach(var t in new[]{"Shell","Glass","Dash","Beam","Reverse","Tail","Screen"})finishes[t]=Finish(t);
        int passed=0;
        for(int j=0;j<Spec.All.Length;j++)
        {
            try{Build(j);passed++;}
            catch(Exception ex){Debug.LogError("Vehicle import "+Spec.All[j].key+" / "+ex);}
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Vehicles "+passed+"/5. Cameras and DriveHud bind to OperationWorld at runtime.");
    }
    static T Required<T>(string path) where T:Object
    {
        var v=AssetDatabase.LoadAssetAtPath<T>(path);if(!v)throw new InvalidOperationException("Missing "+path);
        return v;
    }
    static Material Finish(string key)
    {
        string path=Built+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m)
        {
            m=new Material(Shader.Find("Universal Render Pipeline/"+(key=="Screen"?"Unlit":"Lit")));
            AssetDatabase.CreateAsset(m,path);
        }
        m.enableInstancing=true;m.SetFloat("_Cull",0);
        if(key!="Screen")
        {
            var albedo=Required<Texture2D>(Root+"Finish.png");var data=Required<Texture2D>(Root+"Packed.png");
            m.SetTexture("_BaseMap",albedo);
            m.SetTexture("_BumpMap",Required<Texture2D>(Root+"Detail.png"));m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap",data);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
            m.SetTexture("_OcclusionMap",data);m.EnableKeyword("_OCCLUSIONMAP");
            if(key=="Glass")
            {
                m.SetFloat("_Surface",1);m.SetOverrideTag("RenderType","Transparent");
                m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
                m.SetColor("_BaseColor",new Color(.76f,.87f,.92f,.23f));m.SetShaderPassEnabled("ShadowCaster",false);
            }
            else if(key!="Shell")
            {
                m.EnableKeyword("_EMISSION");m.SetTexture("_EmissionMap",albedo);
                m.SetColor("_EmissionColor",key=="Dash"?Color.white*.69f:Color.black);
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
        }
        EditorUtility.SetDirty(m);return m;
    }
    static Transform Node(Transform parent,string key,Vector3 offset)
    {
        var child=new GameObject(key).transform;child.SetParent(parent,false);child.localPosition=offset;return child;
    }
    static Mesh ConvertMesh(Mesh original,Matrix4x4 basis,string id)
    {
        var vertices=original.vertices;var normals=original.normals;
        for(int i=0;i<vertices.Length;i++)
        {
            vertices[i]=basis.MultiplyVector(vertices[i]);
            normals[i]=basis.inverse.transpose.MultiplyVector(normals[i]).normalized;
        }
        int[] tris=original.triangles;
        if(basis.determinant<0)
            for(int i=0;i<tris.Length;i+=3){int a=tris[i];tris[i]=tris[i+1];tris[i+1]=a;}
        string path=MeshDir+id+".asset";
        var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!m){m=new Mesh{name=id};AssetDatabase.CreateAsset(m,path);}
        m.Clear();m.indexFormat=vertices.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        m.vertices=vertices;m.uv=original.uv;m.normals=normals;m.triangles=tris;m.RecalculateBounds();m.RecalculateTangents();
        EditorUtility.SetDirty(m);return m;
    }
    static string Skin(string id)
    {
        if(id.StartsWith("Pane")||id=="Glass")return "Glass";
        if(id.StartsWith("Lamp"))return "Beam";
        if(id.StartsWith("Stop"))return "Tail";
        if(id=="Reverse")return id;
        return id=="Instruments"?"Dash":"Shell";
    }
    static void Build(int idx)
    {
        var data=Spec.All[idx];var asset=Required<GameObject>(Root+data.key+".fbx").transform;
        Vector3 Axis(string key)
        {
            Transform t=asset.Find(key);
            if(!t)throw new InvalidOperationException("Missing marker "+key);
            return t.localPosition;
        }
        var axis=Matrix4x4.identity;
        axis.SetColumn(0,Axis("Right"));axis.SetColumn(1,Axis("Up"));axis.SetColumn(2,Axis("North"));
        if(Mathf.Abs(axis.determinant)<1e-12f)throw new InvalidOperationException("Axis basis");
        axis=axis.inverse;
        var go=new GameObject(data.key);var root=go.transform;
        try
        {
            var parts=new Dictionary<string,Transform>();
            var lists=new[]{new List<Renderer>(),new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
            var paints=new List<Renderer>();var head=new List<Renderer>();var stop=new List<Renderer>();var reverse=new List<Renderer>();
            foreach(var f in asset.GetComponentsInChildren<MeshFilter>(true))
            {
                string n=f.name;
                if(n.Length<4||n[0]!='L'||n[2]!='_')throw new InvalidOperationException(n);
                int lod=n[1]-'0';string part=n.Substring(3);
                var transform=axis*asset.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var mesh=ConvertMesh(f.sharedMesh,transform,data.key+"_"+n);
                if(part=="Service"||part=="Kit"||part=="Can")
                {
                    var prop=new GameObject(part);
                    try
                    {
                        prop.AddComponent<MeshFilter>().sharedMesh=mesh;prop.AddComponent<MeshRenderer>().sharedMaterial=finishes["Shell"];
                        if(part=="Service"){var box=prop.AddComponent<BoxCollider>();box.size=new Vector3(.88f,1.88f,.69f);box.center=Vector3.up*.94f;}
                        PrefabUtility.SaveAsPrefabAsset(prop,Built+part+".prefab");
                    }
                    finally{Object.DestroyImmediate(prop);}
                    continue;
                }
                Vector3 point=transform.MultiplyPoint3x4(Vector3.zero);
                if(!parts.TryGetValue(part,out var pivot))parts[part]=pivot=Node(root,part,point);
                if(Vector3.Distance(pivot.localPosition,point)>.001f)throw new InvalidOperationException("LOD pivot "+part);
                var o=Node(pivot,n,Vector3.zero).gameObject;
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=o.AddComponent<MeshRenderer>();string key=Skin(part);
                renderer.sharedMaterial=finishes[key];lists[lod].Add(renderer);
                if(key=="Beam")head.Add(renderer);
                if(key=="Tail")stop.Add(renderer);
                if(key=="Reverse")reverse.Add(renderer);
                if(part=="Body"||part.StartsWith("Door")||part=="Bumper")paints.Add(renderer);
            }
            Transform Optional(string id)=>parts.TryGetValue(id,out var part)?part:null;
            var v=go.AddComponent<DriveCar>();var rb=v.body=go.GetComponent<Rigidbody>();v.model=idx;
            rb.mass=data.mass;rb.linearDamping=.037f;rb.angularDamping=.86f;
            rb.interpolation=RigidbodyInterpolation.Interpolate;
            var baseBox=go.AddComponent<BoxCollider>();
            baseBox.center=new Vector3(0,data.compact?.653f:.818f,0);
            baseBox.size=data.bike?new Vector3(.42f,.558f,1.87f):data.compact?new Vector3(1.046f,.55f,1.936f):new Vector3(2,.854f,idx==2?5.04f:4.684f);
            if(!data.compact)
            {
                var roof=go.AddComponent<BoxCollider>();roof.size=new Vector3(1.739f,.719f,idx==2?1.46f:2.9f);
                roof.center=new Vector3(0,1.563f,idx==2?.094f:-.689f);
            }
            v.cab=Node(root,"CabView",axis.MultiplyVector(Axis("CabView")));
            v.seat=Node(root,"Seat",axis.MultiplyVector(Axis("Seat")));
            v.nose=Node(root,"NoseView",axis.MultiplyVector(Axis("NoseView")));
            v.steering=parts["Steering"];v.door=Optional("DoorL");v.window=Optional("PaneL");v.shifter=Optional("Shifter");
            v.speedNeedle=parts["Speed"];v.tach=parts["RPM"];v.mirror=Optional("Mirror");
            v.grips=new[]{parts["GripL"],parts["GripR"]};
            foreach(var grip in v.grips)grip.SetParent(v.steering,true);
            v.wipers=parts.Where(a=>a.Key.StartsWith("Wiper")).Select(a=>a.Value).ToArray();
            string[] labels=data.bike?new[]{"FR","BR"}:new[]{"FL","FR","BL","BR"};
            v.wheels=new DriveCar.Corner[labels.Length];
            for(int j=0;j<labels.Length;j++)
            {
                string label=labels[j];var visual=parts["Wheel"+label];var p=visual.localPosition;
                if(Mathf.Abs(p.y-data.radius)>.015f||(label[0]=='F'?p.z<=0:p.z>=0)||(!data.bike&&(label[1]=='L'?p.x>=0:p.x<=0)))
                    throw new InvalidOperationException("Wheel pivot "+label+" "+p);
                var wc=Node(root,"Suspension"+label,p+Vector3.up*data.travel*.34f).gameObject.AddComponent<WheelCollider>();
                wc.radius=data.radius;wc.mass=data.bike?12:data.compact?17:31;wc.suspensionDistance=data.travel;
                float sprung=data.mass/labels.Length;
                float stiffness=sprung*9.81f/(data.travel*.21f);
                wc.suspensionSpring=new JointSpring{spring=stiffness,damper=1.44f*Mathf.Sqrt(stiffness*sprung),targetPosition=.45f};
                wc.forceAppPointDistance=data.compact?.126f:.273f;
                v.wheels[j]=new DriveCar.Corner{wheel=wc,visual=visual,strut=Optional("Strut"+label),front=label[0]=='F',left=label[1]=='L'};

            }
            v.beams=new Light[data.compact?1:2];
            for(int j=0;j<v.beams.Length;j++)
            {
                var lamp=Node(root,"Projector"+j,new Vector3(data.compact?0:j==0?-.79f:.79f,.976f,data.compact?1.16f:2.63f));
                var light=v.beams[j]=lamp.gameObject.AddComponent<Light>();light.type=LightType.Spot;light.range=61;light.spotAngle=51;
                light.color=new Color(1,.928f,.78f);light.intensity=11;lamp.localRotation=Quaternion.Euler(7,0,0);light.enabled=false;
            }
            var rider=v.rider=go.AddComponent<DriveRider>();
            rider.scout=Required<GameObject>("Assets/_Game/Characters/Enemies/Scout.fbx");
            rider.kit=Required<Material>("Assets/_Game/Characters/Materials/Kit_Urban.mat");
            rider.cloth=Required<Material>("Assets/_Game/Characters/Materials/Cloth_Urban.mat");
            var fx=v.effects=go.AddComponent<DriveEffects>();
            fx.bonnet=Optional("Bumper");fx.glass=Optional("Glass");fx.shell=paints.ToArray();fx.front=head.ToArray();
            fx.rear=stop.ToArray();fx.backing=reverse.ToArray();fx.screenMaterial=finishes["Screen"];
            v.levels=go.AddComponent<LODGroup>();
            v.levels.SetLODs(new[]{new LOD(.19f,lists[0].ToArray()),new LOD(.083f,lists[1].ToArray()),new LOD(.027f,lists[2].ToArray()),new LOD(.0024f,lists[3].ToArray())});
            v.levels.RecalculateBounds();
            if(!PrefabUtility.SaveAsPrefabAsset(go,Built+data.key+".prefab"))throw new InvalidOperationException("Prefab "+data.key);
        }
        finally{Object.DestroyImmediate(go);}
    }
}
