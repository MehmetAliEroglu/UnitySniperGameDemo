using System;
using System.Collections.Generic;
using Operations;

namespace Roaming
{
    public enum Bay { Street, Start, House, Garage, Fuel, Factory, Farm, Depot }

    public struct Parking : IEquatable<Parking>
    {
        public int cell,model,heading;
        public float x,z;
        public Bay bay;
        public bool Equals(Parking o)=>cell==o.cell&&model==o.model&&heading==o.heading&&x==o.x&&z==o.z&&bay==o.bay;
        public override bool Equals(object o)=>o is Parking p&&Equals(p);
        public override int GetHashCode()=>cell*397^model;

        static readonly int[] dx={1,0,-1,0},dz={0,1,0,-1};
        // Which vehicles make sense at each kind of place.
        static readonly int[][] choice={
            new[]{0,1,2,3,4},   // street
            new[]{0},           // mission start: always the Ranger
            new[]{1,0,4,1,2},   // house front
            new[]{4,3,1,0},     // garage / market
            new[]{0,1,2,4},     // filling station
            new[]{2,0,2,1},     // factory yard
            new[]{2,3,2,0},     // farm
            new[]{0,2,1,2}};    // depot, base, station

        static Bay BayFor(Land w,Plot b)
        {
            string house=w.House(b);
            if(house=="Pump")return Bay.Fuel;
            if(house=="Market")return Bay.Garage;
            switch(b.kind)
            {
                case 0:case 1:return Bay.House;
                case 2:return Bay.Farm;
                case 3:return Bay.Factory;
                case 4:case 6:return Bay.Depot;
                default:return Bay.Street;   // chapels, caves, ruins, tunnels, rail and the archive have no bay
            }
        }

        public static int Budget(Land w)=>new[]{9,14,20,28}[w.cfg.v[0]];

