using System;
using System.Collections.Generic;

namespace Operations
{
    public sealed partial class Land
    {
        bool Settle()
        {
            var rng = Stream(StreamId.BuildingSeed, attempts);
            var biome = Stream(StreamId.BiomeSeed);
            int count = 4 + n/32 + cfg.v[5]/2;
            int[] signature = {0,9,7,6,8,3,5,2,1};
            for (int t=0; t<count; t++)
            {
                int at = -1;
                for (int k=0; k<160; k++)
                {
                    int x = 7 + rng.Pick(n/2-14);
                    if ((t&1)>0) x = n-x;
                    int z = 7 + rng.Pick(n-14);
                    if (t==0 && z>crossing-6) continue;
                    bool nearRoad=false;
                    for (int u=x-4;u<=x+4;u++) if(Math.Abs(z-spine[u])<=6) nearRoad=true;
                    if(nearRoad) continue;
                    bool clear = true;
                    foreach (var town in towns)
                        if (Math.Abs(x-X(town.cell)) < 11 && Math.Abs(z-Z(town.cell)) < 11) clear = false;
                    if (!clear) continue;
                    for (int a=-5; a<=5; a++)
                        for (int b=-5;b<=5;b++) if (water[Cell(x+a,z+b)]) clear = false;
                    if (!clear) continue;
                    at = Cell(x,z);
                    if (k>0) repairs++;
                    break;
                }
                if (at < 0) { if (t < 4) return false; break; }
                int kind = t==1 ? signature[cfg.Biome] : biome.Pick(11);
                towns.Add(new Plot(at,kind,t));
                for (int a=-5;a<=5;a++)
                    for (int b=-5;b<=5;b++)
                    {
                        int i = at+a+b*stride;
                        double f = Math.Max(0, Math.Max(Math.Abs(a),Math.Abs(b))-3)*.5;
                        height[i] = (int)Blend(height[at],height[i],f);
                        if ((a==0 || b==0) && f==0) road[i]=2;
                    }
                int houses = Math.Min(4,1+cfg.v[5]/4+rng.Pick(2));
                for (int h=0; h<houses; h++)
                {
                    int p = at+((h&1)==0 ? 2:-2)+((h&2)==0 ? 2:-2)*stride;
                    int type = t==1 && h==0 ? 11 : h==0 ? kind : rng.Pick(3);
                    lot[p] = true;
                    buildings.Add(new Plot(p,type,t));
                    if (type==11) document = p;
                }
            }
            spawn = towns[0].cell;
            exit = towns[towns.Count-1].cell;
            return true;
        }

        // Dijkstra from the main road; integer costs and stable index tie-breaking.
        struct Node : IComparable<Node>
        {
            public int cost, cell;
            public int CompareTo(Node b) => cost==b.cost ? cell.CompareTo(b.cell) : cost.CompareTo(b.cost);
        }
        bool Roads()
        {
            int[] prev = new int[length], dist = new int[length];
            var q = new SortedSet<Node>();
            for (int x=1;x<n;x++)
            {
                int i = Cell(x,spine[x]);
                if (cfg.Biome==6 && x<n/4 && water[i]) continue;
                road[i] = 3;
                int deck=Sea(spine[x])+100;
                int join=Cell(x,spine[x-1]);
                road[join]=3;
                for(int z=-1;z<=1;z++) if (!water[i+z*stride]) height[i+z*stride]=deck;
                height[i]=height[join]=deck;
                if (water[i]) continue;
                q.Add(new Node { cost=1, cell=i });
                dist[i]=1;
            }
            var rng = Stream(StreamId.RoadSeed);
            int budget = length;
            while (q.Count>0 && budget-->0)
            {
                Node node = q.Min;
                q.Remove(node);
                int i = node.cell;
                foreach (var offset in delta)
                {
                    int j = i+offset;
                    if (!Dry(j)) continue;
                    int cost = node.cost + (road[j]>0 ? 18 : 80) + Math.Abs(height[j]-height[i]) + (int)(Stream64.Mix((ulong)j^cfg.seed)%24);
                    if (dist[j]!=0 && cost>=dist[j]) continue;
                    if (dist[j]!=0) q.Remove(new Node { cell=j, cost=dist[j] });
                    dist[j]=cost; prev[j]=i;
                    q.Add(new Node { cell=j, cost=cost });
                }
            }
            for (int t=0;t<towns.Count+cfg.v[6]*2;t++)
            {
                int i = t<towns.Count ? towns[t].cell : rng.Pick(length);
                if (dist[i]==0) { if (t<towns.Count) return false; continue; }
                int width = t<towns.Count ? 2 : 1;
                while (i!=0 && road[i]!=3)
                {
                    road[i] = (byte)Math.Max(width,(int)road[i]);
                    i=prev[i];
                }
            }
            // Relax slopes on the connected graph and its shoulders, then restore level foundations.
            int rise=(int)(step*24);
            for (int pass=0;pass<2;pass++)
                for (int k=stride+1;k<length-stride-1;k++)
                {
                    int i = pass==0 ? k : length-1-k;
                    if (!Inside(i)||water[i]) continue;
                    foreach(int d in delta) if (!water[i+d])
                        height[i]=Math.Min(height[i],height[i+d]+rise);
                }
            foreach (var p in buildings)
            {
                int i=p.cell;
                int y=height[i];
                for (int a=-1;a<=1;a++) for(int b=-1;b<=1;b++) height[i+a+b*stride]=y;
            }
            return true;
        }

