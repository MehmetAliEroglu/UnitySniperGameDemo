using UnityEngine;
using Operations;
using System.Collections.Generic;
using UnityEngine.Rendering;

public sealed partial class LivingRegion
{
    sealed class Home
    {
        public Vector3 p;
        public string room;
        public GameObject contents;
        public Transform door,sign;
        public bool open;
        public Light lamp,inside;
        public LivingFixture fuse;
    }
    readonly List<Home> homes=new();
    readonly List<Item> garden=new();
    readonly Dictionary<string,Stack<GameObject>> rooms=new();
    readonly List<Vector3> streams=new();
    Vector3 fall;
    static Vector3 Position(Piece p)=>new Vector3(p.x,p.y,p.z);
    GameObject Node(string id,Vector3 p)
    {
        var g=new GameObject(id);
        g.transform.SetParent(transform,false);g.transform.position=p;
        return g;
    }
    GameObject Prop(string id,Vector3 p,bool visible=true,bool solid=false)
    {
        var root=Node(id,p);
        var b=models[id].lod[solid&&!visible?2:0];
        var obj=Node(id+" mesh",p);
        obj.transform.SetParent(root.transform,false);
        obj.transform.localPosition=b.basis.GetColumn(3);
        obj.transform.localRotation=b.basis.rotation;
        obj.transform.localScale=b.basis.lossyScale;
        if(visible)
        {
            obj.AddComponent<MeshFilter>().sharedMesh=b.mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=b.material;
        }
        if(solid)obj.AddComponent<MeshCollider>().sharedMesh=models[id].lod[2].mesh;
        return root;
    }
    static void Box(GameObject g,Vector3 c,Vector3 size)
    {
        var b=g.AddComponent<BoxCollider>();b.center=c;b.size=size;
    }
    Light Bulb(Transform parent,Vector3 local,float radius)
    {
        var lamp=Node("Amber",Vector3.zero);
        lamp.transform.SetParent(parent,false);lamp.transform.localPosition=local;
        var l=lamp.AddComponent<Light>();l.color=new Color(1,.58f,.26f);l.range=radius;
        l.intensity=3;l.shadows=LightShadows.None;l.enabled=false;
        return l;
    }
    void Settle()
    {
        var poles=new Dictionary<int,Vector3>();
        foreach(var b in w.buildings)
        {
            Vector3 p=P(b.cell);
            string id=w.House(b);
            buildings.Add(new Item(models[id],new Piece(id,p.x,p.y,p.z)));
            Prop(id,p,false,true);
            if(w.Room(b)=="")continue;
            if(id=="Depot"||id=="Mill"||id=="Power"||id=="Hangar")
                ModelLibrary.Spawn("Industrial/detail-tank",p+new Vector3(2.4f,0,5.56f),0,2.41f,ModelLibrary.Fit.Largest,transform);
            if(id=="Barn"||id=="Farm")
                ModelLibrary.Spawn("Survival/workbench",p+new Vector3(-2.71f,0,4.71f),180,1.78f,ModelLibrary.Fit.Largest,transform);
            var home=new Home{p=p,room=w.Room(b)};homes.Add(home);
            if(b.kind!=11)
            {
                var door=Prop("Door",p+new Vector3(-.94f,0,-3.51f));
                Box(door,new Vector3(.94f,1.31f,0),new Vector3(1.88f,2.38f,.14f));
                home.door=door.transform;
            }
            foreach(int sign in new[]{-1,1})
            {
                var glass=Prop("Pane",p+new Vector3(sign*2.42f,1.69f,-3.48f));
                Box(glass,Vector3.zero,new Vector3(1.45f,1.5f,.034f));
                glass.AddComponent<LivingFixture>().type=LivingFixture.Kind.Glass;
            }
            home.inside=Bulb(transform,p+new Vector3(1.15f,2.52f,.1f),5.8f);
            foreach(var piece in w.Yard(b))
            {
                var point=Position(piece);
                switch(piece.key)
                {
                    case "Lamp":
                        var lamp=Prop(piece.key,point);lamp.transform.rotation=Quaternion.Euler(0,180,0);
                        Box(lamp,new Vector3(0,2.2f,0),new Vector3(.19f,4.4f,.19f));
                        Box(lamp,new Vector3(0,4.6f,.72f),new Vector3(.73f,.45f,.72f));
                        home.fuse=lamp.AddComponent<LivingFixture>();home.fuse.type=LivingFixture.Kind.Lamp;
                        home.lamp=Bulb(lamp.transform,new Vector3(0,4.23f,.72f),10);
                        break;
                    case "Barrel": case "Bin":
                        var loose=Prop(piece.key,point);
                        Box(loose,Vector3.up*.5f,new Vector3(.7f,1,.7f));
                        loose.AddComponent<LivingFixture>().type=LivingFixture.Kind.Loose;
                        break;
                    case "Sign": home.sign=Prop("Sign",point).transform;break;
                    default:
                        if(piece.key.StartsWith("Grass")||piece.key.StartsWith("Flower"))
                            garden.Add(new Item(models[piece.key],piece));
                        else buildings.Add(new Item(models[piece.key],piece));
                        if(piece.key=="Pole")
                        {
                            Vector3 high=point+Vector3.up*6;
                            if(poles.TryGetValue(b.town,out var other))Cable(other,high);
                            poles[b.town]=high;
                        }
                        if(piece.key=="Wreck")Box(Node("Wreck hit",point),Vector3.up*.78f,new Vector3(1.75f,1.56f,3.93f));
                        break;
                }
            }
        }
        for(int x=1;x<w.n;x++)
        {
            int i=w.Cell(x,w.spine[x]);if(!w.water[i])continue;
            var go=Prop("Bridge",P(i));
            go.transform.localScale=new Vector3(w.step/10.44f,1,1);
            foreach(float s in new[]{-1f,1f})Box(go,new Vector3(0,.5f,s*3.48f),new Vector3(10.44f,1,.35f));
        }
        foreach(var t in w.towns)
        {
            if(t.kind!=3 && t.kind!=6)continue;
            int i=t.cell+2-2*w.stride;
            if(w.Dry(i)&&w.road[i]==0){var p=P(i);buildings.Add(new Item(models["Tower"],new Piece("Tower",p.x,p.y,p.z)));}
        }
    }
    void Cable(Vector3 a,Vector3 b)
    {
        var line=Node("Distribution",a).AddComponent<LineRenderer>();
        line.sharedMaterial=WorldKit.Mat(new Color(.055f,.048f,.04f));
        line.startWidth=line.endWidth=.035f;line.positionCount=17;
        line.shadowCastingMode=ShadowCastingMode.Off;
        for(int i=0;i<=16;i++)
        {
            float u=i/16f;
            line.SetPosition(i,Vector3.Lerp(a,b,u)-Vector3.up*(4.6f*u*(1-u)));
        }
    }
    void Local(Vector3 p)
    {
        bool indoors=false;
        foreach(var h in homes)
        {
            Vector3 d=p-h.p;
            float r=d.sqrMagnitude;
            if(r<144 && Mathf.Abs(d.x)<3.88f && Mathf.Abs(d.z)<3.4f && d.y<3.6f)indoors=true;
            if(r<42*42 && !h.contents)
            {
                if(!rooms.TryGetValue(h.room,out var stack))rooms[h.room]=stack=new Stack<GameObject>();
                if(stack.Count>0)
                {
                    h.contents=stack.Pop();h.contents.transform.position=h.p;h.contents.SetActive(true);
                }
                else
                {
                    h.contents=Prop(h.room,h.p,true,true);
                    foreach(int sign in new[]{-1,1})
                    {
                        var curtain=Prop("Curtain",h.p+new Vector3(sign*2.4f-.54f,1.71f,-3.23f));
                        curtain.transform.SetParent(h.contents.transform,true);
                    }
                }
            }
            if(r>55*55&&h.contents){h.contents.SetActive(false);rooms[h.room].Push(h.contents);h.contents=null;}
            bool lit=climate && climate.dark && r<10000;
            h.lamp.enabled=lit&&!h.fuse.broken;h.inside.enabled=lit;
        }
        if(climate)climate.indoors=indoors;
    }
    void Doors(Vector3 p)
    {
        foreach(var h in homes)
        {
            if((h.p-p).sqrMagnitude>900)continue;
            if(h.sign)h.sign.localRotation=Quaternion.Euler(0,Mathf.Sin(Time.time*1.9f)*Mathf.Min(11,2+Wind.Speed),0);
            if(!h.door)continue;
            if((h.door.position+Vector3.right*.94f-p).sqrMagnitude<7.84f && Input.GetKeyDown(KeyCode.K))h.open=!h.open;
            h.door.localRotation=Quaternion.RotateTowards(h.door.localRotation,Quaternion.Euler(0,h.open?-98:0,0),Time.deltaTime*148);
        }
    }
    void Water()
    {
        if(w.cfg.v[7]==0)return;
        var v=new List<Vector3>();var tris=new List<int>();var foam=new List<Color>();
        void Patch(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float speed)
        {
            int k=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            for(int j=0;j<4;j++)foam.Add(new Color(speed,0,0,1));
            tris.Add(k);tris.Add(k+1);tris.Add(k+2);tris.Add(k+2);tris.Add(k+1);tris.Add(k+3);
        }
        Vector3 Sea(int i){var p=P(i);p.y=w.Sea(w.Z(i))*.01f;return p;}
        int spring=-1;
        for(int z=0;z<w.n;z++)for(int x=0;x<w.n;x++)
        {
            int i=w.Cell(x,z);
            if(!w.water[i]&&!w.water[i+1]&&!w.water[i+w.stride]&&!w.water[i+w.stride+1])continue;
            Patch(Sea(i),Sea(i+w.stride),Sea(i+1),Sea(i+w.stride+1),0);
            if(!w.water[i]||w.road[i]!=0)continue;
            if(x%2==0 && z%3==0)streams.Add(Sea(i));
            if(spring!=-1||x<7||z<4||z>=w.n-3||w.water[i-1])continue;
            bool clear=true;
            for(int j=1;j<=6;j++)
                if(!w.Dry(i-j)||w.road[i-j]>0||w.height[i-j]<w.height[i-j+1])clear=false;
            if(clear&&w.height[i-6]>w.Sea(z)+640)spring=i;
        }
        if(spring!=-1)
        {
            fall=Sea(spring);
            for(int k=0;k<6;k++)
            {
                int j=spring-k;
                Vector3 a=P(j),b=P(j-1);
                // Sample the actual terrain triangles on both sides of the channel.
                Vector3 Bank(float t,float sign)
                {
                    var p=Vector3.Lerp(a,b,t)+Vector3.forward*sign*(1.23f-.12f*(k+t));
                    p.y=Mathf.Max(fall.y,w.Surface(p.x,p.z))+.085f;return p;
                }
                for(int h=0;h<10;h++)Patch(Bank(h*.1f,-1),Bank(h*.1f,1),Bank((h+1)*.1f,-1),Bank((h+1)*.1f,1),Mathf.Clamp01((b.y-a.y)*.36f));
            }
        }
        if(v.Count==0)return;
        var m=new Mesh{name="Watershed",indexFormat=IndexFormat.UInt32};ownMeshes.Add(m);
        m.SetVertices(v);m.SetColors(foam);m.SetTriangles(tris,0);m.RecalculateBounds();
        var surface=Node("River",Vector3.zero);surface.AddComponent<MeshFilter>().sharedMesh=m;
        waterMat=NewMat("Current");waterMat.SetFloat("_Tier",tier);
        var renderer=surface.AddComponent<MeshRenderer>();renderer.sharedMaterial=waterMat;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
}
