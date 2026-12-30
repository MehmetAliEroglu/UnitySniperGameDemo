using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Debrief;

// This stage builds renderers from mesh references. Never instantiate an actor, a weapon or a Bullet.
public sealed class ReplayStage : MonoBehaviour
{
    const int Layer=30;
    public static readonly string[] Views={"FOLLOW","SIDE","ORBIT","FREE"};
    public readonly Playback transport=new Playback();
    public int mode;
    public Flight flight;
    public RenderTexture texture;
    Camera lens;
    Transform tracer;
    LineRenderer streak;
    GameObject actors;
    readonly List<Transform> roots=new();
    readonly List<GameObject> scenery=new();
    MeshRenderer[] sources;
    Vector3 free;
    float yaw,pitch;
    int used;
    readonly Vector3 shift=Vector3.up*5000;

    GameObject Node(string caption,Transform parent)
    {
        var go=new GameObject(caption){layer=Layer};
        go.transform.SetParent(parent,false);return go;
    }

    public void Open(Flight shot)
    {
        if(!lens)
        {
            sources=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            lens=Node("Replay only",transform).AddComponent<Camera>();
            texture=new RenderTexture(1440,720,24);
            lens.targetTexture=texture;
            lens.nearClipPlane=.025f;lens.farClipPlane=1800;
            lens.cullingMask=1<<Layer;lens.fieldOfView=48;
            lens.clearFlags=CameraClearFlags.Skybox;
            var light=WorldKit.Mat(FieldUI.Gold,.8f,.5f,new Color(1,.54f,.12f)*3);
            var body=Node("Round",transform);
            body.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            body.AddComponent<MeshRenderer>();
            tracer=body.transform;tracer.SetParent(transform,false);body.layer=Layer;
            tracer.localScale=new Vector3(.045f,.045f,.16f);
            body.GetComponent<MeshRenderer>().sharedMaterial=light;
            streak=Node("Trace",transform).AddComponent<LineRenderer>();
            streak.sharedMaterial=light;streak.positionCount=2;
            streak.startWidth=.003f;streak.endWidth=.026f;
        }
        if(actors){actors.SetActive(false);Destroy(actors);}
        roots.Clear();actors=Node("Recorded contacts",transform);
        flight=shot;transport.length=shot.Duration;transport.time=0;transport.playing=true;
        foreach(var actor in shot.actors)
        {
            Transform root=Node("Actor",actors.transform).transform;roots.Add(root);
            foreach(var part in actor.parts)
            {
                if(!part.mesh)continue;
                var piece=Node("Pose",root);
                Set(piece.transform,part.local,part.scale);
                Renderer render;
                if(part.bones!=null && part.bones.Length>0)
                {
                    var bones=new Transform[part.bones.Length];
                    for(int i=0;i<bones.Length;i++)
                    {
                        bones[i]=Node("Bone",root).transform;Set(bones[i],part.bones[i],part.boneScale[i]);
                    }
                    var skin=piece.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=part.mesh;skin.bones=bones;
                    skin.rootBone=root;skin.updateWhenOffscreen=true;
                    skin.localBounds=new Bounds(Vector3.up,Vector3.one*6);
                    render=skin;
                }
                else {piece.AddComponent<MeshFilter>().sharedMesh=part.mesh;render=piece.AddComponent<MeshRenderer>();}
                render.sharedMaterials=part.materials;render.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        RebuildScenery();
        mode=0;Place();
    }
    static void Set(Transform t, Sample pose,Vector3 scale)
    {
        t.localPosition=pose.position;t.localRotation=pose.rotation;t.localScale=scale;
    }

    // Only the static corridor visible at debrief is copied. Reuse nodes for successive shots.
    void RebuildScenery()
    {
        used=0;
        var v=flight.path.Last.position-flight.Origin;
        float denom=Mathf.Max(.01f,v.sqrMagnitude);
        foreach(var src in sources)
        {
            if(!src||!src.enabled||src.gameObject.layer>=30||!src.gameObject.activeInHierarchy)continue;
            var b=src.bounds;
            var near=flight.Origin+v*Mathf.Clamp01(Vector3.Dot(b.center-flight.Origin,v)/denom);
            if(b.SqrDistance(near)>110*110||src.GetComponentInParent<EnemyHealth>()||
                src.GetComponentInParent<ConvoyVehicle>()||src.GetComponentInParent<FixedControllerPro>()||
                src.GetComponentInParent<Bullet>()||src.GetComponentInParent<SteelTarget>())continue;
            if(!src.TryGetComponent(out MeshFilter mf)||!mf.sharedMesh)continue;
            if(used==scenery.Count)
            {
                var fresh=Node("Backdrop",transform);fresh.AddComponent<MeshFilter>();
                fresh.AddComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                scenery.Add(fresh);
            }
            var go=scenery[used++];go.SetActive(true);
            go.transform.SetPositionAndRotation(src.transform.position+shift,src.transform.rotation);
            go.transform.localScale=src.transform.lossyScale;
            go.GetComponent<MeshFilter>().sharedMesh=mf.sharedMesh;
            go.GetComponent<MeshRenderer>().sharedMaterials=src.sharedMaterials;
            if(used>=1800)break;
        }
        for(int i=used;i<scenery.Count;i++)scenery[i].SetActive(false);
    }
    public void View(int i)
    {
        mode=i;free=lens.transform.position;yaw=lens.transform.eulerAngles.y;
        pitch=Mathf.DeltaAngle(0,lens.transform.eulerAngles.x);
    }
    public void Step(float dt,bool hover)
    {
        transport.Tick(dt);
        if(mode==3)
        {
            if(hover && Input.GetMouseButton(1))
            {
                yaw+=Input.GetAxisRaw("Mouse X")*2;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-85,85);
            }
            var dir=new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                (Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0),
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            free+=lens.transform.rotation*dir*dt*(Input.GetKey(KeyCode.LeftShift)?110:14);
        }
        Place();
    }
    void Place()
    {
        float t=transport.time;
        var p=flight.path.At(t);
        var at=p.position+shift;
        tracer.SetPositionAndRotation(at,p.rotation);
        streak.SetPosition(0,flight.path.At(Mathf.Max(0,t-.009f)).position+shift);streak.SetPosition(1,at);
        for(int i=0;i<roots.Count;i++)
        {
            var a=flight.actors[i].path.At(t);
            roots[i].SetPositionAndRotation(a.position+shift,a.rotation);
        }
        Vector3 dir=p.rotation*Vector3.forward,right=p.rotation*Vector3.right;
        float phase=t/Mathf.Max(.001f,flight.Duration);
        Vector3 offset=-dir*.86f+right*.18f+Vector3.up*.12f;
        if(mode==1)offset=right*3+Vector3.up*.48f;
        if(mode==2)offset=Quaternion.AngleAxis(phase*300,Vector3.up)*(-dir*3)+Vector3.up*1.2f;
        if(mode==3)lens.transform.SetPositionAndRotation(free,Quaternion.Euler(pitch,yaw,0));
        else lens.transform.SetPositionAndRotation(at+offset,Quaternion.LookRotation(-offset+dir*(mode==0?.5f:0)));
    }
    void OnDestroy()
    {
        if(lens)lens.targetTexture=null;
        if(texture){texture.Release();Destroy(texture);}
    }
}
