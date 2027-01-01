using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Kit;

/// <summary>Parçayı fareyle yerine koyar; yol ve hatları tıklaya tıklaya çizer.</summary>
[InitializeOnLoad]
public static class KitPlacer
{
    public static GameObject Held{get;private set;}
    static KitLine drawing;
    static float yaw;
    static bool line;
    static Vector3 spot;
    static bool onLand,snapped;
    static KitPlacer(){SceneView.beforeSceneGui+=Ghost;SceneView.duringSceneGui+=Gui;}
    public static bool Busy=>Held||drawing;
    public static void Hold(GameObject prefab)
    {
        Drop();Selection.activeObject=null;Held=prefab;line=prefab&&prefab.GetComponent<KitLine>();yaw=0;
        if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.Focus();
    }
    /// Continues an existing line from its last point.
    public static void Extend(KitLine l){Drop();Selection.activeObject=null;drawing=l;line=true;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.Focus();}
    public static void Drop(){if(drawing)Selection.activeGameObject=drawing.gameObject;Held=null;drawing=null;line=false;SceneView.RepaintAll();}

    public static bool Point(Vector2 mouse,out Vector3 p)
    {
        p=default;var land=KitSolver.Land;var ray=HandleUtility.GUIPointToWorldRay(mouse);
        if(land&&land.Ray(ray,out p)){p.y=KitSolver.Height(p+Vector3.up*900);return true;}
        if(land)return false;
        if(Mathf.Abs(ray.direction.y)<1e-3f||-ray.origin.y/ray.direction.y<0)return false;
        p=ray.origin-ray.direction*(ray.origin.y/ray.direction.y);return true;
    }
    /// Nearest end, corner or stretch of another line of the same family.
    public static bool Snap(KitLine self,LineKind kind,ref Vector3 p)
    {
        float best=float.MaxValue;Vector3 found=p;var family=LineStyle.Of(kind).family;var land=KitSolver.Land;if(!land)return false;
        foreach(var o in Object.FindObjectsByType<KitLine>(FindObjectsSortMode.None))
        {
            if(o==self||o.solved==null||o.solved.style.family!=family)continue;
            for(int i=0;i<o.noktalar.Count;i++)
            {
                var q=o.World(i);float d=Flat(q,p);bool end=i==0||i==o.noktalar.Count-1;
                if(d<(end?7:4)&&d*.5f<best){best=d*.5f;found=q;}               // corners win over the stretch between them
            }
            var c=o.solved.curve;if(c==null)continue;
            float s=c.Nearest(new System.Numerics.Vector2(p.x-land.Origin.x,p.z-land.Origin.z),out float gap,out _);
            if(gap<Mathf.Max(3,o.solved.half+1.2f)&&gap<best){best=gap;var at=c.At(s,out _);found=new Vector3(at.X+land.Origin.x,0,at.Y+land.Origin.z);found.y=KitSolver.Height(found+Vector3.up*900);}
        }
        if(best==float.MaxValue)return false;
        p=found;return true;
    }
    static float Flat(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;
    /// An open end of the same kind of line: drawing from there makes that line longer instead of starting a second one.
    static KitLine End(LineKind kind,Vector3 p,out bool first)
    {
        first=false;
        foreach(var o in Object.FindObjectsByType<KitLine>(FindObjectsSortMode.None))
        {
            if(o.tur!=kind||o.kapali)continue;
            if(Flat(o.World(o.noktalar.Count-1),p)<.1f)return o;
            if(Flat(o.World(0),p)<.1f){first=true;return o;}
        }
        return null;
    }
    static void Ghost(SceneView view)
    {
        if(!Held||line||Event.current.type!=EventType.Repaint||!onLand)return;
        var turn=Matrix4x4.TRS(spot,Quaternion.Euler(0,yaw,0),Held.transform.localScale)*Held.transform.worldToLocalMatrix;
        var face=KitWorkshop.Face(Held);bool own=face==Held;if(!own)turn=Matrix4x4.TRS(spot,Quaternion.Euler(0,yaw,0),Vector3.one)*face.transform.worldToLocalMatrix;
        foreach(var f in face.GetComponentsInChildren<MeshFilter>())
        {
            if(!(own?f.name=="L0":f.name.EndsWith("_LOD0"))||!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r))continue;
            var skins=r.sharedMaterials;
            for(int i=0;i<Mathf.Min(skins.Length,f.sharedMesh.subMeshCount);i++)if(skins[i])Graphics.DrawMesh(f.sharedMesh,turn*f.transform.localToWorldMatrix,skins[i],0,view.camera,i);
        }
    }
    static void Gui(SceneView view)
    {
        if(!Busy||Application.isPlaying)return;
        var e=Event.current;int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.type==EventType.Layout){HandleUtility.AddDefaultControl(id);return;}
        if(e.type==EventType.KeyDown)
        {
            if(e.keyCode==KeyCode.Escape||e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter){Drop();e.Use();return;}
            if(e.keyCode==KeyCode.Q||e.keyCode==KeyCode.E){yaw+=(e.keyCode==KeyCode.Q?-1:1)*(e.shift?5:15);e.Use();view.Repaint();return;}
        }
        if(e.type==EventType.MouseMove||e.type==EventType.MouseDrag||e.type==EventType.MouseDown)
        {
            onLand=Point(e.mousePosition,out spot);snapped=false;
            if(onLand&&line&&!e.control)snapped=Snap(drawing,drawing?drawing.tur:Held.GetComponent<KitLine>().tur,ref spot);
            view.Repaint();
        }
        if(e.type==EventType.MouseDown&&e.button==0&&!e.alt&&onLand)
        {
            if(line)Stroke(e.clickCount);else Put(e.shift);
            e.Use();
        }
        if(e.type!=EventType.Repaint)return;
        if(onLand)
        {
            float s=HandleUtility.GetHandleSize(spot);Handles.color=snapped?new Color(.3f,1,.45f):new Color(1,.8f,.25f);
            Handles.DrawWireDisc(spot,Vector3.up,line?Mathf.Max(.6f,s*.16f):Mathf.Max(.5f,s*.2f));
            if(!line)Handles.DrawLine(spot,spot+Quaternion.Euler(0,yaw,0)*Vector3.forward*Mathf.Max(1.5f,s*.6f));
            else if(drawing)Handles.DrawDottedLine(drawing.World(drawing.noktalar.Count-1),spot,4);
        }
        Handles.BeginGUI();
        string text=line?(drawing?"Tıkla: yeni nokta   ·   Enter / Esc: bitir   ·   Ctrl: yapışma":"Tıkla: hattı başlat (yeşil halka: var olan yola bağlanır)   ·   Esc: vazgeç"):"Tıkla: koy   ·   Shift+tık: koymaya devam   ·   Q / E: döndür   ·   Esc: bırak";
        var box=new Rect(view.position.width*.5f-260,10,520,24);EditorGUI.DrawRect(box,new Color(0,0,0,.72f));GUI.Label(box,text,new GUIStyle(EditorStyles.whiteLabel){alignment=TextAnchor.MiddleCenter});
        Handles.EndGUI();
    }
    static GameObject Create(Vector3 p)
    {
        var land=KitSolver.Land;var go=land?(GameObject)PrefabUtility.InstantiatePrefab(Held,land.gameObject.scene):(GameObject)PrefabUtility.InstantiatePrefab(Held);
        go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));Undo.RegisterCreatedObjectUndo(go,"Parça koy");return go;
    }
    static void Put(bool keep)
    {
        var go=Create(spot);if(keep)return;Drop();Selection.activeGameObject=go;
    }
    static void Stroke(int clicks)
    {
        if(!drawing)
        {
            var kind=Held.GetComponent<KitLine>().tur;var old=End(kind,spot,out bool first);
            if(old)
            {
                Undo.RecordObject(old,"Hattı uzat");if(first)Reverse(old);
                drawing=old;return;
            }
            yaw=0;var go=Create(spot);drawing=go.GetComponent<KitLine>();Undo.RecordObject(drawing,"Hat çiz");
            drawing.noktalar=new List<KitLine.Point>{new(0,0)};Changed(drawing);return;
        }
        var last=drawing.World(drawing.noktalar.Count-1);if(Flat(last,spot)<.5f){if(clicks>1)Drop();return;}
        Undo.RecordObject(drawing,"Hat çiz");
        if(drawing.noktalar.Count>2&&Flat(drawing.World(0),spot)<1.5f){drawing.kapali=true;Changed(drawing);Drop();return;}        // back at the start: a loop
        var q=new KitLine.Point();drawing.noktalar.Add(q);drawing.SetWorld(drawing.noktalar.Count-1,spot);Changed(drawing);
    }
    public static void Reverse(KitLine l)
    {
        // The flag describes the stretch after a point, so it moves over by one.
        int n=l.noktalar.Count;var next=new List<KitLine.Point>();
        for(int i=n-1;i>=0;i--){var p=l.noktalar[i];p.kopru=i>0&&l.noktalar[i-1].kopru;next.Add(p);}
        if(l.kapali&&n>0){var p=next[n-1];p.kopru=l.noktalar[n-1].kopru;next[n-1]=p;}
        l.noktalar=next;Changed(l);
    }
    public static void Changed(Object o){PrefabUtility.RecordPrefabInstancePropertyModifications(o);EditorUtility.SetDirty(o);KitSolver.Touch();}
}
