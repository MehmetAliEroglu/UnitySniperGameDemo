using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Roaming;
using Object=UnityEngine.Object;

/// <summary>Import settings for everything written by ArtSource/Drive2.</summary>
public sealed class VehicleAssets : AssetPostprocessor
{
    const string Path="Assets/_Game/Vehicles/Resources/Drive/";
    public override uint GetVersion()=>4;
    void OnPreprocessModel()
    {
        if(!assetPath.StartsWith(Path))return;
        var m=(ModelImporter)assetImporter;
        m.globalScale=1;m.useFileScale=true;m.bakeAxisConversion=false;m.preserveHierarchy=true;
        m.importAnimation=false;m.animationType=ModelImporterAnimationType.None;
        m.isReadable=true;                                             // crash deformation copies body panels
        m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
        m.importCameras=m.importLights=false;m.addCollider=false;m.importBlendShapes=false;
        m.materialImportMode=ModelImporterMaterialImportMode.ImportViaMaterialDescription;   // names map to SetupVehicles
        m.materialLocation=ModelImporterMaterialLocation.InPrefab;
    }
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith(Path))return;
        var tex=(TextureImporter)assetImporter;
        tex.maxTextureSize=2048;tex.mipmapEnabled=true;tex.wrapMode=TextureWrapMode.Clamp;
        tex.anisoLevel=4;tex.streamingMipmaps=true;tex.textureCompression=TextureImporterCompression.CompressedHQ;
        bool normal=assetPath.EndsWith("_Normal.jpg"),mask=assetPath.EndsWith("_Mask.png");
        tex.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        tex.sRGBTexture=!normal&&!mask;
        if(mask)tex.alphaSource=TextureImporterAlphaSource.FromInput;
    }
}

public static class SetupVehicles
{
    const int Revision=4;                       // raise when the prefab layout changes: old prefabs rebuild themselves
    const string Root="Assets/_Game/Vehicles/Resources/Drive/";
    const string Built=Root+"Built/";
    static readonly Dictionary<string,Material> shared=new();
    static StringBuilder report;
    static int problems;

