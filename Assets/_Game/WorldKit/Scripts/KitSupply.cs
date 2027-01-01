using UnityEngine;

/// <summary>Araç ikmali: yakıt ve tamir noktası, taşınabilir bidon, tamir çantası.</summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Araç ikmali")]
public sealed class KitSupply : MonoBehaviour
{
    public enum Kind { Istasyon, Bidon, TamirCantasi }
    public Kind tur;
    [Tooltip("Kendiliğinden zemine otursun")] public bool zemineOtur=true;
    public static string Title(Kind k)=>k==Kind.Istasyon?"Yakıt ve tamir noktası":k==Kind.Bidon?"Yakıt bidonu":"Tamir çantası";
    static readonly string[] Files={"Service","Can","Kit"};
    public static GameObject Model(Kind k)=>Resources.Load<GameObject>("Drive/Built/"+Files[(int)k]);
    public void Settle()
    {
        if(zemineOtur&&KitSolver.Ground(transform.position,out float y,out _)&&Mathf.Abs(transform.position.y-y)>.002f){var p=transform.position;p.y=y;transform.position=p;}
        if(!Application.isPlaying)Preview();
    }
    public void Spawn(DriveSession pool)
    {
        if(tur==Kind.Istasyon)pool.Pump(transform.position,transform.rotation);else pool.Item(transform.position,transform.rotation,tur==Kind.Bidon);
        gameObject.SetActive(false);
    }
    string shown="";
    void Preview()
    {
        string key=tur.ToString();if(key==shown&&transform.Find("~ikmal"))return;
        KitGen.Clear(transform);shown="";var prefab=Model(tur);if(!prefab)return;
        KitGen.Preview(prefab,transform,"ikmal");shown=key;
    }
    void OnEnable(){shown="";KitSolver.Touch();}
    void OnValidate()=>KitSolver.Touch();
    void OnDrawGizmos()
    {
        Gizmos.color=new Color(.55f,1,.8f);var p=transform.position;float h=tur==Kind.Istasyon?2.4f:.8f;Gizmos.DrawLine(p,p+Vector3.up*h);Gizmos.DrawWireSphere(p+Vector3.up*(h+.12f),.12f);
    }
}
