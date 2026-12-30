using UnityEditor;
using UnityEngine;
using Operations;
using System.Collections.Generic;

public sealed class LivingImport : AssetPostprocessor
{
    const string Prefix="Assets/_Game/LivingWorld/Resources/Living/";
    void OnPreprocessModel()
    {
        if(!assetPath.StartsWith(Prefix))return;
        var m=(ModelImporter)assetImporter;
        m.importAnimation=false;m.importCameras=false;m.importLights=false;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.importNormals=ModelImporterNormals.Import;
        m.importTangents=ModelImporterTangents.None;
        m.addCollider=false;m.isReadable=false;
    }
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith(Prefix))return;
        var t=(TextureImporter)assetImporter;
        t.sRGBTexture=!assetPath.EndsWith("Data.png");
        t.alphaIsTransparency=assetPath.EndsWith("Folio.png");
        t.mipmapEnabled=true;t.maxTextureSize=2048;t.anisoLevel=4;t.wrapMode=TextureWrapMode.Clamp;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
    }
    [MenuItem("Tools/Sniper Game/Validate Living World")]
    public static void Validate()
    {
        int errors=0;
        void Check(bool ok,string path){if(!ok){Debug.LogError(path);errors++;}}
        var keys=new HashSet<string>();
        foreach(string file in new[]{"Grove","Floor","Village","Rooms","Street","Wild"})
        {
            var go=Resources.Load<GameObject>("Living/"+file);
            Check(go && go.transform.Find("Up") && go.transform.Find("North"),file+" / axes");
            if(!go)continue;
            foreach(var m in go.GetComponentsInChildren<MeshFilter>(true))
                Check(m.sharedMesh && m.sharedMesh.vertexCount>0 && m.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) && keys.Add(m.name),file+"/"+m.name);
        }
        Check(keys.Count==556,"Expected 139 models and four variants each");
        foreach(var key in keys)
            for(int l=0;l<4;l++)Check(keys.Contains(key.Substring(0,key.Length-1)+l),key);
        foreach(var f in new[]{"Horizon","Current","Surface"})
        {
            var s=Resources.Load<Shader>("Living/"+f);
            Check(s && s.isSupported && !ShaderUtil.ShaderHasError(s),f);
        }
        foreach(var f in new[]{"Land","Folio","LandData","FolioData"})
        {
            var imp=AssetImporter.GetAtPath(Prefix+f+".png") as TextureImporter;
            Check(imp && imp.sRGBTexture!=f.EndsWith("Data"),f);
        }
        foreach(var f in new[]{"Canopy","Thunder","Downpour","Rapids"})Check(Resources.Load<AudioClip>("Living/"+f),f);
        foreach(int z in new[]{4,8,12,20})
            Check(LivingRegion.DetailLevel(400,z,false)==(z<12?1:0),"Zoom "+z);
        var w=Land.Build(new Config());
        Check(w.Validate()==null,w.cfg.Code);
        Debug.Log($"Living World · {keys.Count} meshes · {errors} errors · {w.cfg.Code}");
    }
}
