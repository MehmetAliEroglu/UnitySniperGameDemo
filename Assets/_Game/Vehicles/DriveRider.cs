using UnityEngine;
using System.Collections.Generic;

// A visual clone only. No SoldierFactory, hitboxes, AI, inventory or mission events.
public sealed class DriveRider : MonoBehaviour
{
    public GameObject scout;
    public Material kit,cloth;
    readonly Dictionary<string,Transform> bones=new();
    readonly Transform[,] limbs=new Transform[4,3];
    Transform visual,hips,torso;
    Quaternion relaxed;
    bool attempted;
    void Create()
    {
        attempted=true;
        if(!scout)return;
        var copy=Instantiate(scout,transform,false);
        if(copy.TryGetComponent(out Animator animator))animator.enabled=false;
        foreach(var t in copy.GetComponentsInChildren<Transform>(true))bones[t.name]=t;
        string[] names={"UpperArm","LowerArm","Fist","UpperLeg","LowerLeg","Foot"};
        for(int i=0;i<4;i++)for(int j=0;j<3;j++)
        {
            string key=names[(i/2)*3+j]+(i%2==0?".L":".R");
            if(!bones.TryGetValue(key,out limbs[i,j])){Destroy(copy);return;}
        }
        foreach(string id in new[]{"Toe.L","Head_end","Hips","Torso"})
            if(!bones.ContainsKey(id)){Destroy(copy);return;}
        foreach(var r in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            r.enabled=r.name.EndsWith("_D1") && !r.name.Contains("_Carbine_");
            if(r.enabled){r.sharedMaterial=r.name.Contains("_Cloth_")?cloth:kit;r.updateWhenOffscreen=true;}
        }
        hips=bones["Hips"];torso=bones["Torso"];visual=copy.transform;
        var f=transform.InverseTransformVector(bones["Toe.L"].position-limbs[2,2].position);f.y=0;
        if(f.sqrMagnitude>.000001f)visual.localRotation=Quaternion.Inverse(Quaternion.LookRotation(f))*visual.localRotation;
        float h=transform.InverseTransformVector(bones["Head_end"].position-limbs[2,2].position).y;
        if(h>.01f)visual.localScale*=1.67f/h;
        relaxed=torso.localRotation;
    }
    void Fit(int index,Vector3 end,Vector3 pole)
    {
        var a=limbs[index,0];var b=limbs[index,1];var c=limbs[index,2];
        float upper=Vector3.Distance(a.position,b.position),lower=Vector3.Distance(b.position,c.position);
        var dir=(end-a.position).normalized;
        float length=Mathf.Clamp((end-a.position).magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
        float x=(upper*upper-lower*lower+length*length)/(2*length);
        var bend=Vector3.ProjectOnPlane(pole,dir).normalized;
        var mid=a.position+dir*x+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-x*x));
        a.rotation=Quaternion.FromToRotation(b.position-a.position,mid-a.position)*a.rotation;
        b.rotation=Quaternion.FromToRotation(c.position-b.position,dir*length+a.position-b.position)*b.rotation;
    }
    public void Pose(DriveCar car,bool show,float seated)
    {
        if(show&&!attempted)Create();
        if(!visual)return;
        if(visual.gameObject.activeSelf!=show)visual.gameObject.SetActive(show);
        if(!show)return;
        bool compact=car.Data.compact;
        float side=compact?0:-.46f;
        var position=new Vector3(side,compact?1.04f:.886f,compact?-.197f:-.237f);
        var start=new Vector3(compact?-1.02f:-1.54f,1.027f,0);
        visual.position+=transform.TransformPoint(Vector3.Lerp(start,position,seated)+Vector3.up*(.124f*Mathf.Sin(seated*Mathf.PI)))-hips.position;
        torso.localRotation=relaxed;
        torso.rotation=Quaternion.AngleAxis((compact?21:6)+(car.braking?5:0),transform.right)*torso.rotation;
        for(int j=0;j<2;j++)
        {
            float s=j==0?-1:1;
            var rest=transform.TransformPoint(start+new Vector3(s*.29f,-.02f,.151f));
            var hand=Vector3.Lerp(rest,car.grips[j].position,seated);
            Fit(j,hand,transform.right*s*.68f-transform.up-transform.forward*.4f);
            var foot=new Vector3(side+s*(compact?.285f:.142f),compact?.501f:.567f,compact?-.067f:.521f);
            Fit(j+2,transform.TransformPoint(Vector3.Lerp(start+new Vector3(s*.164f,-.892f,0),foot,seated)),transform.forward+transform.up*.37f+transform.right*s*.29f);
        }
    }
}
