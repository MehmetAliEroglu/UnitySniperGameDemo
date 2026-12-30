using System;
using System.Collections.Generic;
using Operations;

namespace Roaming
{
    public enum Road { Asphalt, Dirt, Grass, Sand, Mud, Snow, Ice, Rock, Water }
    public sealed class Spec
    {
        public readonly string key,title;
        public readonly float max,mass,radius,motor,steer,travel,capacity;
        public readonly bool bike,compact;
        Spec(string model,string label,float speed,float kg,float radius,float torque,float angle,float travel,float litres)
        {
            key=model;title=label;max=speed;mass=kg;this.radius=radius;motor=torque;steer=angle;
            this.travel=travel;capacity=litres;bike=key=="Falcon";compact=bike||key=="Vortex";
        }
        public static readonly Spec[] All={
            new Spec("Ranger","RANGER 4×4",145,1890,.436f,478,36,.33f,74),
            new Spec("Titan","TITAN SUV",165,2360,.414f,562,32,.26f,89),
            new Spec("Nomad","NOMAD PICKUP",155,2140,.468f,544,34,.35f,81),
            new Spec("Vortex","VORTEX ATV",110,396,.327f,94,43,.27f,22),
            new Spec("Falcon","FALCON ENDURO",175,254,.345f,97,32,.249f,17)};
        // Gear reduction including final drive. Top gear reaches the limiter at the design speed.
        static readonly float[] ratios={.86f,.252f,.388f,.554f,.713f,.864f,1};
        public float Ratio(int gear)=>6100*radius*.37699112f/(max*(gear<0?.219f:ratios[gear]));
        public float Rev(float kph,int gear)=>Math.Abs(kph)*Ratio(gear)/(.37699112f*radius);
        public static readonly float[] Friction={1.19f,.88f,.78f,.66f,.54f,.57f,.245f,.86f,.59f};
        public static readonly float[] Drive={1,.91f,.84f,.71f,.64f,.76f,.45f,.78f,.62f};
        public static float Curve(float rpm)
        {
            float r=(rpm-3750)/4250;
            return Math.Max(.26f,1-r*r*.77f);
        }
        public static Road Ground(Land w,float x,float z,float wet,float snow)
        {
            if(w==null)return Road.Asphalt;
            int a=Math.Max(1,Math.Min(w.n-1,(int)Math.Round(x/w.step)+w.n/2));
            int b=Math.Max(1,Math.Min(w.n-1,(int)Math.Round(z/w.step)+w.n/2));
            int i=w.Cell(a,b);
            if(w.water[i] && w.road[i]==3)return Road.Asphalt;
            if(w.cfg.v[7]>0 && w.Surface(x,z)<w.Sea(b)*.01f)return Road.Water;
            if(snow>.42f||w.cfg.Biome==2)return wet>.47f||w.moisture[i]>173?Road.Ice:Road.Snow;
            if(w.road[i]>=2 && Math.Min(Math.Abs(x/w.step+w.n/2-a),Math.Abs(z/w.step+w.n/2-b))<.29)return Road.Asphalt;
            if(w.Slope(i)>w.step*71)return Road.Rock;
            if(w.cfg.Biome==3||w.cfg.Biome==4)return Road.Sand;
            if(wet>.49f||w.moisture[i]>177)return Road.Mud;
            if(w.road[i]!=0||w.cover[i]<96)return Road.Dirt;
            return Road.Grass;
        }
    }

    public struct Parking
    {
        public int cell,model,heading;
        public float x,z;
        public static List<Parking> Plan(Land w)
        {
            var result=new List<Parking>();
            if(w.cfg.version<2)return result;
            var blocked=new HashSet<int>{w.spawn,w.goal,w.exit,w.cache,w.document,w.document-w.stride};
            foreach(var g in w.guards)blocked.Add(g.cell);
            var rng=new Stream64(w.cfg.seed^0x9c891faf67345201UL,StreamId.DetailsSeed,77231);
            int[] dx={1,0,-1,0},dz={0,1,0,-1};
            int first=1+rng.Pick(4);
            for(int pass=0;pass<2;pass++)
            foreach(var town in w.towns)
            {
                int start=rng.Pick(4);
                for(int j=0;j<24;j++)
                {
                    int side=(j+start)%4,k=1+(j/4)%2;
                    float shoulder=j<8?1.66f:j<16?-1.66f:0;
                    int i=town.cell+k*(dx[side]+dz[side]*w.stride);
                    if(blocked.Contains(i)||!w.Clear(i)||w.road[i]!=2)continue;
                    float x=(w.X(i)-w.n/2)*w.step+dz[side]*shoulder;
                    float z=(w.Z(i)-w.n/2)*w.step-dx[side]*shoulder;
                    float y=w.Surface(x,z);bool valid=true;
                    for(int c=-1;c<=1;c+=2)for(int d=-1;d<=1;d+=2)
                        if(Math.Abs(w.Surface(x+dx[side]*c*2.5f+dz[side]*d,z+dz[side]*c*2.5f+dx[side]*d)-y)>(j>=16?.83f:.36f))valid=false;
                    if(!valid)continue;
                    int index=result.Count;
                    result.Add(new Parking{cell=i,x=x,z=z,heading=90-90*side,model=index==0?0:index<5?1+(first+index-2)%4:rng.Pick(5)});
                    blocked.Add(i);break;
                }
                if(result.Count>=Math.Max(5,w.towns.Count))return result;
            }
            return result;
        }
    }
}
