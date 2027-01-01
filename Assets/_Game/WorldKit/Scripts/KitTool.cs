using UnityEngine;

// The spanner or the binoculars of a soldier at work. Offsets come from ArtSource/Characters/tasks.py (TOOLS),
// measured in the rest pose, so the prefab and not the animated copy tells how the hand is turned.
public sealed class KitTool : MonoBehaviour
{
    SoldierBrain owner;
    public static KitTool Give(KuzgunVisual prefab,KuzgunVisual look,string clip,SoldierBrain brain=null)
    {
        bool glasses=clip=="Binoculars";if(!glasses&&(clip==null||!clip.StartsWith("Repair")))return null;
        string bone=glasses?"Head":"Fist.R";Transform rest=Deep(prefab.transform,bone),hand=Deep(look.transform,bone);if(!rest||!hand)return null;
        var tool=KitShelf.Build(glasses?"Binocular":"Wrench",hand,KitShelf.Solid.None);if(!tool)return null;
        var root=prefab.transform;
        Vector3 at=rest.position+root.rotation*(glasses?new Vector3(0,.075f,.175f):new Vector3(.085f,-.032f,-.08f));
        tool.transform.localPosition=rest.InverseTransformPoint(at);
        tool.transform.localRotation=Quaternion.Inverse(rest.rotation)*root.rotation;
        float s=Mathf.Abs(rest.lossyScale.x);tool.transform.localScale=Vector3.one/Mathf.Max(1e-5f,s);
        if(!brain)return null;
        var t=tool.AddComponent<KitTool>();t.owner=brain;return t;
    }
    static Transform Deep(Transform t,string name)
    {
        if(t.name==name)return t;
        foreach(Transform c in t){var r=Deep(c,name);if(r)return r;}
        return null;
    }
    void LateUpdate()
    {
        if(owner&&owner.enabled&&owner.TaskPose!=null)return;
        // Work is over: the tool falls where the hand was.
        transform.SetParent(null,true);transform.localScale=Vector3.one;
        var c=gameObject.AddComponent<BoxCollider>();c.size=new Vector3(.06f,.03f,.26f);c.center=Vector3.forward*(name=="Wrench"?.13f:0);
        var r=gameObject.AddComponent<Rigidbody>();r.mass=.8f;Destroy(r,5);Destroy(this);
        gameObject.layer=2;
    }
}
