using UnityEngine;
using Operations;
using System.Collections.Generic;

public sealed partial class LivingRegion
{
    sealed class Animal
    {
        public Entry model;
        public Vector3 home,position;
        public string kind;
        public float phase,next,walked;
        public Quaternion rotation;
    }
    readonly List<Animal> animals=new();
    Vector3 previous,shot;
    float panicUntil;
    int stepIndex;
    Mesh print;
    Material track;
    readonly Queue<Matrix4x4> prints=new();
    void Startle(Vector3 at){shot=at;panicUntil=Time.time+3.7f;}
    void CreateFauna()
    {
        var r=w.Stream(StreamId.FaunaSeed);
        void Add(string species,Vector3 origin)
        {
            animals.Add(new Animal{model=models[species],home=origin,position=origin,kind=species,phase=r.Pick(600)*.01f,rotation=Quaternion.identity});
        }
        bool dry=w.cfg.Biome==3 || w.cfg.Biome==4;
        for(int j=0;j<w.length/25;j++)
        {
            int i=r.Pick(w.length);
            if(!w.Clear(i)||w.road[i]>0||w.Slope(i)>w.step*41)continue;
            if(j%7==0)Add(dry||j%2==1?"Hare":"Deer",P(i));
            if(j%3==0)Add("Insect",P(i)+Vector3.up*.87f);
            foreach(var p in w.Growth(i,false))
            {
                if(!p.key.StartsWith("Tree"))continue;
                int id=int.Parse(p.key.Substring(4));
                Vector3 perch=Position(p)+Vector3.up*(6.8f+id%5*1.42f+(id>=10?1.2f:0))*p.size*.91f;
                if(j%4==0)Add("Crow",perch);
                else for(int a=0;a<3;a++)Add("Bird",perch+Vector3.right*(a-1)*.41f);
                break;
            }
            if(!dry && w.cfg.Biome!=2)
                foreach(var p in w.Growth(i,true))if(p.key.StartsWith("Flower")){Add("Moth",Position(p)+Vector3.up*.56f);break;}
        }
        for(int k=0;k<streams.Count;k+=4)Add("Fish",streams[k]-Vector3.up*.33f);
        previous=eye.position;
        print=new Mesh{name="Tread"};ownMeshes.Add(print);
        var vertices=new List<Vector3>();var indices=new List<int>();
        for(int j=0;j<7;j++)
        {
            float z=(j-3)*.046f,b=j==0||j==6?.042f:.061f;
            int i=vertices.Count;
            vertices.Add(new Vector3(-b,0,z));vertices.Add(new Vector3(b,0,z));vertices.Add(new Vector3(0,0,z+.035f));
            indices.Add(i);indices.Add(i+2);indices.Add(i+1);
        }
        print.SetVertices(vertices);print.SetTriangles(indices,0);
        track=WorldKit.Mat(new Color(.134f,.11f,.091f));
    }
    void Animate(Vector3 p)
    {
        if(!climate)return;
        float time=Time.time;
        if(!GameTime.Paused)Doors(p);
        foreach(var a in animals)
        {
            float dist=(p-a.home).sqrMagnitude;
            if(dist>225*225)continue;
            bool bird=a.kind=="Crow"||a.kind=="Bird", fish=a.kind=="Fish";
            bool bug=a.kind=="Insect"||a.kind=="Moth";
            if(bug && (dist>33*33 || a.kind=="Moth"&&climate.dark))continue;
            if(time>=a.next && !GameTime.Paused)
            {
                a.next=time+(dist>95*95?.24f:.038f);
                float t=time+a.phase;
                bool startled=(time<panicUntil&&(a.home-shot).sqrMagnitude<90*90)||dist<12*12;
                float speed=bird?.56f:bug?2.13f:fish?.94f:.38f;
                float radius=bird?17:bug?.62f:fish?1.8f:2.45f;
                Vector3 dest=a.home+new Vector3(Mathf.Sin(t*speed),0,Mathf.Cos(t*speed))*radius;
                if(bird)
                {
                    float fly=startled?1:climate.dark?0:Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sin(.21f*t)*2+.5f));
                    dest.y+=6+Mathf.Sin(t);dest=Vector3.Lerp(a.home,dest,fly);
                }
                else if(bug)dest.y+=.27f*Mathf.Sin(t*4);
                else if(!fish)
                {
                    if(startled)dest+=(a.home-p).normalized*2;
                    if(Mathf.Abs(w.Surface(dest.x,dest.z)-a.home.y)>1.33f)dest=a.home;
                    dest.y=w.Surface(dest.x,dest.z);
                }
                Vector3 delta=dest-a.position;
                if(delta.sqrMagnitude>.0004f)a.walked=time;
                if(delta.sqrMagnitude>.00001f)a.rotation=Quaternion.LookRotation(delta.normalized);
                a.position=Vector3.MoveTowards(a.position,dest,(a.next-time)*(bird?13:startled?4.3f:1.7f));
            }
            // The extra two per mille tell the shader that the legs are in motion (see _Kind 5).
            bool walking=a.walked>time-.35f;
            var model=bird&&!walking?models[a.kind+"Sit"]:a.model;
            float zoomed=dist/Mathf.Max(1,scopeZoom*scopeZoom);
            model.lod[zoomed<900?0:zoomed<3600?1:zoomed<11000?2:3].Add(Matrix4x4.TRS(a.position,a.rotation,Vector3.one*(walking&&!bird?1.002f:1)));
        }
        if((p-previous).sqrMagnitude>.59f && !GameTime.Paused)
        {
            previous=p;
            int i=w.Cell(Mathf.Clamp(Mathf.RoundToInt(p.x/w.step)+w.n/2,1,w.n-1),Mathf.Clamp(Mathf.RoundToInt(p.z/w.step)+w.n/2,1,w.n-1));
            if(w.water[i] && w.road[i]==0)Shader.SetGlobalVector("_LWRing",new Vector4(p.x,p.y,p.z,time));
            else if(!climate.indoors && (w.cfg.Biome==2||climate.snow>.24f||climate.wet>.38f&&w.moisture[i]>98))
            {
                Vector3 at=p+eye.right*((stepIndex++%2==0)?.122f:-.122f);
                at.y=w.Surface(at.x,at.z)+.022f;
                if(Physics.Raycast(at+Vector3.up*.46f,Vector3.down,out var hit,.68f) && hit.collider is MeshCollider)
                {
                    if(prints.Count>=44)prints.Dequeue();
                    prints.Enqueue(Matrix4x4.TRS(hit.point+hit.normal*.012f,Quaternion.FromToRotation(Vector3.up,hit.normal)*eye.rotation,Vector3.one));
                }
            }
        }
        foreach(var m in prints)Graphics.DrawMesh(print,m,track,0);
    }
}
