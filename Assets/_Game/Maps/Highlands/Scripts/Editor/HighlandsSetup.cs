using UnityEngine;
using UnityEditor;

public static class HighlandsSetup
{
    const string Root="Assets/_Game/Maps/Highlands/";
    const string Output=Root+"Prefabs/Resources/Highlands/Built/";

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall+=()=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            foreach(var path in Assets())
                if(!AssetDatabase.LoadAssetAtPath<GameObject>(Output+System.IO.Path.GetFileNameWithoutExtension(path)+".prefab"))
                { Install();break; }
        };
    }

    static System.Collections.Generic.IEnumerable<string> Assets()
    {
        foreach(var id in AssetDatabase.FindAssets("t:Model",new[]{Root+"Models",Root+"Vegetation"}))
            yield return AssetDatabase.GUIDToAssetPath(id);
    }

    [MenuItem("Tools/Highlands/Kurulum")]
    public static void Install()
    {
        System.IO.Directory.CreateDirectory(Output);
        AssetDatabase.Refresh();
        int count=0;
        foreach(string path in Assets())
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            bool tool=System.Array.IndexOf("Drum Cargo Pallet Bench Sign Fence Grid Lamp Pole Van".Split(' '),asset.name)>=0;
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Resources/Highlands/"+(tool?"Tools":"Works")+".mat");
            var temp=HighlandsStream.Prepare(asset,material);
            try
            {
                if(temp.GetComponentsInChildren<MeshFilter>().Length!=3) throw new System.Exception(path+" LOD");
                PrefabUtility.SaveAsPrefabAsset(temp,Output+asset.name+".prefab",out bool ok);
                if(!ok) throw new System.Exception(path);
                count++;
            }
            finally { Object.DestroyImmediate(temp); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Highlands kuruldu. {count} prefab. Menü ve oyun sahnesi WorldBuilder ile otomatik yüklenir.");
    }
}
