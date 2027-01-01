using Roaming;
using UnityEngine;

/// <summary>Oyuncunun binip sürebileceği araç. Oyun başlayınca gerçek araca dönüşür.</summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Sürülebilir araç")]
public sealed class KitCar : MonoBehaviour
{
    public enum Model { Ranger, Titan, Nomad, Vortex, Falcon }
    public Model tur;
    [Range(0,100),Tooltip("Depodaki yakıt (%)")] public int yakit=75;
    [Tooltip("Yakıt hiç bitmesin")] public bool sinirsizYakit;
    [Range(0,100),Tooltip("100 sağlam. 0: önce tamir edilmesi gerekir")] public int saglamlik=100;
    [Tooltip("Kendiliğinden yola ya da araziye otursun. Hangar içinde, köprü altında kapat.")] public bool zemineOtur=true;
    public static string Title(Model m)=>Spec.All[(int)m].title;
    /// Fuel as DriveCar.Place understands it: an empty tank is a hair above "never runs dry".
    public int Fuel=>sinirsizYakit?0:Mathf.Max(1,yakit);

    public void Settle()
    {
        var t=transform;
        if(zemineOtur&&KitSolver.Ground(t.position,out float y,out var n))
        {
            var p=t.position;if(Mathf.Abs(p.y-y)>.002f){p.y=y;t.position=p;}
            var f=t.forward;if(new Vector2(f.x,f.z).sqrMagnitude<1e-4f)f=t.up;
            var turn=Quaternion.FromToRotation(Vector3.up,n)*Quaternion.Euler(0,Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg,0);
            if(Quaternion.Angle(t.rotation,turn)>.15f)t.rotation=turn;
        }
        if(!Application.isPlaying)Preview();
    }
    /// Puts the real vehicle here. The marker stays behind, switched off.
    public void Spawn(DriveSession pool)
    {
        var p=transform.position;
        if(Physics.Raycast(p+Vector3.up*1.2f,Vector3.down,out var hit,4,~0,QueryTriggerInteraction.Ignore))p=hit.point;
        pool.Add((int)tur,p,transform.rotation,Fuel,saglamlik);gameObject.SetActive(false);
    }
    string shown="";
    void Preview()
    {
        string key=tur.ToString();if(key==shown&&transform.Find("~araç"))return;
        KitGen.Clear(transform);shown="";
        var prefab=DriveSession.Model((int)tur);if(!prefab)return;            // the gizmo stands in until Setup Vehicles has run
        KitGen.Preview(prefab.gameObject,transform,"araç");shown=key;
    }
    void OnEnable(){shown="";KitSolver.Touch();}
    void OnValidate()=>KitSolver.Touch();
    void OnDrawGizmos()
    {
        var p=transform.position;Gizmos.color=new Color(.26f,.92f,.99f);
        Gizmos.DrawLine(p+Vector3.up*2.2f,p+Vector3.up*3);Gizmos.DrawWireSphere(p+Vector3.up*3.15f,.15f);
        if(transform.childCount>0)return;
        bool small=tur>=Model.Vortex;Gizmos.matrix=transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up*(small?.6f:.95f),small?new Vector3(.9f,1.1f,2.1f):new Vector3(1.9f,1.8f,4.7f));Gizmos.DrawLine(Vector3.up,new Vector3(0,1,small?1.8f:3));
    }
}