    [InitializeOnLoadMethod]
    static void Automatic()
    {
        // First import and every contract change build the prefabs without a manual step.
        EditorApplication.delayCall+=()=>
        {
            if(Application.isBatchMode||SessionState.GetBool("Drive.Setup",false)||EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool("Drive.Setup",true);
            foreach(var s in Spec.All)
            {
                var car=AssetDatabase.LoadAssetAtPath<DriveCar>(Built+s.key+".prefab");
                if(car&&car.revision==Revision)continue;
                Setup();return;
            }
        };
    }
    [MenuItem("Tools/Sniper Game/Setup Vehicles")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Setup Vehicles: önce Play Mode'dan çıkın.");return;}
        if(!AssetDatabase.IsValidFolder(Built.TrimEnd('/')))AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Built");
        report=new StringBuilder();problems=0;shared.Clear();
        int passed=0;
        try
        {
            Common();
            for(int j=0;j<Spec.All.Length;j++)
            {
                EditorUtility.DisplayProgressBar("Setup Vehicles",Spec.All[j].title,(j+.5f)/(Spec.All.Length+1));
                try{Build(j);passed++;}
                catch(Exception ex){Problem(Spec.All[j].key,ex.Message);Debug.LogException(ex);}
            }
            try{Props();}catch(Exception ex){Problem("Props",ex.Message);}
        }
        finally{EditorUtility.ClearProgressBar();}
        foreach(var s in "Air Door Exhaust Glass Gravel Horn Impact Off Pavement Shift Skid Spray Spring Start Motor0 Motor1 Motor2 Motor3 Motor4".Split(' '))
            if(!AssetDatabase.LoadAssetAtPath<AudioClip>(Root+s+".wav"))Problem("Ses",s+".wav yok");
        AssetDatabase.SaveAssets();
        string text=$"Setup Vehicles: {passed}/{Spec.All.Length} araç, {problems} sorun. Kamera ve HUD operasyon başlayınca bağlanır.\n{report}";
        if(problems>0)Debug.LogWarning(text);else Debug.Log(text);
    }
    static void Problem(string who,string what){problems++;report.AppendLine("  ! "+who+": "+what);}
    static T Required<T>(string path) where T:Object
    {
        var v=AssetDatabase.LoadAssetAtPath<T>(path);if(!v)throw new InvalidOperationException("Eksik dosya "+path);
        return v;
    }

    // ---------------------------------------------------------------- materials
    static Material Load(string name,string shader)
    {
        string path=Built+"M_"+name+".mat";
        var s=Shader.Find("Universal Render Pipeline/"+shader);
        if(!s)throw new InvalidOperationException("URP shader "+shader);
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(s);AssetDatabase.CreateAsset(m,path);}
        m.shader=s;m.enableInstancing=true;EditorUtility.SetDirty(m);
        return m;
    }
    static Material Flat(string name,Color c,float smooth,float metal,bool glow)
    {
        var m=Load(name,"Lit");m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
        if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;}
        return m;
    }
    static Material Clear(string name,Color c)
    {
        var m=Flat(name,c,.96f,0,false);
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetOverrideTag("RenderType","Transparent");
        m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;m.SetShaderPassEnabled("ShadowCaster",false);
        m.SetFloat("_Cull",0);m.doubleSidedGI=true;
        return m;
    }
    static void Common()
    {
        shared["VehGlass"]=Clear("Glass",new Color(.10f,.13f,.13f,.30f));
        shared["VehLens"]=Clear("Lens",new Color(.90f,.94f,.96f,.13f));
        shared["VehMirror"]=Flat("Mirror",new Color(.82f,.85f,.87f),.97f,1,false);
        shared["VehLampHead"]=Flat("LampHead",new Color(.82f,.84f,.87f),.88f,.1f,true);
        shared["VehLampTail"]=Flat("LampTail",new Color(.34f,.012f,.009f),.86f,0,true);
        shared["VehLampReverse"]=Flat("LampReverse",new Color(.72f,.72f,.73f),.86f,0,true);
        shared["VehLampTurn"]=Flat("LampTurn",new Color(.72f,.24f,.015f),.86f,0,true);
        shared["VehNeedle"]=Flat("Needle",new Color(.85f,.07f,.02f),.5f,0,true);
        shared["VehNeedle"].SetColor("_EmissionColor",new Color(1.4f,.16f,.05f));
        shared["Far glass"]=Flat("GlassFar",new Color(.035f,.045f,.05f),.93f,0,false);
        shared["Screen"]=Load("Screen","Unlit");
        shared["Arrow"]=Load("Arrow","Unlit");shared["Arrow"].SetColor("_BaseColor",new Color(1,.55f,.12f));
    }
    static Material Atlas(string key,string part)
    {
        var m=Load(key+"_"+part,"Lit");string p=Root+key+"_"+part+"_";
        m.SetTexture("_BaseMap",Required<Texture2D>(p+"BaseColor.jpg"));m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BumpMap",Required<Texture2D>(p+"Normal.jpg"));m.SetFloat("_BumpScale",1);m.EnableKeyword("_NORMALMAP");
        var mask=Required<Texture2D>(p+"Mask.png");
        m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",1);
        m.SetTexture("_OcclusionMap",mask);m.SetFloat("_OcclusionStrength",1);m.EnableKeyword("_OCCLUSIONMAP");
        return m;
    }
    static Material Dials(string key)
    {
        var t=Required<Texture2D>(Root+key+"_Display.png");var m=Load(key+"_Display","Lit");
        m.SetTexture("_BaseMap",t);m.SetColor("_BaseColor",new Color(.12f,.12f,.12f));m.SetFloat("_Smoothness",.78f);m.SetFloat("_Metallic",0);
        m.EnableKeyword("_EMISSION");m.SetTexture("_EmissionMap",t);m.SetColor("_EmissionColor",Color.white*.06f);
        m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // ---------------------------------------------------------------- hierarchy helpers
    sealed class Rig
    {
        public string who;
        public GameObject go;
        public readonly Dictionary<string,Transform> nodes=new();
        public readonly List<Renderer>[] lods={new(),new(),new(),new()};
        public readonly Dictionary<string,Material> atlas=new();
        public Transform Get(string id)=>nodes.TryGetValue(id,out var t)?t:null;
        public Transform Need(string id)
        {
            if(nodes.TryGetValue(id,out var t))return t;
            throw new InvalidOperationException(who+" modelinde '"+id+"' düğümü yok");
        }
        public Vector3 At(string id)=>go.transform.InverseTransformPoint(Need(id).position);
        public DriveRig.Hinge Hinge(string id)
        {
            var t=Get(id);if(!t)return default;
            return new DriveRig.Hinge{part=t,axis=(At(id+"_Axis")-At(id)).normalized};
        }
        public Renderer[] Renderers(Func<string,bool> match)=>nodes.Where(a=>match(a.Key)).SelectMany(a=>Own(a.Value)).ToArray();
        public static IEnumerable<Renderer> Own(Transform t)
        {
            foreach(Transform c in t)if(c.name.StartsWith(t.name+"_LOD")&&c.TryGetComponent(out Renderer r))yield return r;
        }
    }
    static Material Pick(Rig rig,string name,int lod)
    {
        int cut=name.IndexOf('.');if(cut>0)name=name.Substring(0,cut);
        cut=name.IndexOf(' ');if(cut>0)name=name.Substring(0,cut);
        if(lod>=2&&name=="VehGlass")return shared["Far glass"];
        if(rig.atlas.TryGetValue(name,out var m)||shared.TryGetValue(name,out m))return m;
        throw new InvalidOperationException("Bilinmeyen malzeme "+name);
    }
    static Rig Copy(string key)
    {
        // Rebuilt from scratch every time, so running the tool twice cannot duplicate components.
        var asset=Required<GameObject>(Root+key+".fbx");
        var rig=new Rig{who=key,go=new GameObject(key)};
        rig.atlas["VehExt"]=Atlas(key,"Ext");
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(Root+key+"_Int_BaseColor.jpg"))rig.atlas["VehInt"]=Atlas(key,"Int");
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(Root+key+"_Display.png"))rig.atlas["VehDisplay"]=Dials(key);
        void Walk(Transform source,Transform parent)
        {
            foreach(Transform s in source)
            {
                if(s.name==key&&!s.GetComponent<MeshFilter>()&&parent==rig.go.transform){Walk(s,parent);continue;}
                var t=new GameObject(s.name).transform;t.SetParent(parent,false);
                t.localPosition=s.localPosition;
                if(Quaternion.Angle(s.localRotation,Quaternion.identity)>.05f)Problem(key,s.name+" dönük içe aktarılmış");
                if((s.localScale-Vector3.one).sqrMagnitude>1e-5f)Problem(key,s.name+" ölçekli içe aktarılmış");
                if(s.TryGetComponent(out MeshFilter f)&&f.sharedMesh)
                {
                    if(s.name.StartsWith("COL_"))
                    {
                        var b=rig.go.AddComponent<BoxCollider>();b.center=t.localPosition+f.sharedMesh.bounds.center;b.size=f.sharedMesh.bounds.size;
                        Object.DestroyImmediate(t.gameObject);continue;
                    }
                    int mark=s.name.LastIndexOf("_LOD",StringComparison.Ordinal);
                    int lod=mark>0?s.name[mark+4]-'0':0;
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                    var r=t.gameObject.AddComponent<MeshRenderer>();
                    var mats=s.GetComponent<MeshRenderer>().sharedMaterials;
                    r.sharedMaterials=mats.Select(m=>Pick(rig,m?m.name:"VehExt",lod)).ToArray();
                    bool solid=mats.Length>0&&mats[0]&&mats[0].name.StartsWith("VehExt");
                    r.shadowCastingMode=solid?ShadowCastingMode.On:ShadowCastingMode.Off;
                    r.lightProbeUsage=LightProbeUsage.BlendProbes;
                    rig.lods[Mathf.Clamp(lod,0,3)].Add(r);
                }
                else rig.nodes[s.name]=t;
                Walk(s,t);
            }
        }
        Walk(asset.transform,rig.go.transform);
        return rig;
    }

    // ---------------------------------------------------------------- vehicles
    static void Build(int idx)
    {
        var data=Spec.All[idx];var r=Copy(data.key);var go=r.go;
        try
        {
            var v=go.AddComponent<DriveCar>();var rb=v.body=go.GetComponent<Rigidbody>();v.model=idx;v.revision=Revision;
            rb.mass=data.mass;rb.linearDamping=Grip.Damping(data);rb.angularDamping=.86f;
            rb.interpolation=RigidbodyInterpolation.Interpolate;
            v.cab=r.Need("CabView");v.seat=r.Need("Seat");v.nose=r.Need("NoseView");
            v.centreOfMass=new Vector3(0,data.bike?.46f:data.compact?.40f:.56f,data.bike?-.02f:.06f);

            // ---- wheels
            string[] labels=data.bike?new[]{"FR","BR"}:new[]{"FL","FR","BL","BR"};
            v.wheels=new DriveCar.Corner[labels.Length];
            for(int j=0;j<labels.Length;j++)
            {
                string label=labels[j];var visual=r.Need("Wheel"+label);var p=r.At("Wheel"+label);
                bool front=label[0]=='F',left=label[1]=='L';
                if(Mathf.Abs(p.y-data.radius)>.015f||(front?p.z<=0:p.z>=0)||!data.bike&&(left?p.x>=0:p.x<=0))
                    throw new InvalidOperationException("Tekerlek pivotu "+label+" "+p.ToString("F3"));
                var size=visual.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                if(Mathf.Abs(size.extents.y-data.radius)>.02f||size.center.magnitude>.04f&&!data.bike)Problem(data.key,"Tekerlek merkezi "+label);
                const float target=.45f;
                var hub=new GameObject("Suspension"+label).transform;hub.SetParent(go.transform,false);
                hub.localPosition=p+Vector3.up*data.travel*target;          // the hub rests exactly at the modelled height
                var wc=hub.gameObject.AddComponent<WheelCollider>();
                wc.radius=data.radius;wc.mass=data.bike?12:data.compact?17:31;wc.suspensionDistance=data.travel;
                float sprung=data.mass/labels.Length,stiffness=sprung*9.81f/(data.travel*.21f);
                wc.suspensionSpring=new JointSpring{spring=stiffness,damper=1.44f*Mathf.Sqrt(stiffness*sprung),targetPosition=target};
                wc.forceAppPointDistance=data.compact?.126f:.273f;
                wc.forwardFriction=new WheelFrictionCurve{extremumSlip=.35f,extremumValue=1,asymptoteSlip=.9f,asymptoteValue=.72f,stiffness=1};
                wc.sidewaysFriction=new WheelFrictionCurve{extremumSlip=.22f,extremumValue=1,asymptoteSlip=.62f,asymptoteValue=.76f,stiffness=1.1f};
                v.wheels[j]=new DriveCar.Corner{wheel=wc,visual=visual,front=front,left=left};
            }
            int last=labels.Length-1;
            v.wheelbase=v.wheels[0].visual.localPosition.z-v.wheels[last].visual.localPosition.z;
            if(data.bike)v.wheelbase=r.At("WheelFR").z-r.At("WheelBR").z;

            // ---- moving parts
            var g=v.rig=go.AddComponent<DriveRig>();
            g.steering=r.Hinge("Steering");g.speed=r.Hinge("Speed");g.rpm=r.Hinge("RPM");g.fuel=r.Hinge("Fuel");g.temperature=r.Hinge("Temp");
            if(!g.steering.Valid||!g.speed.Valid||!g.rpm.Valid)Problem(data.key,"Direksiyon veya gösterge ibresi eksik");
            g.wipers=new[]{"WiperL","WiperR","WiperB"}.Where(a=>r.Get(a)).Select(r.Hinge).ToArray();
            Transform[] All(params string[] ids)=>ids.Select(r.Get).ToArray();
            g.doors=All("DoorL","DoorR","DoorBL","DoorBR");g.pedals=All("PedalGas","PedalBrake");
            g.axles=r.Get("AxleF")&&r.Get("AxleR")?All("AxleF","AxleR"):new Transform[0];
            g.calipers=All(labels.Select(a=>"Caliper"+a).ToArray());
            g.grips=All("GripL","GripR");g.arms=All("ArmL","ArmR");g.elbows=All("ElbowL","ElbowR");
            g.shifter=r.Get("Shifter");g.handbrake=r.Get("Handbrake");g.ignition=r.Get("Ignition");g.swing=r.Get("Swing");g.hood=r.Get("Hood");
            g.nav=r.Get("Nav");g.cluster=r.Get("Cluster");
            if(g.cluster){g.clusterAxis=(r.At("Cluster_Axis")-r.At("Cluster")).normalized;g.clusterUp=(r.At("Cluster_Up")-r.At("Cluster")).normalized;}
            g.dialSpeed=new[]{180,200,180,120,200}[idx];g.dialRpm=new[]{7000,7000,7000,9000,11000}[idx];
            g.arrowMaterial=shared["Arrow"];
            g.wheelRest=labels.Select(a=>r.At("Wheel"+a)).ToArray();
            var struts=new List<DriveRig.Link>();var links=new List<DriveRig.Link>();
            for(int j=0;j<labels.Length;j++)
            {
                var s=r.Get("Strut"+labels[j]);
                if(s)struts.Add(new DriveRig.Link{part=s,wheel=j,rest=s.localPosition,length=s.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.max.y});
                var arm=r.Get((labels[j][0]=='F'?"ArmsF":"ArmsR")+labels[j][1]);
                if(arm)links.Add(new DriveRig.Link{part=arm,wheel=j,rest=arm.localPosition,length=g.wheelRest[j].x-r.At(arm.name).x});
            }
            g.struts=struts.ToArray();g.links=links.ToArray();
            if(data.bike)
            {
                g.forkAxis=g.steering.axis;
                g.swingReach=Mathf.Abs(r.At("Swing").z-r.At("WheelBR").z);
                if(!g.swing||struts.Count<2)Problem(data.key,"Çatal veya salıncak eksik");
            }
            if(!data.compact)foreach(var id in new[]{"DoorL","DoorR","Hood","Shifter","Handbrake","PedalGas","PedalBrake","Nav","Mirror","GlassF","WiperL","WiperR"})
                if(!r.Get(id))Problem(data.key,id+" yok");

            // ---- lights
            v.beams=(r.Get("BeamR")?new[]{"BeamL","BeamR"}:new[]{"BeamL"}).Select(a=>
            {
                var t=r.Need(a);var light=t.gameObject.AddComponent<Light>();light.type=LightType.Spot;light.range=78;
                light.spotAngle=58;light.innerSpotAngle=20;light.color=new Color(1,.94f,.82f);light.intensity=data.compact?190:230;
                light.shadows=LightShadows.None;t.localRotation=Quaternion.Euler(4.5f,0,0);light.enabled=false;return light;
            }).ToArray();

            // ---- rider
            var rider=v.rider=go.AddComponent<DriveRider>();
            rider.scout=Required<GameObject>("Assets/_Game/Characters/Enemies/Scout.fbx");
            rider.kit=Required<Material>("Assets/_Game/Characters/Materials/Kit_Urban.mat");
            rider.cloth=Required<Material>("Assets/_Game/Characters/Materials/Cloth_Urban.mat");
            rider.feet=All("FootL","FootR");rider.enter=r.Get("EnterL");

            // ---- effects
            var fx=v.effects=go.AddComponent<DriveEffects>();
            bool Panel(string n)=>n=="Body"||n=="Hood"||n=="Bed"||n=="Tailgate"||n.StartsWith("Bumper")||n.StartsWith("Door");
            bool Under(string n)=>n.StartsWith("Wheel")||n.StartsWith("Axle")||n=="Chassis"||n=="Swing"||n.StartsWith("Arms");
            Renderer[] Single(Func<string,bool> f)=>r.Renderers(f).Where(a=>a.sharedMaterials.Length==1).ToArray();
            fx.shell=Single(Panel);fx.wheelPaint=Single(Under);
            fx.head=r.Renderers(n=>n=="LampHead"||n=="LampFog");fx.day=r.Renderers(n=>n=="LampDay");
            fx.tail=r.Renderers(n=>n=="LampTail");fx.stop=r.Renderers(n=>n=="LampStopH");fx.reverse=r.Renderers(n=>n=="LampRev");
            fx.indicator=r.Renderers(n=>n.StartsWith("LampTurn"));fx.dials=r.Renderers(n=>n=="Gauges");fx.mirror=r.Renderers(n=>n=="Mirror");
            if(fx.head.Length==0||fx.tail.Length==0)Problem(data.key,"Far veya stop bulunamadı");
            fx.bendable=r.nodes.Where(a=>Panel(a.Key)).SelectMany(a=>Rig.Own(a.Value)).Where(a=>a.name.EndsWith("_LOD0")||a.name.EndsWith("_LOD1"))
                .Select(a=>a.GetComponent<MeshFilter>()).ToArray();
            fx.glass=r.nodes.Where(a=>a.Key.StartsWith("Glass")||a.Key.StartsWith("Pane")).Select(a=>
            {
                var own=Rig.Own(a.Value).ToArray();
                return own.Length==0?null:new DriveEffects.Pane{id=a.Key,renderers=own,
                    centre=r.At(a.Key)+own[0].GetComponent<MeshFilter>().sharedMesh.bounds.center};
            }).Where(a=>a!=null).ToArray();
            fx.exhaustAt=r.At("ExhaustTip");fx.engineAt=r.At("Engine");fx.mirrorMaterial=shared["Screen"];

            // ---- level of detail
            v.levels=go.AddComponent<LODGroup>();
            float[] limit=data.compact?new[]{.20f,.075f,.022f,.004f}:new[]{.26f,.095f,.027f,.0045f};
            v.levels.SetLODs(Enumerable.Range(0,4).Select(i=>new LOD(limit[i],r.lods[i].ToArray())).ToArray());
            v.levels.RecalculateBounds();
            if(go.GetComponents<BoxCollider>().Length==0)Problem(data.key,"Çarpışma kutusu yok");
            string Tris(int i)=>(r.lods[i].Sum(a=>a.GetComponent<MeshFilter>().sharedMesh.triangles.Length)/3).ToString("N0");
            report.AppendLine($"  {data.title}: {r.nodes.Count} düğüm, LOD {Tris(0)} / {Tris(1)} / {Tris(2)} / {Tris(3)} üçgen");
            if(!PrefabUtility.SaveAsPrefabAsset(go,Built+data.key+".prefab"))throw new InvalidOperationException("Prefab yazılamadı");
        }
        finally{Object.DestroyImmediate(go);}
    }

    static void Props()
    {
        var r=Copy("Props");
        try
        {
            foreach(string id in new[]{"Service","Kit","Can"})
            {
                var t=r.Need(id);t.SetParent(null,false);t.localPosition=Vector3.zero;
                try
                {
                    var own=Rig.Own(t).OrderBy(a=>a.name).ToArray();var b=own[0].GetComponent<MeshFilter>().sharedMesh.bounds;
                    if(id=="Service"){var box=t.gameObject.AddComponent<BoxCollider>();box.center=b.center;box.size=b.size;}
                    var group=t.gameObject.AddComponent<LODGroup>();
                    group.SetLODs(own.Select((a,i)=>new LOD(new[]{.2f,.06f,.02f,.006f}[i],new[]{a})).ToArray());group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(t.gameObject,Built+id+".prefab");
                }
                finally{Object.DestroyImmediate(t.gameObject);}
            }
        }
        finally{Object.DestroyImmediate(r.go);}
    }
}
