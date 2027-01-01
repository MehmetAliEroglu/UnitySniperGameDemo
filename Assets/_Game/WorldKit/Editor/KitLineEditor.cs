using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Kit;

[CustomEditor(typeof(KitLine))]
public sealed class KitLineEditor : Editor
{
    int chosen=-1;
    KitLine L=>(KitLine)target;
    void Write(string what,System.Action change){Undo.RecordObject(L,what);change();KitPlacer.Changed(L);SceneView.RepaintAll();}
    public override void OnInspectorGUI()
    {
        var kinds=(LineKind[])System.Enum.GetValues(typeof(LineKind));int now=EditorGUILayout.Popup("Tür",(int)L.tur,kinds.Select(KitLine.Title).ToArray());
        if(now!=(int)L.tur)Write("Hat türü",()=>L.tur=kinds[now]);
        if(L.tur==LineKind.River){float w=EditorGUILayout.Slider("Genişlik çarpanı",L.genislik,.4f,12);if(w!=L.genislik)Write("Nehir genişliği",()=>L.genislik=w);}
        bool closed=EditorGUILayout.Toggle("Kapalı halka",L.kapali);if(closed!=L.kapali)Write("Halka",()=>L.kapali=closed);
        if(L.solved!=null)EditorGUILayout.LabelField("Uzunluk",$"{L.solved.curve.Length:0} m · {L.noktalar.Count} nokta");
        GUILayout.Space(4);
        if(GUILayout.Button("Uzat (ucundan çizmeye devam et)",GUILayout.Height(26)))KitPlacer.Extend(L);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("Başını son yap"))Write("Ters çevir",()=>KitPlacer.Reverse(L));
            using(new EditorGUI.DisabledScope(chosen<=0||chosen>=L.noktalar.Count-1||L.kapali))if(GUILayout.Button("Seçili noktadan böl"))Split();
        }
        var two=Selection.gameObjects.Select(g=>g.GetComponent<KitLine>()).Where(x=>x).ToArray();
        if(two.Length==2&&GUILayout.Button("Seçili iki hattı tek hat yap"))Join(two[0],two[1]);
        GUILayout.Space(6);
        if(chosen>=0&&chosen<L.noktalar.Count)
        {
            EditorGUILayout.LabelField($"Nokta {chosen+1}",EditorStyles.boldLabel);var p=L.noktalar[chosen];
            float y=EditorGUILayout.Slider("Zeminden yükseklik (m)",p.yer.y,-6,40);bool b=EditorGUILayout.Toggle(new GUIContent("Sonrası köprü","Bu nokta ile sonraki nokta arası havada, ayaklar üstünde geçer"),p.kopru);
            if(y!=p.yer.y||b!=p.kopru)Write("Nokta ayarı",()=>{p.yer.y=y;p.kopru=b;L.noktalar[chosen]=p;});
            using(new EditorGUI.DisabledScope(L.noktalar.Count<3))if(GUILayout.Button("Noktayı sil"))Write("Nokta sil",()=>{L.noktalar.RemoveAt(chosen);chosen=-1;});
        }
        else EditorGUILayout.HelpBox("Sahnede sarı noktaya tıkla, sürükle. Araya nokta eklemek için küçük + işaretine bas. Nokta başka bir yola yaklaşınca yapışır ve kavşak olur (Ctrl: yapışma kapalı). Nehir üstünden geçen yol kendiliğinden köprü olur.",MessageType.Info);
    }
    void Split()
    {
        int k=chosen;Undo.SetCurrentGroupName("Hattı böl");
        var go=new GameObject(L.name);Undo.RegisterCreatedObjectUndo(go,"Hattı böl");go.transform.SetParent(L.transform.parent,false);go.transform.SetPositionAndRotation(L.transform.position,L.transform.rotation);go.transform.localScale=L.transform.localScale;
        var o=go.AddComponent<KitLine>();o.tur=L.tur;o.genislik=L.genislik;o.noktalar=L.noktalar.Skip(k).ToList();
        Write("Hattı böl",()=>{L.noktalar=L.noktalar.Take(k+1).ToList();var p=L.noktalar[k];p.kopru=false;L.noktalar[k]=p;});Selection.activeGameObject=go;
    }
    static void Join(KitLine a,KitLine b)
    {
        Undo.RecordObject(a,"Hatları birleştir");Undo.RecordObject(b,"Hatları birleştir");
        float D(int i,int j)=>(a.World(i)-b.World(j)).sqrMagnitude;int n=a.noktalar.Count-1,m=b.noktalar.Count-1;
        float e0=D(n,0),e1=D(n,m),s0=D(0,0),s1=D(0,m),low=Mathf.Min(Mathf.Min(e0,e1),Mathf.Min(s0,s1));
        if(low==s0||low==s1){if(low!=e0&&low!=e1)KitPlacer.Reverse(a);}
        if(D(n,m)<D(n,0))KitPlacer.Reverse(b);
        bool same=D(n,0)<4;
        for(int i=same?1:0;i<=m;i++){var w=b.World(i);var p=b.noktalar[i];a.noktalar.Add(p);a.SetWorld(a.noktalar.Count-1,w);}
        if(same&&b.noktalar.Count>0){var p=a.noktalar[n];p.kopru=b.noktalar[0].kopru;a.noktalar[n]=p;}
        KitPlacer.Changed(a);Undo.DestroyObjectImmediate(b.gameObject);Selection.activeGameObject=a.gameObject;
    }
    void OnSceneGUI()
    {
        if(KitPlacer.Busy||KitBrush.On||Application.isPlaying){Tools.hidden=false;return;}
        Whole();int n=L.noktalar.Count;var e=Event.current;
        if(e.type==EventType.KeyDown&&(e.keyCode==KeyCode.Delete||e.keyCode==KeyCode.Backspace)&&chosen>=0&&chosen<n&&n>2){Write("Nokta sil",()=>{L.noktalar.RemoveAt(chosen);chosen=-1;});e.Use();return;}
        for(int i=0;i<n;i++)
        {
            var p=L.World(i);float s=HandleUtility.GetHandleSize(p);
            if(i+1<n||L.kapali&&n>2)
            {
                var q=L.World((i+1)%n);var mid=(p+q)*.5f;
                if(L.solved!=null&&L.solved.curve!=null&&KitSolver.Land&&!L.kapali&&i+1<L.solved.curve.Knot.Length)
                {
                    var c=L.solved.curve.At((L.solved.curve.Knot[i]+L.solved.curve.Knot[i+1])*.5f,out _);mid=new Vector3(c.X,0,c.Y)+KitSolver.Land.Origin;mid.y=KitSolver.Height(mid+Vector3.up*900);
                }
                Handles.color=new Color(.55f,.85f,1);
                if(Handles.Button(mid,Quaternion.identity,s*.055f,s*.08f,Handles.SphereHandleCap)){int at=i+1;Write("Nokta ekle",()=>{L.noktalar.Insert(at,new KitLine.Point{kopru=L.noktalar[at-1].kopru});L.SetWorld(at,mid);});chosen=at;return;}
                Handles.Label(mid+Vector3.up*s*.12f,"+",EditorStyles.whiteBoldLabel);
                if(L.noktalar[i].kopru){Handles.color=new Color(1,.5f,.3f);Handles.DrawDottedLine(p,q,3);}
            }
            Handles.color=i==chosen?new Color(1,.45f,.2f):new Color(1,.85f,.25f);
            EditorGUI.BeginChangeCheck();
            int id=GUIUtility.GetControlID(FocusType.Passive);
            Handles.Slider2D(id,p,Vector3.up,Vector3.right,Vector3.forward,s*.11f,Handles.SphereHandleCap,Vector2.zero);
            if(GUIUtility.hotControl==id&&chosen!=i){chosen=i;Repaint();}
            if(EditorGUI.EndChangeCheck())
            {
                if(KitPlacer.Point(e.mousePosition,out var to)){if(!e.control)KitPlacer.Snap(L,L.tur,ref to);int k=i;Write("Nokta taşı",()=>L.SetWorld(k,to));}
            }
        }
        if(chosen>=0&&chosen<n)
        {
            // Height of the chosen point: bridges, embankments, cuttings.
            var p=L.World(chosen);float s=HandleUtility.GetHandleSize(p);Handles.color=new Color(.4f,1,.5f);
            EditorGUI.BeginChangeCheck();var q=Handles.Slider(p+Vector3.up*s*.25f,Vector3.up,s*.7f,Handles.ArrowHandleCap,0);
            if(EditorGUI.EndChangeCheck())Write("Nokta yüksekliği",()=>{var k=L.noktalar[chosen];k.yer.y=Mathf.Clamp(k.yer.y+q.y-p.y-s*.25f,-6,40);L.noktalar[chosen]=k;});
        }
        if(!L.kapali&&n>1)for(int k=0;k<2;k++)
        {
            var end=L.World(k==0?0:n-1);var before=L.World(k==0?1:n-2);var d=end-before;d.y=0;d.Normalize();float s=HandleUtility.GetHandleSize(end);Handles.color=new Color(.35f,.75f,1);
            if(d.sqrMagnitude>.5f&&Handles.Button(end+d*s*.55f,Quaternion.LookRotation(d),s*.16f,s*.16f,Handles.ConeHandleCap)){if(k==0)Write("Hattı uzat",()=>KitPlacer.Reverse(L));KitPlacer.Extend(L);return;}
        }
    }
    // The usual move arrows would sit on top of the points, so the whole line gets a handle of its own above them.
    void Whole()
    {
        bool mine=Tools.current==Tool.Move||Tools.current==Tool.Transform;Tools.hidden=mine;if(!mine)return;
        var mid=Vector3.zero;for(int i=0;i<L.noktalar.Count;i++)mid+=L.World(i)/L.noktalar.Count;
        float s=HandleUtility.GetHandleSize(mid);var at=mid+Vector3.up*s*1.3f;Handles.color=new Color(.9f,.9f,.9f);Handles.DrawDottedLine(mid,at,3);Handles.Label(at+Vector3.up*s*.2f,"Tümünü taşı",EditorStyles.whiteMiniLabel);
        EditorGUI.BeginChangeCheck();var to=Handles.Slider2D(at,Vector3.up,Vector3.right,Vector3.forward,s*.13f,Handles.CubeHandleCap,0);
        if(EditorGUI.EndChangeCheck()){var d=to-at;d.y=0;Undo.RecordObject(L.transform,"Hattı taşı");L.transform.position+=d;}
    }
    void OnDisable()=>Tools.hidden=false;
}
