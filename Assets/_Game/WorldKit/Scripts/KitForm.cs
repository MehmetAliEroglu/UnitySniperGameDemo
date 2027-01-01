using UnityEngine;
using Kit;

/// <summary>Yerleştirilebilir arazi şekli: dağ, sırt, tepe, yayla, vadi, çukur, krater, düzlük, uçurum, kumul.</summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Arazi şekli")]
public sealed class KitForm : MonoBehaviour
{
    public Form tur=Form.Mountain;
    [Tooltip("Yarım genişlik (m)")] public float genislik=90;
    [Tooltip("Yarım uzunluk (m)")] public float uzunluk=90;
    [Tooltip("Yükseklik ya da derinlik (m)")] public float yukseklik=60;
    [Range(0,1),Tooltip("0 yumuşak, 1 sarp ve kayalık")] public float sertlik=.6f;
    [Tooltip("Aynı şeklin başka bir hâli için değiştir")] public int tohum=1;
    public static string Title(Form f)=>f switch
    {
        Form.Mountain=>"Dağ",Form.Ridge=>"Sıradağ",Form.Hill=>"Tepe",Form.Plateau=>"Yayla",Form.Valley=>"Vadi",Form.Basin=>"Çanak / göl yatağı",
        Form.Crater=>"Krater",Form.Plain=>"Düzlük (ova)",Form.Cliff=>"Uçurum",_=>"Kumullar"
    };
    public Landform Data(Vector3 land)
    {
        var p=transform.position-land;
        return new Landform{kind=tur,x=p.x,z=p.z,yaw=transform.eulerAngles.y,a=Mathf.Max(4,genislik),b=Mathf.Max(4,uzunluk),h=yukseklik,rough=sertlik,seed=tohum};
    }
    void OnEnable()=>KitSolver.Touch();
    void OnDisable()=>KitSolver.Touch();
    void OnValidate()=>KitSolver.Touch();
    void OnDrawGizmos(){Gizmos.color=new Color(1,.82f,.3f,.9f);Gizmos.DrawIcon(transform.position+Vector3.up*3,"d_Terrain Icon",true);}
}
