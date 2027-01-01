using System.Linq;
using UnityEditor;
using UnityEngine;
using Kit;

static class KitHandles
{
    /// Two sizes along the object's own axes; true when one was dragged.
    public static bool Sizes(Transform t,ref float a,ref float b,Color c)
    {
        var turn=Quaternion.Euler(0,t.eulerAngles.y,0);var p=t.position;Handles.color=c;Vector3 x=turn*Vector3.right,z=turn*Vector3.forward;
        Vector3 At(Vector3 q){q.y=KitSolver.Height(q+Vector3.up*900)+.2f;return q;}
        var old=At(p+x*a);for(int i=1;i<=56;i++){float k=i*Mathf.PI/28;var q=At(p+x*a*Mathf.Cos(k)+z*b*Mathf.Sin(k));Handles.DrawLine(old,q);old=q;}
        EditorGUI.BeginChangeCheck();
        foreach(float s in new[]{1f,-1f})
        {
            var q=At(p+x*a*s);var r=Handles.Slider(q,x*s,HandleUtility.GetHandleSize(q)*.1f,Handles.CubeHandleCap,0);a=Mathf.Max(2,a+Vector3.Dot(r-q,x*s));
            q=At(p+z*b*s);r=Handles.Slider(q,z*s,HandleUtility.GetHandleSize(q)*.1f,Handles.CubeHandleCap,0);b=Mathf.Max(2,b+Vector3.Dot(r-q,z*s));
        }
        return EditorGUI.EndChangeCheck();
    }
}
[CustomEditor(typeof(KitForm)),CanEditMultipleObjects]
public sealed class KitFormEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();var k=serializedObject.FindProperty("tur");int now=EditorGUILayout.Popup("Şekil",k.enumValueIndex,((Form[])System.Enum.GetValues(typeof(Form))).Select(KitForm.Title).ToArray());if(now!=k.enumValueIndex)k.enumValueIndex=now;
        DrawPropertiesExcluding(serializedObject,"m_Script","tur");if(GUILayout.Button("Başka bir biçim dene"))serializedObject.FindProperty("tohum").intValue=Random.Range(1,9999);
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("Sahnede: kenardaki küpler genişlik ve uzunluğu, yeşil ok yüksekliği değiştirir. Y ekseninde döndürebilirsin.",MessageType.Info);
    }
    void OnSceneGUI()
    {
        var f=(KitForm)target;if(KitPlacer.Busy||KitBrush.On)return;float a=f.genislik,b=f.uzunluk;
        if(KitHandles.Sizes(f.transform,ref a,ref b,new Color(1,.8f,.3f))){Undo.RecordObject(f,"Arazi şekli");f.genislik=a;f.uzunluk=b;KitPlacer.Changed(f);}
        if(f.tur==Form.Plain)return;
        var p=f.transform.position;p.y=KitSolver.Height(p+Vector3.up*900);float s=HandleUtility.GetHandleSize(p);p.y+=s*1.25f;Handles.color=new Color(.4f,1,.5f);
        EditorGUI.BeginChangeCheck();var q=Handles.Slider(p,Vector3.up,s,Handles.ArrowHandleCap,0);
        if(EditorGUI.EndChangeCheck()){bool pit=f.tur==Form.Valley||f.tur==Form.Basin||f.tur==Form.Crater;Undo.RecordObject(f,"Arazi yüksekliği");f.yukseklik=Mathf.Clamp(f.yukseklik+(q.y-p.y)*(pit?-1:1),.3f,220);KitPlacer.Changed(f);}
    }
}
[CustomEditor(typeof(KitGrove)),CanEditMultipleObjects]
public sealed class KitGroveEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();var k=serializedObject.FindProperty("tur");int now=EditorGUILayout.Popup("Tür",k.enumValueIndex,((KitGrove.Kind[])System.Enum.GetValues(typeof(KitGrove.Kind))).Select(KitGrove.Title).ToArray());if(now!=k.enumValueIndex)k.enumValueIndex=now;
        DrawPropertiesExcluding(serializedObject,"m_Script","tur");serializedObject.ApplyModifiedProperties();
        EditorGUILayout.LabelField("Bitki sayısı",((KitGrove)target).plants.Count+(((KitGrove)target).plants.Count>=KitGrove.Most*.9f?" (üst sınır)":""));
    }
    void OnSceneGUI()
    {
        var g=(KitGrove)target;if(KitPlacer.Busy||KitBrush.On)return;float a=g.genislik,b=g.uzunluk;
        if(KitHandles.Sizes(g.transform,ref a,ref b,new Color(.45f,1,.45f))){Undo.RecordObject(g,"Orman alanı");g.genislik=a;g.uzunluk=b;KitPlacer.Changed(g);}
    }
}
[CustomEditor(typeof(KitSoldier)),CanEditMultipleObjects]
public sealed class KitSoldierEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();var r=serializedObject.FindProperty("rol");int now=EditorGUILayout.Popup("Rol",r.enumValueIndex,((KitSoldier.Role[])System.Enum.GetValues(typeof(KitSoldier.Role))).Select(KitSoldier.Title).ToArray());if(now!=r.enumValueIndex)r.enumValueIndex=now;
        var role=(KitSoldier.Role)r.enumValueIndex;bool walks=role==KitSoldier.Role.Devriye||role==KitSoldier.Role.Komutan;
        if(role==KitSoldier.Role.Gorevli){var j=serializedObject.FindProperty("gorev");int next=EditorGUILayout.Popup("Görev",j.enumValueIndex,((KitSoldier.Job[])System.Enum.GetValues(typeof(KitSoldier.Job))).Select(KitSoldier.Title).ToArray());if(next!=j.enumValueIndex)j.enumValueIndex=next;}
        DrawPropertiesExcluding(serializedObject,walks?new[]{"m_Script","rol","gorev","yatarak"}:role==KitSoldier.Role.Nisanci?new[]{"m_Script","rol","gorev","rota"}:new[]{"m_Script","rol","gorev","rota","yatarak"});
        serializedObject.ApplyModifiedProperties();var s=(KitSoldier)target;
        if(walks)
        {
            if(GUILayout.Button("Rotaya nokta ekle")){Undo.RecordObject(s,"Rota");var last=s.rota.Count>0?s.rota[s.rota.Count-1]:Vector3.zero;s.rota.Add(last+new Vector3(0,0,6));KitPlacer.Changed(s);}
            EditorGUILayout.HelpBox("Rota noktalarını sahnede sürükle; Ctrl+tık siler. Asker sırayla gezip başa döner.",MessageType.Info);
        }
        if(role==KitSoldier.Role.Gorevli)EditorGUILayout.HelpBox("Seni fark edene ya da alarm çalana kadar işini yapar, sonra silahını alıp savaşır.",MessageType.Info);
    }
    void OnSceneGUI()
    {
        var s=(KitSoldier)target;if(KitPlacer.Busy||KitBrush.On||s.rol!=KitSoldier.Role.Devriye&&s.rol!=KitSoldier.Role.Komutan)return;
        for(int i=0;i<s.rota.Count;i++)
        {
            var p=s.Stop(s.rota[i]);float h=HandleUtility.GetHandleSize(p);Handles.color=new Color(1,.65f,.2f);Handles.Label(p+Vector3.up*h*.25f,(i+1).ToString(),EditorStyles.whiteBoldLabel);
            if(Event.current.control){if(Handles.Button(p,Quaternion.identity,h*.12f,h*.14f,Handles.SphereHandleCap)){Undo.RecordObject(s,"Rota");s.rota.RemoveAt(i);KitPlacer.Changed(s);return;}continue;}
            EditorGUI.BeginChangeCheck();Handles.Slider2D(p,Vector3.up,Vector3.right,Vector3.forward,h*.12f,Handles.SphereHandleCap,0);
            if(EditorGUI.EndChangeCheck()&&KitPlacer.Point(Event.current.mousePosition,out var to))
            {
                Undo.RecordObject(s,"Rota");var d=Quaternion.Euler(0,-s.transform.eulerAngles.y,0)*(to-s.transform.position);s.rota[i]=new Vector3(d.x,s.zemineOtur?0:s.rota[i].y,d.z);KitPlacer.Changed(s);
            }
        }
    }
}
[CustomEditor(typeof(KitLand))]
public sealed class KitLandEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();DrawPropertiesExcluding(serializedObject,"m_Script");serializedObject.ApplyModifiedProperties();
        EditorGUILayout.LabelField("Son hesap",$"{KitSolver.Milliseconds:0} ms");GUILayout.Space(6);EditorGUILayout.LabelField("Arazi fırçası",EditorStyles.boldLabel);KitBrush.Panel();
    }
}
[CustomEditor(typeof(KitWorld))]
public sealed class KitWorldEditor : Editor
{
    static readonly (string name,System.Action<KitWorld> set)[] Presets=
    {
        ("Açık gün",w=>{w.saat=10;w.bulut=.25f;w.sis=.1f;w.yagmur=w.karYagisi=w.toz=0;}),("Gün batımı",w=>{w.saat=17.6f;w.bulut=.35f;w.sis=.2f;w.yagmur=w.karYagisi=w.toz=0;}),("Gece",w=>{w.saat=23;w.bulut=.3f;w.sis=.15f;w.yagmur=w.karYagisi=w.toz=0;}),
        ("Sisli sabah",w=>{w.saat=7.2f;w.bulut=.6f;w.sis=.75f;w.yagmur=w.karYagisi=w.toz=0;}),("Fırtına",w=>{w.saat=14;w.bulut=.95f;w.sis=.35f;w.yagmur=.9f;w.karYagisi=w.toz=0;w.ruzgar=7;w.hamle=.6f;}),
        ("Kar yağışı",w=>{w.iklim=KitWorld.Climate.Kar;w.saat=11;w.bulut=.8f;w.sis=.35f;w.yagmur=w.toz=0;w.karYagisi=.7f;w.karOrtusu=1;}),("Çöl tozu",w=>{w.iklim=KitWorld.Climate.Col;w.saat=13;w.bulut=.2f;w.sis=.3f;w.yagmur=w.karYagisi=w.karOrtusu=0;w.toz=.7f;w.ruzgar=5;})
    };
    public override void OnInspectorGUI()
    {
        var w=(KitWorld)target;EditorGUILayout.LabelField("Hazır hava",EditorStyles.boldLabel);
        for(int i=0;i<Presets.Length;i+=4)using(new EditorGUILayout.HorizontalScope())for(int k=i;k<Mathf.Min(i+4,Presets.Length);k++)if(GUILayout.Button(Presets[k].name)){Undo.RecordObject(w,"Hazır hava");Presets[k].set(w);KitPlacer.Changed(w);}
        serializedObject.Update();DrawPropertiesExcluding(serializedObject,"m_Script");serializedObject.ApplyModifiedProperties();
    }
}