        public bool Eligible(Job j)
        {
            switch (j)
            {
                case Job.Convoy: return n*step*.6f>240 && road[Cell(n/2,crossing)]==3;
                case Job.Documents: return lot[document] && Clear(document-stride);
                case Job.Rescue: case Job.Protect: return Clear(exit) && Clear(towns[1].cell);
                case Job.Extract: return Clear(exit);
                case Job.Vip: case Job.Eliminate: case Job.Hold: return guards.Count>0;
                case Job.Recover: return Clear(cache);
                default: return j!=Job.Auto && towns.Count>=4;
            }
        }

        bool Assign()
        {
            var rng=Stream(StreamId.MissionSeed);
            var npc=Stream(StreamId.NPCSeed);
            cache=towns[2+Stream(StreamId.LootSeed).Pick(towns.Count-2)].cell+stride;
            var used=new HashSet<int>{spawn, exit, cache, document-stride};
            foreach (var t in towns) used.Add(t.cell);
            for (int k=0;k<cfg.v[11]*120 && guards.Count<cfg.v[11];k++)
            {
                int t=1+npc.Pick(towns.Count-1);
                int i=towns[t].cell+npc.Pick(7)-3+(npc.Pick(7)-3)*stride;
                if (!Clear(i) || used.Contains(i) || (X(i)-X(spawn))*(X(i)-X(spawn))+(Z(i)-Z(spawn))*(Z(i)-Z(spawn))<64) continue;
                used.Add(i);
                guards.Add(new Plot(i,npc.Pick(10),t));
            }
            if (guards.Count!=cfg.v[11]) return false;
            job=(Job)cfg.v[12];
            if (job==Job.Auto)
            {
                var options=new List<Job>();
                for(int j=1;j<=12;j++) if (Eligible((Job)j)) options.Add((Job)j);
                job=options[rng.Pick(options.Count)];
            }
            if (!Eligible(job)) return false;
            if (job==Job.Hold)
            {
                // A perimeter assault must start within running distance even on the 4 km preset.
                int count=0;
                var reachable=Flood(false);
                int limit=(int)(165/step);
                for(int attempt=0;attempt<4096 && count<guards.Count;attempt++)
                {
                    int x=npc.Pick(2*limit+1)-limit,z=npc.Pick(2*limit+1)-limit;
                    float d=(x*x+z*z)*step*step;
                    if(d<4900||d>27225||X(spawn)+x<=0||X(spawn)+x>=n)continue;
                    int i=spawn+x+z*stride;
                    if(!Clear(i)||!reachable[i]||!used.Add(i))continue;
                    guards[count]=new Plot(i,guards[count].kind,0);count++;
                }
                if(count!=guards.Count)return false;
            }
            goal=towns[1].cell;
            if (job==Job.Vip) goal=guards[0].cell;
            if (job==Job.Documents) goal=document;
            if (job==Job.Recover) goal=cache;
            if (job==Job.Extract) goal=exit;
            if (job==Job.Convoy) goal=Cell(n/2,crossing);
            if (job==Job.Hold) goal=spawn;
            var pool=new List<Side>();
            for (int i=0;i<8;i++)
            {
                Side s=(Side)i;
                if (s==Side.Quiet && (job==Job.Hold||job==Job.Protect) ||
                    s==Side.Paper && job==Job.Documents ||
                    s==Side.Civilian && job!=Job.Rescue && job!=Job.Protect ||
                    s==Side.Cache && job==Job.Recover) continue;
                pool.Add(s);
            }
            for (int k=0;k<cfg.v[13];k++)
            {
                int j=rng.Pick(pool.Count);
                sides.Add(pool[j]); pool.RemoveAt(j);
            }
            return true;
        }

        bool[] Flood(bool roadsOnly)
        {
            var visited=new bool[length];
            int[] queue=new int[length];
            int read=0, write=1;
            queue[0]=spawn; visited[spawn]=true;
            while(read<write)
            {
                int i=queue[read++];
                foreach (var d in delta)
                {
                    int j=i+d;
                    if (!Inside(j)||visited[j]||lot[j]||water[j] && road[j]!=3 || roadsOnly && road[j]==0 ||
                        Math.Abs(height[i]-height[j])>step*62) continue;
                    visited[j]=true; queue[write++]=j;
                }
            }
            return visited;
        }
        public string Validate()
        {
            if (spawn<0 || spawn>=length || exit<0 || exit>=length || goal<0 || goal>=length ||
                document<=stride || document>=length || cache<0 || cache>=length) return "bounds";
            if (guards.Count!=cfg.v[11]||towns.Count<4)return "population";
            if (spine==null || spine.Length!=stride) return "spine";
            for(int x=n/8;x<=n*7/8;x++)
                if(road[Cell(x,spine[x])]!=3 || Math.Abs(spine[x]-spine[x-1])>1) return "convoy";
            if (!Clear(spawn)||!Clear(exit)||spawn==exit) return "spawn";
            if (!Eligible(job)||sides.Count!=cfg.v[13]||new HashSet<Side>(sides).Count!=sides.Count) return "mission";
            for(int i=0;i<length;i++) if(height[i]<-200||height[i]>100000||water[i]&&road[i]!=0&&road[i]!=3) return "terrain";
            var seen=new HashSet<int>();
            var paths=Flood(true);
            var walk=Flood(false);
            foreach(var t in towns) if(!Inside(t.cell)||!paths[t.cell]) return "road";
            foreach(var b in buildings)
            {
                if(!Inside(b.cell)||!lot[b.cell]||water[b.cell]||road[b.cell]!=0||!seen.Add(b.cell)) return "plot";
                if (!walk[b.cell-stride]) return "door";
                foreach(int d in delta) if(lot[b.cell+d]) return "overlap";
            }
            foreach(var g in guards)
                if(!Clear(g.cell)||!walk[g.cell]||!seen.Add(g.cell)) return "npc";
            if (!walk[exit]||!walk[cache]||!walk[document-stride]||!walk[goal==document?document-stride:goal]) return "goal";
            return null;
        }
    }
}
