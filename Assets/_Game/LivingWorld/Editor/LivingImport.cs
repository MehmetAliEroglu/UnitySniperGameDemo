using UnityEditor;
using UnityEngine;
using Operations;
using System.Collections.Generic;

public sealed class LivingImport : AssetPostprocessor
{
    const string Prefix="Assets/_Game/LivingWorld/Resources/Living/",Front="Assets/_Game/WorldKit/Resources/Kit/Front.fbx";
    public override uint GetVersion()=>4;
    void OnPreprocessModel()
    {
        if(!assetPath.StartsWith(Prefix)&&assetPath!=Front)return;
        var m=(ModelImporter)assetImporter;
        m.importAnimation=false;m.importCameras=false;m.importLights=false;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importNormals=ModelImporterNormals.Import;
        m.importTangents=ModelImporterTangents.None;
        m.addCollider=false;
        // Scaled MeshColliders need readable meshes in a player build; everything else stays GPU only.
        m.isReadable=assetPath==Front||assetPath.EndsWith("Village.fbx")||assetPath.EndsWith("Rooms.fbx")||assetPath.EndsWith("Street.fbx")||assetPath.EndsWith("Alpine.fbx");
    }
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith(Prefix))return;
        var t=(TextureImporter)assetImporter;
        string file=System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool skin=assetPath.Contains("/Skin/")||file=="Ripple",colour=file.EndsWith("_C"),cutout=colour&&!skin;
        // Slices of a Texture2DArray must agree in size, format and mip count, so nothing here is left to defaults.
        t.textureType=TextureImporterType.Default;
        t.sRGBTexture=colour;
        t.mipmapEnabled=true;t.streamingMipmaps=false;t.ignoreMipmapLimit=true;t.isReadable=false;
        t.npotScale=TextureImporterNPOTScale.None;
        t.maxTextureSize=skin?1024:4096;t.anisoLevel=skin?1:4;
        t.wrapMode=skin?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        t.filterMode=FilterMode.Trilinear;
        t.alphaSource=cutout?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
        t.alphaIsTransparency=cutout;
        t.mipMapsPreserveCoverage=cutout;t.alphaTestReferenceValue=.42f;
        t.textureCompression=skin&&colour?TextureImporterCompression.Compressed:TextureImporterCompression.CompressedHQ;
        t.crunchedCompression=false;
    }
    [MenuItem("Tools/Sniper Game/Validate Living World")]
    public static void Validate()
    {
        int errors=0;
        void Check(bool ok,string path){if(!ok){Debug.LogError(path);errors++;}}
        var keys=new HashSet<string>();int hulls=0;
        foreach(string file in new[]{"Grove","Floor","Village","Rooms","Street","Wild"})
        {
            var go=Resources.Load<GameObject>("Living/"+file);
            Check(go && go.transform.Find("Up") && go.transform.Find("North"),file+" / axes");
            if(!go)continue;
            foreach(var m in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if(m.name.EndsWith("_LC")){hulls++;Check(m.sharedMesh&&m.sharedMesh.isReadable,file+"/"+m.name);continue;}
                Check(m.sharedMesh && m.sharedMesh.vertexCount>0 && m.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) && keys.Add(m.name),file+"/"+m.name);
            }
        }
        Check(keys.Count==LivingRegion.Models*4,$"Expected {LivingRegion.Models} models with four variants each, found {keys.Count}");
        Check(hulls>=LivingPlans.All.Count+15,"Collision hulls "+hulls);
        // Story map set: counted on its own because seeded regions do not load it.
        var alpine=new HashSet<string>();var stage=Resources.Load<GameObject>("Living/Alpine");
        Check(stage&&stage.transform.Find("Up")&&stage.transform.Find("North"),"Alpine / axes");
        if(stage)foreach(var m in stage.GetComponentsInChildren<MeshFilter>(true))
        {
            alpine.Add(m.name);Check(m.sharedMesh&&m.sharedMesh.vertexCount>0,"Alpine/"+m.name);
            if(m.name.EndsWith("_LC"))Check(m.sharedMesh&&m.sharedMesh.isReadable,"Alpine/"+m.name);
        }
        foreach(string id in LivingPlans.Alpine.Keys)foreach(string tail in new[]{"_L0","_L1","_L2","_L3","_LC"})
        {
            Check(alpine.Contains(id+tail),"Alpine "+id+tail);Check(alpine.Contains("In"+id+tail),"Alpine In"+id+tail);
        }
        foreach(var key in keys)
            for(int l=0;l<4;l++)Check(keys.Contains(key.Substring(0,key.Length-1)+l),key);
        foreach(var f in new[]{"Horizon","Current","Surface","Terrain","Pane"})
        {
            var s=Resources.Load<Shader>("Living/"+f);
            Check(s && s.isSupported && !ShaderUtil.ShaderHasError(s),f);
        }
        foreach(string tail in new[]{"_C","_N"})
        {
            Texture2D first=null;
            foreach(var f in LivingPlans.Skins)
            {
                var t=Resources.Load<Texture2D>("Living/Skin/"+f+tail);
                if(!first)first=t;
                Check(t&&t.width==1024&&t.height==1024&&t.format==first.format&&t.mipmapCount==first.mipmapCount,"Skin "+f+tail);
            }
        }
        foreach(var f in new[]{"Leaf_C","Leaf_N","Card_C","Card_N","Frost_C","Frost_N","Ripple"})Check(Resources.Load<Texture2D>("Living/"+f),f);
        foreach(var f in new[]{"Canopy","Thunder","Downpour","Rapids"})Check(Resources.Load<AudioClip>("Living/"+f),f);
        foreach(int z in new[]{4,8,12,20})
            Check(LivingRegion.DetailLevel(400,z,false)==(z<12?1:0),"Zoom "+z);
        var w=Land.Build(new Config());
        Check(w.Validate()==null,w.cfg.Code);
        Debug.Log($"Living World · {keys.Count} meshes · {errors} errors · {w.cfg.Code}");
    }
}
