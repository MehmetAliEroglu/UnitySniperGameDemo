using UnityEngine;
using System.Collections.Generic;

/// <summary>A visual clone only: no SoldierFactory, hitboxes, AI, inventory or mission events.</summary>
public sealed class DriveRider : MonoBehaviour
{
    public GameObject scout;
    public Material kit,cloth;
    public Transform[] feet;
    public Transform enter;
    readonly Dictionary<string,Transform> bones=new();
    readonly Transform[,] limbs=new Transform[4,3];
    Transform visual,hips,torso;
    Quaternion relaxed;
    bool attempted;
    float footDown,lean,reach;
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
    /// <param name="seated">0 standing beside the vehicle, 1 in the saddle or seat.</param>
    public void Pose(DriveCar car,bool show,float seated)
    {
        if(show&&!attempted)Create();
        if(!visual)return;
        if(visual.gameObject.activeSelf!=show)visual.gameObject.SetActive(show);
        if(!show)return;
        bool compact=car.Data.compact,bike=car.Data.bike;
        float dt=Time.deltaTime,speed=Mathf.Clamp01(car.Kph/car.Data.max);
        var seat=transform.InverseTransformPoint(car.seat.position);var eye=transform.InverseTransformPoint(car.cab.position);
        // Weight shift: the rider moves into the turn on ATVs and stays in line with a leaning motorcycle.
        lean=Mathf.MoveTowards(lean,car.turn*Mathf.Clamp01(car.Kph/30),dt*3.2f);
        reach=Mathf.MoveTowards(reach,car.braking?-.6f:car.throttle>.5f?.5f:0,dt*2.4f);
        var hip=compact?seat+new Vector3(car.Data.bike?lean*.03f:lean*.11f,.055f,-.02f-reach*.03f):new Vector3(seat.x,eye.y-.685f,seat.z-.02f);
        var start=(enter?transform.InverseTransformPoint(enter.position):new Vector3(-1.4f,0,0));start.y=.93f;
        float lift=compact?.34f:.10f;       // a leg swings over the saddle; a car seat only needs a small step
        visual.position+=transform.TransformPoint(Vector3.Lerp(start,hip,seated)+Vector3.up*(lift*Mathf.Sin(seated*Mathf.PI)))-hips.position;
        torso.localRotation=relaxed;
        float pitch=compact?(bike?17+speed*24:21+speed*8)+reach*7:-9-reach*3;
        torso.rotation=Quaternion.AngleAxis(pitch*seated,transform.right)*Quaternion.AngleAxis(-lean*(bike?5:compact?13:3),transform.forward)*torso.rotation;
        footDown=Mathf.MoveTowards(footDown,bike&&car.Kph<5?1:0,dt*3.4f);
        for(int j=0;j<2;j++)
        {
            float s=j==0?-1:1;
            var rest=transform.TransformPoint(start+new Vector3(s*.29f,-.02f,.151f));
            var grip=car.rig.grips[j]?car.rig.grips[j].position:rest;
            // One hand visits the gear lever during a change.
            if(!compact&&j==1&&car.Shifting&&car.rig.shifter)grip=car.rig.shifter.position+transform.up*.17f;
            var hand=Vector3.Lerp(rest,grip,seated);
            Fit(j,hand,transform.right*s*(compact?.95f:.68f)-transform.up*(compact?.35f:1)-transform.forward*.4f);
            var peg=feet!=null&&feet.Length>j&&feet[j]?transform.InverseTransformPoint(feet[j].position)+Vector3.up*.07f:hip+new Vector3(s*.15f,-.4f,.5f);
            if(!compact&&j==1)peg+=Vector3.right*(car.braking?-.10f:0)+Vector3.forward*(.03f*Mathf.Abs(car.throttle));
            var foot=Vector3.Lerp(start+new Vector3(s*.164f,-.85f,0),peg,seated);
            var world=transform.TransformPoint(foot);
            if(bike&&j==0&&footDown>0)
            {
                // Left boot supports the motorcycle whenever it stands still.
                var ground=transform.position-transform.right*.36f+transform.forward*.02f;
                if(car.wheels[1].contact)ground.y=car.wheels[1].hit.point.y;
                world=Vector3.Lerp(world,ground+Vector3.up*.09f,Mathf.SmoothStep(0,1,footDown)*seated);
            }
            Fit(j+2,world,transform.forward+transform.up*.37f+transform.right*s*(compact?.45f:.29f));
        }
    }
}
