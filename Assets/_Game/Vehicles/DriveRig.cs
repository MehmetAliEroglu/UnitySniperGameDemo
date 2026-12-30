using System;
using UnityEngine;
using Roaming;

/// <summary>
/// Everything that visibly moves on a vehicle: wheels, axles, dampers, fork, steering, doors, pedals, levers,
/// needles, wipers and the driver's hands. Reads DriveCar, never writes to it. All parts have identity rotation at rest.
/// </summary>
public sealed class DriveRig : MonoBehaviour
{
    [Serializable] public struct Hinge
    {
        public Transform part;
        public Vector3 axis;          // vehicle space
        public bool Valid=>part;
        public void Turn(float angle){if(part)part.localRotation=Quaternion.AngleAxis(angle,axis);}
    }
    [Serializable] public class Link      // follows one wheel vertically
    {
        public Transform part;
        public int wheel;
        public Vector3 rest;
        public float length;              // damper: rest length; arm: reach from pivot to hub (signed)
    }
    public Hinge steering,speed,rpm,fuel,temperature;
    public Hinge[] wipers;
    public Transform[] doors,pedals,axles,calipers,grips,arms,elbows;   // doors: driver, passenger, rear L, rear R
    public Transform shifter,handbrake,ignition,swing,hood,cluster,nav;
    public Vector3 clusterAxis,clusterUp;
    public Link[] struts,links;
    public Vector3[] wheelRest;
    public float dialSpeed=180,dialRpm=7000,swingReach=.57f;
    public Vector3 forkAxis;

    public float DriverDoor{get;private set;}
    public bool Moving=>wantDoor>0||DriverDoor>.5f||settle>0;
    public bool InCockpit{get;private set;}
    DriveCar car;
    float wantDoor,settle,brakeLever=1,gas,brake,needleS,needleR,needleF,needleT,sweep,wiper,spinF,shiftKick,warm,wheelAngle;
    Vector3 hoodRest,ignitionRest;
    Vector3[] gripAt;Quaternion[] gripTurn;
    TextMesh display;
    MaterialPropertyBlock block;
    Renderer navScreen;
    Texture2D mapImage;
    float mapSize;
    Transform arrow;

    public void Prepare(DriveCar owner)
    {
        car=owner;block=new MaterialPropertyBlock();
        if(hood)hoodRest=hood.localPosition;
        if(ignition)ignitionRest=ignition.localPosition;
        foreach(var g in grips)if(g)g.gameObject.SetActive(false);
        foreach(var a in arms)if(a)a.gameObject.SetActive(false);
        gripAt=Array.ConvertAll(grips,g=>g?g.localPosition:Vector3.zero);
        gripTurn=Array.ConvertAll(grips,g=>g?g.localRotation:Quaternion.identity);
        settle=.5f;
        Frame();
    }
    /// Seat position of the first person camera: far enough back and low enough that the gauges and both hands stay in the picture.
    public float ViewPitch{get;private set;}=4;
    public Vector3 ViewShift{get;private set;}
    void Frame()
    {
        if(grips.Length<2||!grips[0]||!grips[1]||!car.cab)return;
        var v=car.transform.InverseTransformPoint((grips[0].position+grips[1].position)*.5f)-car.transform.InverseTransformPoint(car.cab.position);
        if(v.y>=0)return;
        // A car has a head restraint about 10 cm behind the eye, so the rest is gained by sitting lower.
        float tan=Mathf.Tan(46*Mathf.Deg2Rad);
        float back=Mathf.Clamp(-v.y/tan-v.z,0,car.Data.compact?.16f:.05f);
        float drop=car.Data.compact?0:Mathf.Clamp(-v.y-(v.z+back)*tan,0,.11f);
        ViewShift=new Vector3(0,-drop,-back);
        ViewPitch=Mathf.Clamp(Mathf.Atan2(-v.y-drop,v.z+back)*Mathf.Rad2Deg+4-36,4,17);
    }
    public void Door(bool open){wantDoor=open?1:0;}
    public void Cockpit(bool state)
    {
        InCockpit=state;
        foreach(var g in grips)if(g)g.gameObject.SetActive(state);
        foreach(var a in arms)if(a)a.gameObject.SetActive(state);
        if(state&&!display&&cluster)BuildDisplay();
        if(display)display.gameObject.SetActive(state);
    }
    public void Map(Texture2D image,float size){mapImage=image;mapSize=size;if(nav)navScreen=nav.GetComponentInChildren<Renderer>();}

