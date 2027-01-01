using UnityEditor;
using UnityEngine;
using Operations;

public static class OperationsSetup
{
    [MenuItem("Tools/Sniper Game/Setup Operations and After Action")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        int errors=0;
        for(int i=0;i<12;i++)
        {
            string path="Assets/_Game/AfterAction/Resources/AAR/Medal"+i+".png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer){Debug.LogError(path);errors++;continue;}
            if(importer.mipmapEnabled || !importer.alphaIsTransparency || importer.wrapMode!=TextureWrapMode.Clamp)
            {
                importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }
        foreach(string scene in new[]{"MainMenu","GameScene"})
            if(!System.Array.Exists(EditorBuildSettings.scenes,s=>s.enabled && s.path.EndsWith("/"+scene+".unity")))
            {Debug.LogError("Build Profile içinde sahneyi etkinleştirin. "+scene);errors++;}
        var shader=Resources.Load<Shader>("OperationsTerrain");
        if(!shader || ShaderUtil.ShaderHasError(shader)){Debug.LogError("OperationsTerrain");errors++;}
        if(!Resources.Load<GameObject>("Models/Characters/Suit_Male")){Debug.LogError("Suit_Male");errors++;}
        if(!Resources.Load<GameObject>("SilentValley/Built/Cottage"))Debug.LogWarning("Silent Valley prefabları yok. WorldKit kullanılacak.");
        var w=Land.Build(new Config());
        Debug.Log($"Operations V2   •   {w.Fingerprint():X16}   •   {errors} hata. Arayüzler çalışma anında oluşturulur.");
    }
}
