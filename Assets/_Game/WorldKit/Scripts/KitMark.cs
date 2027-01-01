using UnityEngine;

/// <summary>Görünmeyen işaret: oyuncunun başladığı yer, kaçış noktası, askerlerin kullanacağı siper.</summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/İşaret")]
public sealed class KitMark : MonoBehaviour
{
    public enum Kind { Baslangic, Kacis, Siper }
    public Kind tur;
    [Tooltip("Kaçış noktasının yarıçapı (m)")] public float yaricap=4;
    [Tooltip("Kapatırsan verdiğin yükseklikte kalır (kule, çatı, köprü)")] public bool zemineOtur=true;
    [Tooltip("Zeminden yükseklik (m). Nişancı kulesinin katı 6, alçak platformunki 3.")] public float yukseklik;
    public static string Title(Kind k)=>k==Kind.Baslangic?"Oyuncu başlangıcı":k==Kind.Kacis?"Kaçış noktası":"Siper noktası";
    static readonly Color[] Tint={new(.35f,.75f,1),new(.3f,1,.45f),new(1,.7f,.3f)};
    public void Settle()
    {
        if(!zemineOtur||!KitSolver.Ground(transform.position,out float y,out _))return;
        var p=transform.position;if(Mathf.Abs(p.y-y-yukseklik)>.002f){p.y=y+yukseklik;transform.position=p;}
    }
    void OnEnable()=>KitSolver.Touch();
    void OnDrawGizmos()
    {
        Gizmos.color=Tint[(int)tur];var p=transform.position;
        float r=tur==Kind.Kacis?yaricap:tur==Kind.Siper?.35f:.5f;
        for(int i=0;i<28;i++)
        {
            float a=i*Mathf.PI/14,b=(i+1)*Mathf.PI/14;
            Gizmos.DrawLine(p+new Vector3(Mathf.Cos(a),.02f,Mathf.Sin(a))*r,p+new Vector3(Mathf.Cos(b),.02f,Mathf.Sin(b))*r);
        }
        if(tur==Kind.Baslangic)
        {
            Gizmos.DrawWireCube(p+Vector3.up*.9f,new Vector3(.6f,1.8f,.6f));var e=p+Vector3.up*1.6f;
            Gizmos.DrawLine(e,e+transform.forward*2);Gizmos.DrawLine(e+transform.forward*2,e+transform.forward*1.5f+transform.right*.3f);Gizmos.DrawLine(e+transform.forward*2,e+transform.forward*1.5f-transform.right*.3f);
        }
        else if(tur==Kind.Kacis)Gizmos.DrawLine(p,p+Vector3.up*12);
        else Gizmos.DrawLine(p,p+Vector3.up*1.1f);
    }
}