    void BuildDisplay()
    {
        var go=new GameObject("Digital cluster");go.transform.SetParent(cluster,false);
        // TextMesh faces its own -Z; the marker axis points at the driver.
        go.transform.localRotation=Quaternion.LookRotation(-clusterAxis,clusterUp);
        display=go.AddComponent<TextMesh>();display.anchor=TextAnchor.MiddleCenter;display.alignment=TextAlignment.Center;
        display.characterSize=car.Data.compact?.0011f:.0019f;display.fontSize=44;display.richText=true;
        display.color=new Color(.86f,.95f,1);
    }

    public void Tick(float dt)
    {
        if(!car)return;
        settle=Mathf.Max(0,settle-dt);
        if(car.active)settle=1.5f;
        Suspension(dt);
        Controls(dt);
        Needles(dt);
        if(InCockpit){Hands();Screens();}
    }

    void Suspension(float dt)
    {
        var body=car.transform;
        for(int i=0;i<car.wheels.Length;i++)
        {
            var w=car.wheels[i];
            w.wheel.GetWorldPose(out Vector3 p,out Quaternion q);
            if(car.Data.bike&&w.front){spinF+=w.wheel.rpm*6*dt;continue;}
            w.visual.SetPositionAndRotation(p,q);
            if(i<calipers.Length&&calipers[i])
                calipers[i].SetPositionAndRotation(p,body.rotation*Quaternion.Euler(0,w.wheel.steerAngle,0));
        }
        float Travel(int i)=>body.InverseTransformPoint(car.wheels[i].visual.position).y-wheelRest[i].y;
        if(car.Data.bike)
        {
            car.wheels[0].wheel.GetWorldPose(out Vector3 p,out _);
            float up=body.InverseTransformPoint(p).y-wheelRest[0].y;
            float slide=up/Mathf.Max(.5f,forkAxis.y);
            foreach(var s in struts)if(s.wheel==0&&s.part)
            {
                s.part.localPosition=s.rest+forkAxis*slide;
                car.wheels[0].visual.SetPositionAndRotation(s.part.position,s.part.rotation*Quaternion.Euler(spinF%360,0,0));
            }
            if(swing)swing.localRotation=Quaternion.Euler(Mathf.Asin(Mathf.Clamp(Travel(1)/swingReach,-.5f,.5f))*Mathf.Rad2Deg,0,0);
        }
        else for(int i=0;i<axles.Length;i++)
        {
            // Solid axle: stays on the line between its two wheel centres.
            int l=i*2,r=l+1;
            Vector3 a=body.InverseTransformPoint(car.wheels[l].visual.position),b=body.InverseTransformPoint(car.wheels[r].visual.position);
            axles[i].localPosition=(a+b)*.5f;
            axles[i].localRotation=Quaternion.FromToRotation(Vector3.right,(b-a).normalized);
        }
        foreach(var s in struts)
        {
            if(!s.part||car.Data.bike&&s.wheel==0)continue;
            float dy=Travel(s.wheel)*(car.Data.compact?.62f:1);
            s.part.localPosition=s.rest+Vector3.up*dy;
            s.part.localScale=new Vector3(1,Mathf.Clamp((s.length-dy)/s.length,.4f,1.6f),1);
        }
        foreach(var s in links)if(s.part)
            s.part.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(Travel(s.wheel),Mathf.Abs(s.length))*Mathf.Rad2Deg*Mathf.Sign(s.length));
    }

    void Controls(float dt)
    {
        float k=car.Data.compact?1:2.6f;
        wheelAngle=Mathf.Lerp(wheelAngle,car.Steer*k,1-Mathf.Exp(-dt*18));
        steering.Turn(wheelAngle);
        if(!car.Data.compact)
        {
            // The rim slides through the gloves on large angles, so the forearms never cross in front of the gauges.
            var slip=Quaternion.AngleAxis(46*(float)Math.Tanh(wheelAngle/46)-wheelAngle,steering.axis);
            for(int i=0;i<grips.Length;i++)
                if(grips[i]){grips[i].localPosition=slip*gripAt[i];grips[i].localRotation=slip*gripTurn[i];}
        }
        gas=Mathf.MoveTowards(gas,car.active?Mathf.Max(0,car.throttle*Mathf.Sign(car.Gear)):0,dt*6);
        brake=Mathf.MoveTowards(brake,car.active&&car.braking&&!car.handbrake?1:0,dt*7);
        if(pedals.Length>1)
        {
            if(pedals[0])pedals[0].localRotation=Quaternion.Euler(-13*gas,0,0);
            if(pedals[1])pedals[1].localRotation=Quaternion.Euler(-11*brake,0,0);
        }
        brakeLever=Mathf.MoveTowards(brakeLever,car.handbrake||!car.active?1:0,dt*5);
        if(handbrake)handbrake.localRotation=Quaternion.Euler(27*Mathf.SmoothStep(0,1,brakeLever),0,0);
        shiftKick=Mathf.MoveTowards(shiftKick,car.Shifting?1:0,dt*9);
        if(shifter)
        {
            // Automatic: P/R/N/D gate; manual: a short push or pull for every change.
            float gate=!car.engine?14:car.Gear<0?7:-4;
            shifter.localRotation=Quaternion.Slerp(shifter.localRotation,Quaternion.Euler(gate+(car.manual?-9:-3)*shiftKick,0,car.manual?-6:0),1-Mathf.Exp(-dt*14));
        }
        if(ignition)
        {
            // Start button: pressed while the starter turns.
            bool press=car.engine&&car.Ignition<.45f;
            ignition.localPosition=Vector3.MoveTowards(ignition.localPosition,ignitionRest+Vector3.forward*(press?.006f:0),dt*.05f);
        }
        DriverDoor=Mathf.MoveTowards(DriverDoor,wantDoor*68,dt*(wantDoor>0?165:230));
        if(doors.Length>0&&doors[0])doors[0].localRotation=Quaternion.Euler(0,DriverDoor,0);
        bool rain=car.engine&&car.Rain>.05f;
        // Finish the stroke before parking, like a real wiper motor.
        if(rain||wiper>.001f)
        {
            float rate=rain?Mathf.Lerp(3.1f,7.4f,car.Rain):3.1f;
            float next=wiper+dt*rate;
            wiper=next>=Mathf.PI*2?(rain?next-Mathf.PI*2:0):next;
        }
        float stroke=(1-Mathf.Cos(wiper))*.5f;
        for(int i=0;i<wipers.Length;i++)wipers[i].Turn(-stroke*(i==0?84:i==1?82:74));
    }

    void Needles(float dt)
    {
        // Key-on self test: every needle runs to the end of its scale once and falls back.
        if(!car.engine)sweep=0;else sweep=Mathf.Min(1.4f,sweep+dt*1.3f);
        float test=sweep>0&&sweep<1?Mathf.Sin(sweep*Mathf.PI):0;
        bool on=car.engine||car.active;
        warm=Mathf.MoveTowards(warm,car.engine?(car.Health<30?1:.5f):0,dt*(car.engine?.025f:.008f));
        void Drive(ref float value,float target,Hinge h,float response)
        {
            value=Mathf.Lerp(value,Mathf.Max(target,test),1-Mathf.Exp(-dt*response));
            h.Turn(-135+270*Mathf.Clamp01(value));
        }
        Drive(ref needleS,car.active?car.Kph/dialSpeed:0,speed,9);
        Drive(ref needleR,car.RPM/dialRpm,rpm,16);
        Drive(ref needleF,on?car.fuelOn?car.Fuel*.01f:1:0,fuel,3);
        Drive(ref needleT,warm,temperature,3);
    }

    void Hands()
    {
        for(int i=0;i<arms.Length;i++)
        {
            if(!arms[i]||!elbows[i])continue;
            var dir=elbows[i].position-arms[i].position;
            if(dir.sqrMagnitude<.0001f)continue;
            // The forearm mesh runs along local +Y from the wrist.
            arms[i].rotation=Quaternion.LookRotation(Vector3.Cross(car.transform.right,dir).normalized,dir.normalized);
            // Long reaches stretch the sleeve so that its cut end always stays at the elbow, out of view.
            float parent=Mathf.Max(.001f,arms[i].parent.lossyScale.y);
            arms[i].localScale=new Vector3(1,dir.magnitude/(.31f*parent),1);
        }
    }

    void Screens()
    {
        if(display)
        {
            string gear=!car.engine?"P":car.Gear<0?"R":car.manual?"M"+car.Gear:"D"+car.Gear;
            string text=car.engine?gear+(car.headlights?"  <color=#5fd8ff>◐</color>":"")+(car.handbrake?"  <color=#ff4b38>(P)</color>":"")+
                (car.fuelOn&&car.Fuel<12?"  <color=#ffb030>YAKIT</color>":"")+(car.Health<35?"  <color=#ff4b38>MOTOR</color>":""):"<color=#68747c>OFF</color>";
            if(display.text!=text)display.text=text;
        }
        if(!navScreen||!mapImage||mapSize<=0)return;
        // Atlas rectangle of the screen is u 0..0.5, v 0.25..0.5: rescale it onto a window of the real map.
        float window=Mathf.Clamp(260/mapSize,.05f,.6f);
        var p=car.transform.position;
        float u=p.x/mapSize+.5f,v=p.z/mapSize+.5f;
        var st=new Vector4(window*2,window*2,u-window*.5f,v-window*.25f-window*.5f);
        navScreen.GetPropertyBlock(block);
        block.SetTexture("_BaseMap",mapImage);block.SetVector("_BaseMap_ST",st);
        block.SetColor("_BaseColor",car.engine?Color.white:Color.black);
        navScreen.SetPropertyBlock(block);
        if(!arrow)arrow=BuildArrow();
        arrow.localRotation=Quaternion.LookRotation(-navNormal,navUp)*Quaternion.Euler(0,0,-car.transform.eulerAngles.y);
        if(arrow.gameObject.activeSelf!=car.engine)arrow.gameObject.SetActive(car.engine);
    }
    static readonly Vector3 navNormal=new Vector3(0,.2079f,-.9781f),navUp=new Vector3(0,.9781f,.2079f);
    public Material arrowMaterial;
    Mesh arrowMesh;
    Transform BuildArrow()
    {
        var go=new GameObject("Position");go.transform.SetParent(nav,false);
        go.transform.localPosition=navNormal*.0165f;
        arrowMesh=new Mesh{name="Position"};
        arrowMesh.vertices=new[]{new Vector3(0,.011f,0),new Vector3(.007f,-.008f,0),new Vector3(0,-.004f,0),new Vector3(-.007f,-.008f,0)};
        arrowMesh.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
        go.AddComponent<MeshFilter>().sharedMesh=arrowMesh;go.AddComponent<MeshRenderer>().sharedMaterial=arrowMaterial;
        return go.transform;
    }
    /// <summary>Crash damage: the bonnet springs open and no longer sits in its gap.</summary>
    public void Sag(float severity,float side)
    {
        if(hood){hood.localRotation=Quaternion.Euler(-26*Mathf.Clamp01(severity*1.4f-.35f),0,side*4*severity);hood.localPosition=hoodRest+new Vector3(side*.02f,.012f,-.025f)*severity;}
    }
    void OnDestroy(){if(arrowMesh)Destroy(arrowMesh);}
}
