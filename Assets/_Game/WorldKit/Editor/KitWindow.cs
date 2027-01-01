using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kit;

/// <summary>Dünya Kurucu penceresi: parça havuzu, arazi fırçası, dünya ayarları.</summary>
public sealed class KitWindow : EditorWindow
{
    int tab,folder;
    string search="";
    Vector2 scroll;
    List<(string title,string path)>[] stock;
    readonly Dictionary<string,Texture> pictures=new();
    static readonly string[] Tabs={"Parçalar","Arazi fırçası","Dünya"};
    [MenuItem("Tools/Sniper Game/Dünya Kurucu/Pencereyi aç %#k")]
    public static void Open(){var w=GetWindow<KitWindow>("Dünya Kurucu");w.minSize=new Vector2(360,420);w.Show();}
    void OnEnable(){AssetPreview.SetPreviewTextureCacheSize(400);Selection.selectionChanged+=Repaint;}
    void OnDisable(){Selection.selectionChanged-=Repaint;KitBrush.On=false;}
    void OnProjectChange(){stock=null;pictures.Clear();}
    void OnGUI()
    {
        int next=GUILayout.Toolbar(tab,Tabs,GUILayout.Height(26));if(next!=tab){tab=next;KitBrush.On=false;scroll=Vector2.zero;}
        if(!KitWorkshop.Ready)
        {
            EditorGUILayout.HelpBox("Parça havuzu henüz üretilmedi ya da eski. Bir kez üretmek gerekiyor.",MessageType.Warning);
            if(GUILayout.Button("Parça havuzunu üret",GUILayout.Height(30))){KitWorkshop.Setup();stock=null;pictures.Clear();}
        }
        if(tab!=2&&!KitSolver.Land)EditorGUILayout.HelpBox("Bu sahnede Dünya Kurucu arazisi yok. \"Dünya\" sekmesinden yeni bir dünya kur.",MessageType.Info);
        if(tab==0)Pool();else if(tab==1)KitBrush.Panel();else World();
    }
    void Pool()
    {
        if(stock==null)
        {
            stock=new List<(string,string)>[KitWorkshop.Folders.Length+1];
            for(int i=0;i<stock.Length;i++)
            {
                string dir=i<KitWorkshop.Folders.Length?KitWorkshop.Stock+KitWorkshop.Folders[i]:Own.TrimEnd('/');stock[i]=new List<(string,string)>();
                if(AssetDatabase.IsValidFolder(dir))stock[i]=Directory.GetFiles(dir,"*.prefab",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).Select(p=>(Path.GetFileNameWithoutExtension(p),p)).OrderBy(p=>p.Item1,new Natural()).ToList();
            }
        }
        search=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField);
        using(new EditorGUILayout.HorizontalScope())
        {
            using(new EditorGUILayout.VerticalScope(GUILayout.Width(122)))
            {
                var names=KitWorkshop.Folders.Append("Benim parçalarım").ToArray();int now=GUILayout.SelectionGrid(folder,names,1,GUILayout.Height(names.Length*26));if(now!=folder){folder=now;scroll=Vector2.zero;search="";}
                GUILayout.Space(8);using(new EditorGUI.DisabledScope(!KitPlacer.Busy))if(GUILayout.Button("Elindekini bırak"))KitPlacer.Drop();
                using(new EditorGUI.DisabledScope(!Selection.activeGameObject||EditorUtility.IsPersistent(Selection.activeGameObject)||Selection.activeGameObject.GetComponentInChildren<KitLand>()))
                    if(GUILayout.Button(new GUIContent("Seçileni\nparça yap","Seçili nesneyi (ya da grubu) kendi havuzuna kaydeder"),GUILayout.Height(36)))Keep();
            }
            using(var view=new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll=view.scrollPosition;
                var items=search==""?stock[folder]:stock.SelectMany(s=>s).Where(s=>s.title.IndexOf(search,System.StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
                const float size=92;int across=Mathf.Max(1,Mathf.FloorToInt((position.width-160)/(size+6)));
                for(int i=0;i<items.Count;i+=across)using(new EditorGUILayout.HorizontalScope())for(int k=i;k<Mathf.Min(items.Count,i+across);k++)Tile(items[k].title,items[k].path,size);
                if(items.Count==0)GUILayout.Label("Burada parça yok.");
                if(folder==10&&search=="")EditorGUILayout.HelpBox("Hazır sahneler yollu, askerli bütün bir olaydır. Koyduktan sonra içindeki her parçayı tek tek seçip taşıyabilir, silebilirsin. Kendi yolun varsa içindeki \"Yollar ve hatlar\" yolunu sil.",MessageType.Info);
            }
        }
    }
    void Tile(string title,string path,float size)
    {
        var box=GUILayoutUtility.GetRect(size,size+30,GUILayout.Width(size),GUILayout.Height(size+30));var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)return;
        var e=Event.current;bool held=KitPlacer.Held==prefab;
        if(e.type==EventType.Repaint)
        {
            EditorGUI.DrawRect(box,held?new Color(.25f,.5f,.8f,.6f):box.Contains(e.mousePosition)?new Color(.5f,.5f,.5f,.35f):new Color(.3f,.3f,.3f,.25f));
            var area=new Rect(box.x+3,box.y+3,size-6,size-6);
            if(!pictures.TryGetValue(path,out var pic)||!pic)
            {
                var face=KitWorkshop.Face(prefab);bool seen=face.GetComponentInChildren<MeshRenderer>();pic=seen?AssetPreview.GetAssetPreview(face):null;if(pic)pictures[path]=pic;else if(seen&&AssetPreview.IsLoadingAssetPreviews())Repaint();
            }
            if(pic)GUI.DrawTexture(area,pic,ScaleMode.ScaleToFit);else Sketch(area,prefab);
            GUI.Label(new Rect(box.x,box.yMax-31,box.width,30),title,new GUIStyle(EditorStyles.miniLabel){alignment=TextAnchor.MiddleCenter,wordWrap=true});
        }
        if(!box.Contains(e.mousePosition))return;
        if(e.type==EventType.MouseDrag&&e.button==0)
        {
            DragAndDrop.PrepareStartDrag();DragAndDrop.objectReferences=new Object[]{prefab};DragAndDrop.StartDrag(title);KitPlacer.Drop();e.Use();
        }
        else if(e.type==EventType.MouseUp&&e.button==0){if(held)KitPlacer.Drop();else{KitBrush.On=false;KitPlacer.Hold(prefab);}e.Use();Repaint();}
        else if(e.type==EventType.MouseDown&&e.button==1){EditorGUIUtility.PingObject(prefab);e.Use();}
    }
    // Lines, landforms, soldiers and marks have no model in their prefab: a simple drawing says what they are.
    static void Sketch(Rect r,GameObject p)
    {
        void Bar(float x,float y,float w,float h,Color c)=>EditorGUI.DrawRect(new Rect(r.x+x*r.width,r.y+y*r.height,w*r.width,h*r.height),c);
        var c=Color.white;
        if(p.TryGetComponent(out KitLine l))
        {
            bool water=l.tur==LineKind.River,dirt=l.tur==LineKind.Dirt||l.tur==LineKind.Path||l.tur==LineKind.Trench;float w=l.tur==LineKind.Highway?.5f:l.tur==LineKind.Path||LineStyle.Of(l.tur).family==Family.Follower?.1f:.3f;
            c=water?new Color(.2f,.45f,.6f):dirt?new Color(.48f,.36f,.24f):new Color(.28f,.28f,.3f);Bar(.5f-w/2,.04f,w,.92f,c);
            if(l.tur==LineKind.Asphalt||l.tur==LineKind.Highway)for(int i=0;i<5;i++)Bar(.485f,.08f+i*.19f,.03f,.1f,Color.white);
            if(l.tur==LineKind.Rail)for(int i=0;i<9;i++)Bar(.33f,.06f+i*.1f,.34f,.03f,new Color(.45f,.32f,.2f));
        }
        else if(p.TryGetComponent(out KitForm f))
        {
            bool pit=f.tur==Form.Valley||f.tur==Form.Basin||f.tur==Form.Crater;c=new Color(.55f,.5f,.42f);
            for(int i=0;i<24;i++){float u=(i+.5f)/12-1,h=f.tur==Form.Plain?.12f:f.tur==Form.Plateau?Mathf.Clamp01(2.2f*(1-Mathf.Abs(u)))*.5f:f.tur==Form.Cliff?u<0?.1f:.6f:f.tur==Form.Dunes?.15f+.1f*Mathf.Sin(u*9):Mathf.Pow(1-Mathf.Abs(u),f.tur==Form.Hill?.6f:1.2f)*(f.tur==Form.Hill?.35f:.75f);if(pit)h=.6f-h*.6f;Bar(i/24f,.92f-h,1/23f,h,c);}
        }
        else if(p.TryGetComponent(out KitGrove g)){c=g.tur==KitGrove.Kind.Kayalik?new Color(.5f,.5f,.5f):new Color(.25f,.5f,.25f);for(int i=0;i<9;i++)Bar(.08f+i%3*.3f+(i/3%2)*.08f,.1f+i/3*.28f,.2f,.2f,c);}
        else if(p.TryGetComponent(out KitSoldier s)){c=s.rol==KitSoldier.Role.Komutan?new Color(.85f,.3f,.25f):s.rol==KitSoldier.Role.Nisanci?new Color(.65f,.4f,.85f):s.rol==KitSoldier.Role.Gorevli?new Color(.35f,.6f,.85f):new Color(.45f,.55f,.3f);Bar(.42f,.1f,.16f,.16f,c);Bar(.35f,.29f,.3f,.33f,c);Bar(.37f,.63f,.11f,.28f,c);Bar(.52f,.63f,.11f,.28f,c);}
        else GUI.Label(r,EditorGUIUtility.IconContent("Prefab Icon"),new GUIStyle{alignment=TextAnchor.MiddleCenter});
    }
    const string Own="Assets/_Game/WorldKit/Benim parcalarim/";
    void Keep()
    {
        KitWorkshop.Folder(Own);string path=EditorUtility.SaveFilePanelInProject("Parça olarak kaydet",Selection.activeGameObject.name,"prefab","Kendi parça havuzuna hangi adla kaydedilsin?",Own.TrimEnd('/'));
        if(path=="")return;
        KitWorkshop.Keep(Selection.activeGameObject,path);stock=null;folder=KitWorkshop.Folders.Length;
    }
    Editor settings;
    void World()
    {
        scroll=EditorGUILayout.BeginScrollView(scroll);
        GUILayout.Label("Yeni dünya",EditorStyles.boldLabel);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("Boş dünya",GUILayout.Height(30)))KitNew.Create(false);
            if(GUILayout.Button("Örnek dünya (dolu, değiştirmelik)",GUILayout.Height(30)))KitNew.Create(true);
        }
        var w=Object.FindAnyObjectByType<KitWorld>();GUILayout.Space(8);
        if(!w){EditorGUILayout.HelpBox("Açık sahnede dünya yok.",MessageType.Info);EditorGUILayout.EndScrollView();return;}
        string path=w.gameObject.scene.path;bool listed=KitNew.Listed(path);
        foreach(string s in KitNew.Problems(w))EditorGUILayout.HelpBox(s,MessageType.Warning);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button(EditorApplication.isPlaying?"Durdur":"Oyna",GUILayout.Height(30)))EditorApplication.isPlaying=!EditorApplication.isPlaying;
            if(GUILayout.Button(listed?"Ana menüden çıkar":"Ana menüye ekle",GUILayout.Height(30)))KitNew.List(w,!listed);
        }
        if(KitSolver.Net!=null)EditorGUILayout.LabelField($"{KitSolver.Net.lines.Count} hat · {KitSolver.Net.joints.Count} kavşak · {Object.FindObjectsByType<KitSoldier>(FindObjectsSortMode.None).Length} asker · hesap {KitSolver.Milliseconds:0} ms",EditorStyles.miniLabel);
        Editor.CreateCachedEditor(w,typeof(KitWorldEditor),ref settings);settings.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }
    void OnDestroy(){if(settings)DestroyImmediate(settings);}
    sealed class Natural : IComparer<string>{public int Compare(string a,string b)=>EditorUtility.NaturalCompare(a,b);}
}
