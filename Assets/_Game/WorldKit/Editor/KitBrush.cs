using UnityEditor;
using UnityEngine;
using Kit;

/// <summary>Arazi fırçası: yükselt, alçalt, düzle, yumuşat, boya.</summary>
[InitializeOnLoad]
public static class KitBrush
{
    public static bool On;
    static Sculpt.Tool tool;
    static float radius=18,strength=.5f,level;
    static bool painting;
    static double last;
    static readonly string[] Names={"Yükselt","Alçalt","Düzle","Yumuşat","Toprak iz","Orman altı","Çamur","Tarla","Çıplak toprak","Sil"};
    static readonly string[] Notes={"Basılı tutup gezdir: zemin yükselir.","Zemin alçalır. Göl ya da dere yatağı için.","Bastığın yerin yüksekliğine düzler.","Sert geçişleri yumuşatır.","Araç ve ayak izi olan çıplak toprak.","Yaprak ve ibre örtüsü.","Islak çamur.","Sürülmüş tarla.","Otu azaltır.","Fırça izlerini siler (dağlara dokunmaz)."};
    static KitBrush(){SceneView.duringSceneGui+=Gui;}
    public static void Panel()
    {
        var land=KitSolver.Land;if(!land){EditorGUILayout.HelpBox("Sahnede arazi yok. Dünya sekmesinden yeni dünya kur ya da arazi ekle.",MessageType.Info);return;}
        bool was=On;On=GUILayout.Toggle(On,On?"Fırça AÇIK (kapatmak için bas ya da Esc)":"Fırçayı aç","Button",GUILayout.Height(30));if(On&&!was)KitPlacer.Drop();
        tool=(Sculpt.Tool)GUILayout.SelectionGrid((int)tool,Names,2,GUILayout.Height(130));
        EditorGUILayout.HelpBox(Notes[(int)tool],MessageType.None);
        radius=EditorGUILayout.Slider("Yarıçap (m)",radius,3,120);strength=EditorGUILayout.Slider("Güç",strength,.05f,1);
        EditorGUILayout.LabelField("Sahne görünümünde [ ve ] yarıçapı değiştirir, Shift ters çalışır.",EditorStyles.miniLabel);
        if(GUILayout.Button("Bütün fırça izlerini sil")&&EditorUtility.DisplayDialog("Arazi fırçası","Bütün fırça izleri silinsin mi? Dağlar ve yollar kalır.","Sil","Vazgeç"))
        {Undo.RecordObject(land,"Fırça izlerini sil");land.firca="";KitPlacer.Changed(land);}
    }
    static void Gui(SceneView view)
    {
        var land=KitSolver.Land;if(!On||!land||land.relief==null||Application.isPlaying)return;
        var e=Event.current;int id=GUIUtility.GetControlID(FocusType.Passive);
        if(e.type==EventType.Layout){HandleUtility.AddDefaultControl(id);return;}
        if(e.type==EventType.KeyDown)
        {
            if(e.keyCode==KeyCode.Escape){On=false;e.Use();return;}
            if(e.keyCode==KeyCode.LeftBracket||e.keyCode==KeyCode.RightBracket){radius=Mathf.Clamp(radius*(e.keyCode==KeyCode.LeftBracket?.85f:1.18f),3,120);e.Use();}
        }
        bool hit=land.Ray(HandleUtility.GUIPointToWorldRay(e.mousePosition),out var p);
        if(e.type==EventType.MouseDown&&e.button==0&&!e.alt&&hit)
        {
            GUIUtility.hotControl=id;painting=true;level=p.y-land.Origin.y;last=0;Dab(land,p,e.shift);e.Use();
        }
        else if(e.type==EventType.MouseDrag&&painting){if(hit)Dab(land,p,e.shift);e.Use();}
        else if(e.type==EventType.MouseUp&&painting)
        {
            painting=false;GUIUtility.hotControl=0;Undo.RecordObject(land,"Arazi fırçası");land.Store();KitPlacer.Changed(land);e.Use();
        }
        if(e.type==EventType.MouseMove)view.Repaint();
        if(e.type!=EventType.Repaint||!hit)return;
        Handles.color=new Color(.4f,.9f,1,.9f);
        for(int k=0;k<2;k++)
        {
            float r=radius*(k==0?1:.5f);var old=Around(land,p,r,0);
            for(int i=1;i<=48;i++){var q=Around(land,p,r,i*Mathf.PI/24);Handles.DrawLine(old,q);old=q;}
        }
    }
    static Vector3 Around(KitLand land,Vector3 p,float r,float a)
    {
        var q=p+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);q.y=land.relief.Height(q.x-land.Origin.x,q.z-land.Origin.z)+land.Origin.y+.15f;return q;
    }
    static void Dab(KitLand land,Vector3 p,bool inverse)
    {
        double now=EditorApplication.timeSinceStartup;float dt=last==0?.03f:Mathf.Clamp((float)(now-last),0,.1f);if(last!=0&&dt<.015f)return;last=now;
        var t=tool;if(inverse)t=t==Sculpt.Tool.Raise?Sculpt.Tool.Lower:t==Sculpt.Tool.Lower?Sculpt.Tool.Raise:t>=Sculpt.Tool.Track?Sculpt.Tool.Erase:t;
        float power=strength*dt*(t==Sculpt.Tool.Raise||t==Sculpt.Tool.Lower?Mathf.Max(4,radius*.35f):t==Sculpt.Tool.Flatten||t==Sculpt.Tool.Smooth?12:5);
        var r=land.relief;land.Brush(true).Dab(t,p.x-land.Origin.x,p.z-land.Origin.z,radius,power,land.Size,(x,z)=>level-r.Natural(x,z));
        KitSolver.Touch();
    }
}
