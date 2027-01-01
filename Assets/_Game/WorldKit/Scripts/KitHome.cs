using System.Collections.Generic;
using UnityEngine;

// Building with rooms. Tells soldiers and the weather what is indoors, and lights the lamp at night.
public sealed class KitHome : MonoBehaviour
{
    public Vector3 yarim=new(3.88f,0,3.4f);          // half size of the inside
    public float alt=-1,ust=6;
    public Light lamba;
    static readonly List<KitHome> all=new();
    void OnEnable()=>all.Add(this);
    void OnDisable()=>all.Remove(this);
    void Update(){if(lamba)lamba.enabled=KitSky.Dark;}
    public static bool Indoors(Vector3 p)
    {
        foreach(var h in all)
        {
            var q=h.transform.InverseTransformPoint(p);
            if(Mathf.Abs(q.x)<h.yarim.x&&Mathf.Abs(q.z)<h.yarim.z&&q.y>h.alt&&q.y<h.ust)return true;
        }
        return false;
    }
}