        public static List<Parking> Plan(Land w)
        {
            var result=new List<Parking>();
            if(w.cfg.version<2)return result;
            var blocked=new HashSet<int>{w.spawn,w.goal,w.exit,w.cache,w.document,w.document-w.stride};
            foreach(var g in w.guards)blocked.Add(g.cell);
            // A convoy owns the main road; nothing may be parked in its lane.
            if(w.job==Job.Convoy)
                for(int x=0;x<=w.n;x++)
                    for(int s=-1;s<=1;s++)
                    {
                        int z=w.spine[x]+s;
                        if(z>=0&&z<=w.n)blocked.Add(w.Cell(x,z));
                    }
            var rng=new Stream64(w.cfg.seed^0x9c891faf67345201UL,StreamId.DetailsSeed,77231);
            var used=new int[Spec.All.Length];

            bool Flat(float x,float z,int side,float limit)
            {
                float y=w.Surface(x,z);
                for(int c=-1;c<=1;c+=2)for(int d=-1;d<=1;d+=2)
                    if(Math.Abs(w.Surface(x+dx[side]*c*2.5f+dz[side]*d,z+dz[side]*c*2.5f+dx[side]*d)-y)>limit)return false;
                return true;
            }
            bool Free(float x,float z)
            {
                foreach(var p in result)if((p.x-x)*(p.x-x)+(p.z-z)*(p.z-z)<42)return false;
                foreach(int c in new[]{w.spawn,w.goal,w.exit,w.cache,w.document})
                {
                    float a=(w.X(c)-w.n/2)*w.step-x,b=(w.Z(c)-w.n/2)*w.step-z;
                    if(a*a+b*b<16)return false;
                }
                return true;
            }
            int Near(float x,float z)=>w.Cell(Math.Max(0,Math.Min(w.n,(int)Math.Round(x/w.step)+w.n/2)),Math.Max(0,Math.Min(w.n,(int)Math.Round(z/w.step)+w.n/2)));
            bool Hits(float x,float z)
            {
                // Clearance to every building shell (6.8 m square) and its yard furniture.
                foreach(var b in w.buildings)
                    if(Math.Abs((w.X(b.cell)-w.n/2)*w.step-x)<6.2f&&Math.Abs((w.Z(b.cell)-w.n/2)*w.step-z)<6.2f)return true;
                return false;
            }
            int Model(Bay bay)
            {
                var c=choice[(int)bay];int best=c[rng.Pick(c.Length)];
                // Before repeating a model, prefer a suitable one that is not on the map yet.
                if(used[best]>0)foreach(int m in c)if(used[m]<used[best])best=m;
                return best;
            }
            bool Add(int cell,float x,float z,int side,Bay bay,float limit)
            {
                if(blocked.Contains(cell)||!Flat(x,z,side,limit)||!Free(x,z)||Hits(x,z))return false;
                int m=Model(bay);used[m]++;
                result.Add(new Parking{cell=cell,x=x,z=z,heading=90-90*side,model=m,bay=bay});
                blocked.Add(cell);return true;
            }

            // 1. Mission start: a Ranger on the road (or the clear verge) closest to the insertion point.
            for(int pass=0;pass<2&&result.Count==0;pass++)
            for(int ring=1;ring<=7&&result.Count==0;ring++)
                for(int e=0;e<ring*8&&result.Count==0;e++)
                {
                    int s=e/(ring*2),t=e%(ring*2)-ring;
                    int cx=w.X(w.spawn)+(s==0?t:s==1?ring:s==2?-t:-ring),cz=w.Z(w.spawn)+(s==0?-ring:s==1?t:s==2?ring:-t);
                    if(cx<2||cz<2||cx>=w.n-1||cz>=w.n-1)continue;
                    int i=w.Cell(cx,cz);
                    if(!w.Clear(i))continue;
                    if(pass==0?w.road[i]==0||w.road[i]==3:w.road[i]!=0)continue;
                    bool grown=false;
                    if(w.road[i]==0)foreach(var _ in w.Growth(i,false)){grown=true;break;}
                    if(grown)continue;
                    int side=w.road[i]!=0&&w.road[i+1]!=0&&w.road[i-1]!=0?0:w.road[i]!=0&&w.road[i+w.stride]!=0?1:rng.Pick(4);
                    float shoulder=w.road[i]!=0?1.7f:0;
                    Add(i,(cx-w.n/2)*w.step+dz[side]*shoulder,(cz-w.n/2)*w.step-dx[side]*shoulder,side,Bay.Start,.62f);
                }

            // 2. One street bay per settlement, then a second round while the budget lasts.
            int budget=Budget(w);
            void Streets(int limit)
            {
                foreach(var town in w.towns)
                {
                    if(result.Count>=limit)return;
                    int start=rng.Pick(4);
                    for(int j=0;j<24;j++)
                    {
                        int side=(j+start)%4,k=1+(j/4)%2;
                        float shoulder=j<8?1.9f:j<16?-1.9f:0;
                        int i=town.cell+k*(dx[side]+dz[side]*w.stride);
                        if(blocked.Contains(i)||!w.Clear(i)||w.road[i]!=2)continue;
                        if(Add(i,(w.X(i)-w.n/2)*w.step+dz[side]*shoulder,(w.Z(i)-w.n/2)*w.step-dx[side]*shoulder,side,
                            result.Count==0?Bay.Start:Bay.Street,j>=16?.83f:.42f))break;
                    }
                }
            }
            Streets(Math.Max(5,budget/2));

            // 3. Building bays: beside the front door, the side yard or across the forecourt.
            var plots=new List<Plot>(w.buildings);
            for(int i=plots.Count-1;i>0;i--){int j=rng.Pick(i+1);var t=plots[i];plots[i]=plots[j];plots[j]=t;}
            for(int wave=0;wave<2;wave++)
            foreach(var b in plots)
            {
                if(result.Count>=budget)break;
                var bay=BayFor(w,b);
                if(bay==Bay.Street)continue;
                bool special=bay==Bay.Fuel||bay==Bay.Factory||bay==Bay.Garage||bay==Bay.Farm;
                if(wave==0&&!special)continue;          // rare places first, then ordinary houses
                float bx=(w.X(b.cell)-w.n/2)*w.step,bz=(w.Z(b.cell)-w.n/2)*w.step;
                for(int j=0;j<3;j++)
                {
                    float x=j==0?bx:bx+(j==1?7.4f:-8.1f),z=j==0?bz-7.5f:bz;
                    int side=j==0?(rng.Pick(2)==0?0:2):1,i=Near(x,z);
                    if(i<=w.stride||!w.Inside(i)||w.water[i]||w.lot[i]&&i!=b.cell||w.road[i]==3||w.Slope(i)>w.step*80)continue;
                    if(i!=b.cell&&blocked.Contains(i))continue;
                    if(Add(i,x,z,side,bay,.34f))break;
                }
            }
            Streets(budget);
            return result;
        }
    }
}
