using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Düzenlerken dünyayı canlı tutar: bir şey oynatılınca araziyi, yolları ve ışığı yeniden hesaplar.</summary>
[InitializeOnLoad]
public static class KitLoop
{
    static readonly List<Transform> shaping=new();       // moving one of these changes the ground
    static readonly List<KitPiece> pieces=new();
    static readonly List<Transform> standing=new();
    static bool stale=true;
    static double next,lights;
    static KitWorld world;
    static KitLoop()
    {
        EditorApplication.update+=Tick;EditorApplication.hierarchyChanged+=()=>stale=true;
        Undo.undoRedoPerformed+=()=>{stale=true;KitSolver.Touch();};
        EditorSceneManager.sceneOpened+=(s,m)=>{stale=true;KitSolver.Touch();};
        EditorSceneManager.sceneClosing+=(s,removing)=>Sweep(s);
        EditorApplication.playModeStateChanged+=m=>
        {
            // The running copy of the scene builds everything itself; leftovers of the edited one must not stay beside it.
            if(m==PlayModeStateChange.ExitingEditMode)for(int i=0;i<SceneManager.sceneCount;i++)Sweep(SceneManager.GetSceneAt(i));
            if(m==PlayModeStateChange.EnteredEditMode){stale=true;KitLook.Forget();KitSolver.Touch();}
        };
        RenderPipelineManager.beginCameraRendering+=(context,cam)=>
        {
            if(Application.isPlaying||cam.cameraType==CameraType.Preview||!world)return;
            var p=cam.transform.position;Shader.SetGlobalVector("_LWEye",new Vector4(p.x,p.y,p.z,1));
        };
        KitWorld.Loader=path=>
        {
            if(SceneUtility.GetBuildIndexByScenePath(path)>=0)return false;
            // A world that is not in the build list can still be restarted inside the editor.
            EditorSceneManager.LoadSceneInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));return true;
        };
    }
    static void Sweep(Scene s)
    {
        if(!s.isLoaded)return;
        foreach(var root in s.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))
            if(t&&t.name.Length>0&&t.name[0]=='~'&&(t.gameObject.hideFlags&HideFlags.DontSaveInEditor)!=0)KitGen.Drop(t.gameObject);
    }
    static void Collect()
    {
        stale=false;shaping.Clear();pieces.Clear();standing.Clear();
        foreach(var x in Object.FindObjectsByType<KitLand>(FindObjectsSortMode.None))shaping.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitForm>(FindObjectsSortMode.None))shaping.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitLine>(FindObjectsSortMode.None))shaping.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitGrove>(FindObjectsSortMode.None))shaping.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitPiece>(FindObjectsSortMode.None))if(x.zeminiDuzle)shaping.Add(x.transform);else pieces.Add(x);
        foreach(var x in Object.FindObjectsByType<KitSoldier>(FindObjectsSortMode.None))standing.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitMark>(FindObjectsSortMode.None))standing.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitCar>(FindObjectsSortMode.None))standing.Add(x.transform);
        foreach(var x in Object.FindObjectsByType<KitSupply>(FindObjectsSortMode.None))standing.Add(x.transform);
        world=Object.FindAnyObjectByType<KitWorld>();
        // No Touch here: components report themselves, and generated children also raise hierarchyChanged.
    }
    static void Tick()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||KitSolver.Suspended)return;
        double now=EditorApplication.timeSinceStartup;if(now<next)return;next=now+.03;
        if(stale)Collect();
        foreach(var t in shaping)if(t&&t.hasChanged){t.hasChanged=false;KitSolver.Touch();}
        foreach(var p in pieces)if(p&&p.transform.hasChanged){p.transform.hasChanged=false;KitSolver.Touch(p);}
        foreach(var t in standing)if(t&&t.hasChanged)
        {
            t.hasChanged=false;
            if(t.TryGetComponent(out KitSoldier s))s.Settle();else if(t.TryGetComponent(out KitMark m))m.Settle();else if(t.TryGetComponent(out KitCar c))c.Settle();else if(t.TryGetComponent(out KitSupply u))u.Settle();
            t.hasChanged=false;
        }
        if(KitSolver.Dirty)
        {
            bool done=KitSolver.Solve();
            // A heavy world gets breathing space: never more than half of the time is spent here.
            next=EditorApplication.timeSinceStartup+(done?System.Math.Max(.03,KitSolver.Milliseconds*.001):1);
            if(done){foreach(var t in shaping)if(t)t.hasChanged=false;foreach(var p in pieces)if(p)p.transform.hasChanged=false;foreach(var t in standing)if(t)t.hasChanged=false;}
            lights=0;SceneView.RepaintAll();
        }
        else if(KitSolver.Loose.Count>0){KitSolver.Settle();foreach(var p in pieces)if(p)p.transform.hasChanged=false;}
        if(world&&now>lights){lights=now+.5;KitSky.Look(world,world.saat,SceneView.lastActiveSceneView?SceneView.lastActiveSceneView.camera.transform.position:Vector3.zero);}
    }
}
