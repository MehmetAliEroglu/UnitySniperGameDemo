using UnityEngine;

/// <summary>Tek parça model. Taşıdıkça araziye oturur; binalar altlarındaki zemini düzler.</summary>
[ExecuteAlways,DisallowMultipleComponent,SelectionBase,AddComponentMenu("Dünya Kurucu/Parça")]
public sealed class KitPiece : MonoBehaviour
{
    [Tooltip("Kendiliğinden zemine otursun. Çatıya ya da havaya koymak için kapat.")] public bool zemineOtur=true;
    [Tooltip("Zeminden yükseklik (m)")] public float yukseklik;
    [Range(0,1),Tooltip("0 hep dik durur, 1 yamaçla birlikte yatar")] public float yamacaYat;
    [Tooltip("Altındaki araziyi düzler")] public bool zeminiDuzle;
    [Tooltip("Düzlenecek alan: genişlik ve derinlik (m)")] public Vector2 taban=new(8,7);
    [Tooltip("Evin bodrumu var: arazide açıklık bırakılır")] public bool bodrum;
    [Tooltip("Fren izi, yağ, döküntü gibi yassı modeller yüzeyin her noktasına oturur")] public string serilen="";
    int laid;
    public bool Padded=>zeminiDuzle&&zemineOtur&&isActiveAndEnabled;
    public Kit.Pad Pad(Vector3 land)
    {
        var p=transform.position-land;var s=transform.lossyScale;
        return new Kit.Pad{x=p.x,z=p.z,yaw=transform.eulerAngles.y,w=taban.x*Mathf.Abs(s.x),d=taban.y*Mathf.Abs(s.z),cellar=bodrum&&Mathf.Abs(s.x-1)<.01f&&Mathf.Abs(s.z-1)<.01f};
    }
    /// True when something moved. Writes the transform only then, so opening a scene does not mark it as changed.
    public bool Settle()
    {
        if(!zemineOtur){Lay();return false;}
        var t=transform;var p=t.position;if(!KitSolver.Ground(p,out float y,out var n))return false;
        float want=y+yukseklik+(zeminiDuzle?.02f:0);bool moved=false;
        if(Mathf.Abs(p.y-want)>.002f){p.y=want;t.position=p;moved=true;}
        var turn=Quaternion.FromToRotation(Vector3.up,Vector3.Slerp(Vector3.up,n,yamacaYat))*Quaternion.Euler(0,Heading(t),0);
        if(Quaternion.Angle(t.rotation,turn)>.15f){t.rotation=turn;moved=true;}
        Lay();return moved;
    }
    // Flat things are a copy of their mesh with every corner put on the road or the soil beneath it.
    void Lay()
    {
        if(string.IsNullOrEmpty(serilen))return;
        var m=KitShelf.Find(serilen);if(m==null||!m.lod[0].isReadable)return;
        var t=transform;var fit=t.localToWorldMatrix*m.basis;var v=m.lod[0].vertices;int h=17;float foot=t.position.y;
        for(int i=0;i<v.Length;i++)
        {
            var w=fit.MultiplyPoint3x4(v[i]);float own=w.y-foot;
            if(KitSolver.Ground(w,out float y,out _))w.y=y+own;
            v[i]=t.InverseTransformPoint(w);unchecked{h=h*31+(int)(w.x*200);h=h*31+(int)(w.y*200);h=h*31+(int)(w.z*200);}
        }
        if(h==laid&&t.Find("~serili"))return;
        laid=h;KitGen.Clear(t);
        var mesh=Instantiate(m.lod[0]);mesh.name="~serili";mesh.hideFlags=KitGen.MeshFlags;mesh.vertices=v;mesh.RecalculateBounds();
        // Normals were written for the model's own axes.
        var n=mesh.normals;var turn=t.worldToLocalMatrix*fit;for(int i=0;i<n.Length;i++)n[i]=turn.MultiplyVector(n[i]).normalized;mesh.normals=n;
        var go=KitGen.Node(t,"serili").gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=KitLook.Get(m.cloth);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void OnDestroy(){if(serilen!="")KitGen.Free(transform);}
    // Heading of the forward axis, which does not change when the piece is tilted again.
    static float Heading(Transform t)
    {
        var f=t.forward;if(new Vector2(f.x,f.z).sqrMagnitude<1e-4f)f=t.up;
        return Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;
    }
    void OnEnable(){laid=0;if(zeminiDuzle)KitSolver.Touch();else KitSolver.Touch(this);}
    void OnDisable(){if(zeminiDuzle)KitSolver.Touch();}
    void OnValidate()=>KitSolver.Touch();
}
