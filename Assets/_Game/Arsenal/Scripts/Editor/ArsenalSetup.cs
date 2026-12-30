using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class ArsenalSetup
{
    const string Dir = "Assets/_Game/Arsenal/";
    const string Out = Dir + "Prefabs/Resources/Arsenal/";

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () => {
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Out + "Legacy.prefab")) { Install(); return; }
            foreach (var item in Armory.InCategory(ArmoryCategory.Weapon))
                if (item.model != null && !AssetDatabase.LoadAssetAtPath<GameObject>(Out + item.model + ".prefab"))
                { Install(); break; }
        };
    }

    static T Read<T>(string relative) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(Dir + relative);
        if (!asset) throw new InvalidOperationException("Eksik varlık " + relative);
        return asset;
    }

    [MenuItem("Tools/Arsenal/Kurulum")]
    public static void Install()
    {
        System.IO.Directory.CreateDirectory(Out);
        AssetDatabase.Refresh();
        foreach (var item in Armory.InCategory(ArmoryCategory.Weapon))
            if (!string.IsNullOrEmpty(item.model)) Build(item);
        var old = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/M40A3 Rifle (1).prefab"));
        try { PrefabUtility.SaveAsPrefabAsset(old,Out+"Legacy.prefab"); }
        finally { Object.DestroyImmediate(old); }
        AssetDatabase.SaveAssets();
        Validate();
        Debug.Log("Arsenal kuruldu. Altı silah hazır.");
    }

    [MenuItem("Tools/Arsenal/Bağlantıları doğrula")]
    public static void Validate()
    {
        var items=Armory.InCategory(ArmoryCategory.Weapon).ToArray();
        if (items.Length!=11 || items.Select(w=>w.id).Distinct().Count()!=11)
            throw new InvalidOperationException("Silah kimlikleri benzersiz olmalı.");
        foreach(var w in items.Where(w=>!string.IsNullOrEmpty(w.model)))
        {
            var rig=Read<GameObject>("Prefabs/Resources/Arsenal/"+w.model+".prefab").GetComponent<ArsenalRig>();
            if (!rig || !rig.eye || !rig.exit || !rig.display || !rig.motion || !rig.levels ||
                !rig.actions || !rig.fire || !rig.quiet || !rig.seat || !rig.cycle || !rig.reload || !rig.equip ||
                !rig.smoke || !rig.spark || !rig.brass || rig.levels.lodCount!=3)
                throw new InvalidOperationException(w.id+" bağlanamadı.");
            foreach(var lod in rig.levels.GetLODs())
                if(lod.renderers.Length!=14 || lod.renderers.Any(r=>!r || !r.sharedMaterial))
                    throw new InvalidOperationException(w.id+" geçersiz LOD");
            var tracks=JsonUtility.FromJson<ArsenalRig.Library>(rig.actions.text).tracks;
            foreach (var action in "Idle Equip Unequip Fire Reload EmptyReload Inspect Sprint AimDownSight AimExit".Split(' '))
                if (!tracks.Any(t=>t.name==action && t.keys.Length>1 && t.length>0))
                    throw new InvalidOperationException(w.id+" "+action);
        }
        Debug.Log("Arsenal bağlantı denetimi geçti.");
    }

    static Material Effect(string id, Color color, bool metal = false)
    {
        string file = Dir+"Materials/"+id+".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(file);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/"+(metal?"Lit":"Particles/Unlit")));
            AssetDatabase.CreateAsset(mat,file);
        }
        mat.SetColor("_BaseColor",color);
        if (metal) mat.SetFloat("_Metallic",.8f);
        else
        {
            mat.SetOverrideTag("RenderType","Transparent");
            mat.SetFloat("_Surface",1);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite",0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            string path = Dir+"Textures/Plume.png";
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Build(ArmoryItem item)
    {
        string k=item.model;
        var root=new GameObject(k);
        try
        {
            var rig=root.AddComponent<ArsenalRig>();
            rig.motion=new GameObject("Motion").transform;
            rig.motion.SetParent(root.transform,false);
            var fbx=Object.Instantiate(Read<GameObject>("Models/"+k+".fbx"),rig.motion);
            var tr=fbx.GetComponentsInChildren<Transform>(true);
            Transform Mark(string id) => tr.Single(t=>t.name==id);
            rig.eye=Mark("Eye_0");
            rig.exit=Mark("Exit_0");
            rig.display=Mark("Display_0");
            Transform datum=Mark("Datum_0");
            Vector3 up=rig.eye.position-datum.position;
            Quaternion basis=Quaternion.LookRotation(rig.exit.position-datum.position,up);
            fbx.transform.rotation=Quaternion.Inverse(basis)*fbx.transform.rotation;
            fbx.transform.localScale*=.0905f/up.magnitude;
            if (Vector3.Distance(rig.eye.position,rig.exit.position)<.65f) throw new InvalidOperationException(k+" ölçek");
            rig.magazines=new Transform[3];rig.bolts=new Transform[3];rig.triggers=new Transform[3];
            foreach (var g in fbx.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(g);
            rig.levels=root.AddComponent<LODGroup>();
            var lods=new LOD[3];
            var mat=Read<Material>("Materials/"+k+".mat");
            string[] names={"Albedo","Normal","MetallicSmoothness","AO"};
            string[] slots={"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"};
            for(int j=0;j<names.Length;j++)
                mat.SetTexture(slots[j],Read<Texture2D>("Textures/"+k+"/"+k+"_"+names[j]+".png"));
            mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_OCCLUSIONMAP"); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness",1);
            EditorUtility.SetDirty(mat);
            for (int i=0;i<3;i++)
            {
                string suffix="_LOD"+i;
                rig.magazines[i]=Mark("Magazine"+suffix);
                rig.bolts[i]=Mark("Bolt"+suffix);
                rig.triggers[i]=Mark("Trigger"+suffix);
                var rs=fbx.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.EndsWith(suffix)).ToArray();
                if (rs.Length!=14) throw new InvalidOperationException(k+suffix+" parça sayısı "+rs.Length);
                foreach (var r in rs) { r.sharedMaterial=mat; r.enabled=true; }
                lods[i]=new LOD(i==0?.34f:i==1?.095f:.008f,rs);
            }
            rig.levels.SetLODs(lods);rig.levels.RecalculateBounds();
            rig.actions=Read<TextAsset>("Animations/"+k+"/Actions.json");
            if (JsonUtility.FromJson<ArsenalRig.Library>(rig.actions.text).tracks.Length!=10) throw new InvalidOperationException(k+" hareket sayısı");
            AudioClip Sound(string name) => Read<AudioClip>("Audio/Resources/Arsenal/"+k+"/"+name+".wav");
            rig.fire=Sound("Fire"); rig.quiet=Sound("Quiet"); rig.seat=Sound("Seat");
            rig.cycle=Sound("Bolt");rig.equip=Sound("Equip");rig.reload=Sound("Reload");
            rig.brass=Effect("Brass",new Color(.82f,.54f,.21f),true);
            rig.smoke=Effect("Mist",new Color(.71f,.75f,.8f,.24f));
            rig.spark=Effect(k+"Flash",Color.Lerp(new Color(1,.31f,.08f),new Color(1,.94f,.65f),item.legendary?1:item.recoil*.32f));
            PrefabUtility.SaveAsPrefabAsset(root,Out+k+".prefab",out bool ok);
            if (!ok) throw new InvalidOperationException(k+" prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }
}
