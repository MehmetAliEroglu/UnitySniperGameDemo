using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kit;

/// <summary>Yeni dünya sahnesi açar, eksikleri söyler, dünyayı ana menüye ekler.</summary>
[InitializeOnLoad]
public static class KitNew
{
    const string Places="Assets/Scenes/Dunyalar/",Registry=KitWorkshop.Home+"Resources/Kit/Worlds.asset";
    static KitNew()=>EditorSceneManager.sceneSaved+=s=>
    {
        var list=AssetDatabase.LoadAssetAtPath<KitWorlds>(Registry);if(!list)return;
        foreach(var root in s.GetRootGameObjects())if(root.GetComponentInChildren<KitWorld>() is KitWorld w&&w)
        {
            int i=list.dunyalar.FindIndex(d=>d.path==s.path);if(i<0||list.dunyalar[i].title==w.ad)return;
            list.dunyalar[i]=new KitWorlds.Entry{path=s.path,title=w.ad};EditorUtility.SetDirty(list);return;
        }
    };
    [MenuItem("Tools/Sniper Game/Dünya Kurucu/Yeni boş dünya")] static void Empty()=>Create(false);
    [MenuItem("Tools/Sniper Game/Dünya Kurucu/Örnek dünya kur")] static void Sample()=>Create(true);
    public static void Create(bool sample)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(!KitWorkshop.Ready){KitWorkshop.Setup();if(!KitWorkshop.Ready)return;}
        KitWorkshop.Folder(Places);
        string path=EditorUtility.SaveFilePanelInProject("Yeni dünya",sample?"OrnekDunya":"Dunyam","unity","Dünya sahnesi hangi adla kaydedilsin?",Places.TrimEnd('/'));if(path=="")return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);KitSolver.Suspended=true;
        try
        {
            var w=new GameObject("Dünya").AddComponent<KitWorld>();
            var sun=new GameObject("Güneş").AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.transform.SetParent(w.transform,false);w.gunes=sun;
            var land=new GameObject("Arazi").AddComponent<KitLand>();
            var eye=new GameObject("Önizleme kamerası").AddComponent<Camera>();eye.farClipPlane=2500;eye.transform.SetPositionAndRotation(new Vector3(0,40,-90),Quaternion.Euler(18,0,0));
            Vector3 start=new(0,0,-60),exit=new(40,0,-60);float yaw=0;
            if(sample)
            {
                var s=Kit.Scene.World();w.ad=s.title;w.aciklama=s.note;w.bulut=.3f;w.saat=9.5f;land.boyut=800;start=new Vector3(s.start.X,0,s.start.Y);yaw=s.start.Z;exit=new Vector3(s.exit.X,0,s.exit.Y);
                KitWorkshop.Assemble(s,new GameObject("Örnek").transform);eye.transform.SetPositionAndRotation(new Vector3(-60,230,-330),Quaternion.Euler(33,8,0));
            }
            else w.ad=System.IO.Path.GetFileNameWithoutExtension(path);
            KitWorkshop.Mark(KitMark.Kind.Baslangic,null,start.x,start.z,yaw);var away=KitWorkshop.Mark(KitMark.Kind.Kacis,null,exit.x,exit.z,0);if(sample)away.GetComponent<KitMark>().yaricap=6;
        }
        finally{KitSolver.Suspended=false;KitSolver.Touch();}
        EditorSceneManager.SaveScene(scene,path);KitSolver.Solve();
        if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(Vector3.zero,Quaternion.Euler(35,10,0),sample?420:140,false,true);
        KitWindow.Open();
    }
    public static IEnumerable<string> Problems(KitWorld w)
    {
        var marks=Object.FindObjectsByType<KitMark>(FindObjectsSortMode.None);var men=Object.FindObjectsByType<KitSoldier>(FindObjectsSortMode.None);
        if(!Object.FindAnyObjectByType<KitLand>())yield return "Arazi yok: boş bir nesneye \"Dünya Kurucu/Arazi\" bileşeni ekle.";
        int starts=marks.Count(m=>m.tur==KitMark.Kind.Baslangic);
        if(starts==0)yield return "Oyuncu başlangıcı yok (Parçalar > İşaretler).";
        if(starts>1)yield return "Birden fazla oyuncu başlangıcı var, yalnızca biri kullanılır.";
        if(men.Length==0&&w.hepsiniTemizle)yield return "Hiç asker yok: görev hemen biter ya da yalnız kaçış kalır.";
        var cars=Object.FindObjectsByType<KitCar>(FindObjectsSortMode.None);
        if(cars.Any(c=>!DriveSession.Model((int)c.tur)))yield return "Sürülebilir araçlar henüz hazırlanmamış: Tools > Sniper Game > Setup Vehicles. Hazırlanana kadar tel kutu olarak görünür ve oyunda çıkmazlar.";
        if(cars.Length>12)yield return cars.Length+" sürülebilir araç var. 12'den fazlası oyunu yavaşlatabilir.";
        if(men.Length>60)yield return men.Length+" asker var. 60'tan sonrası oyunu yavaşlatabilir.";
        if(w.kacis&&marks.All(m=>m.tur!=KitMark.Kind.Kacis))yield return "Kaçış noktası yok; görev kaçış istemez.";
        if(w.komutaniVur&&men.Length>0&&men.All(m=>m.rol!=KitSoldier.Role.Komutan))yield return "Komutan rolünde asker yok; komutan hedefi eklenmez.";
    }
    public static bool Listed(string path)=>AssetDatabase.LoadAssetAtPath<KitWorlds>(Registry) is KitWorlds l&&l&&l.dunyalar.Any(d=>d.path==path);
    /// The main menu entry needs two things: the scene in the build list, and its name in the registry.
    public static void List(KitWorld w,bool add)
    {
        string path=w.gameObject.scene.path;if(path==""){EditorUtility.DisplayDialog("Dünya Kurucu","Önce sahneyi kaydet.","Tamam");return;}
        var list=AssetDatabase.LoadAssetAtPath<KitWorlds>(Registry);if(!list){KitWorkshop.Folder(KitWorkshop.Home+"Resources/Kit");list=ScriptableObject.CreateInstance<KitWorlds>();AssetDatabase.CreateAsset(list,Registry);}
        list.dunyalar.RemoveAll(d=>d.path==path||!AssetDatabase.LoadAssetAtPath<SceneAsset>(d.path));var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=path).ToList();
        if(add){list.dunyalar.Add(new KitWorlds.Entry{path=path,title=w.ad});scenes.Add(new EditorBuildSettingsScene(path,true));}
        EditorBuildSettings.scenes=scenes.ToArray();EditorUtility.SetDirty(list);AssetDatabase.SaveAssets();
    }
}
