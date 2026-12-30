using System;
using System.Collections.Generic;
namespace Operations
{
    public struct Piece
    {
        public string key;
        public float x,y,z,yaw,size;
        public Piece(string k,float a,float h,float b,float angle=0,float scale=1)
        {key=k;x=a;y=h;z=b;yaw=angle;size=scale;}
    }

    public sealed partial class Land
    {
        int[] massif;
        bool[] reserved;
        public byte[] moisture;
        static double Sat(double a)=>Math.Max(0,Math.Min(1,a));

        void Erode()
        {
            var baseLayer=(int[])height.Clone();
            var key=Stream(StreamId.TerrainSeed,42).Next();
            var flux=new int[length];
            var scratch=new int[length];
            moisture=new byte[length];
            for(int i=0;i<length;i++)
            {
                if(water[i]){moisture[i]=255;continue;}
                double x=X(i)/(double)n,z=Z(i)/(double)n;
                double dist=Math.Min(Math.Min(x,1-x),Math.Min(z,1-z));
                double belt=Fade(Sat((.28-dist+.12*Noise(key,x*4,z*4))/.25));
                double ridge=0,weight=1;
                for(int octave=0;octave<5;octave++)
                {
                    double freq=4<<octave;
                    double r=1-Math.Abs(Noise(key,x*freq,z*freq*.72)*1.5);
                    ridge+=r*r*weight/(1<<octave);
                    weight=Sat(r*r*1.4);
                }
                double bank=Sat((height[i]-Sea(Z(i))-100)/650.0);
                height[i]+=(int)(bank*(belt*(.37+ridge)*step*102*(cfg.v[3]+2)+step*65*ridge));
            }
            // Route rainfall along steepest descent. Carry sediment out of fast cells
            // and leave it on gentler downstream fans. Double buffer talus transport.
            for(int pass=0;pass<7;pass++)
            {
                Array.Clear(scratch,0,length);
                var flow=new int[length];
                for(int i=stride;i<length-stride;i++)
                {
                    if(!Inside(i)||water[i])continue;
                    int j=i;
                    foreach(int d in delta)if(height[i+d]<height[j])j=i+d;
                    int drop=height[i]-height[j];
                    if(drop==0)continue;
                    int runoff=1+flux[i];
                    flow[j]+=runoff;
                    int load=Math.Min(drop/5,(int)(Math.Sqrt(runoff)*drop*.033));
                    int talus=Math.Max(0,drop-(int)(step*88))/7;
                    scratch[i]-=load+talus;
                    if(!water[j])scratch[j]+=talus+load*3/5;
                }
                flux=flow;
                for(int i=0;i<length;i++)if(!water[i]) height[i]=Math.Max(Sea(Z(i))+55,height[i]+scratch[i]);
            }
            massif=(int[])height.Clone();
            Array.Copy(baseLayer,height,length);
            for(int i=0;i<length;i++)
            {
                if(water[i])continue;
                double wet=Sat((Sea(Z(i))+750-height[i])/750.0);
                moisture[i]=(byte)Math.Min(255,wet*154+cover[i]*.4+Math.Min(80,flux[i]*8));
            }
        }

        void RestoreSlopes()
        {
            // Signed clearance from roads, bridge approaches and occupied plots.
            var d=new int[length];
            for(int i=0;i<length;i++) d[i]=road[i]>0||water[i]||lot[i]?0:10;
            foreach(var t in towns)
                for(int x=-3;x<=3;x++)for(int z=-3;z<=3;z++)d[t.cell+x+stride*z]=0;
            for(int i=stride;i<length;i++)d[i]=Math.Min(d[i],1+Math.Min(d[i-1],d[i-stride]));
            for(int i=length-1-stride;i>=0;i--)d[i]=Math.Min(d[i],1+Math.Min(d[i+1],d[i+stride]));
            for(int i=0;i<length;i++)if(d[i]>1 && attempts<2)
                height[i]=(int)Blend(height[i],massif[i],Fade(Sat((d[i]-1)/8.0)));
            massif=null;
        }
        void Reserve()
        {
            reserved=new bool[length];
            foreach(var g in guards)reserved[g.cell]=true;
            foreach(var t in towns)reserved[t.cell]=true;
            reserved[cache]=reserved[goal]=reserved[document-stride]=true;
            foreach(var b in buildings)for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                reserved[b.cell+x+z*stride]=true;
        }
        public float Surface(float x,float z)
        {
            float u=x/step+n*.5f,v=z/step+n*.5f;
            int a=Math.Max(0,Math.Min(n-1,(int)u)),b=Math.Max(0,Math.Min(n-1,(int)v));
            int i=Cell(a,b);
            u=(float)Sat(u-a);v=(float)Sat(v-b);
            return .01f*(u+v<=1?height[i]*(1-u-v)+height[i+1]*u+height[i+stride]*v:
                height[i+stride+1]*(u+v-1)+height[i+1]*(1-v)+height[i+stride]*(1-u));
        }

        public IEnumerable<Piece> Growth(int i, bool floor)
        {
            if(!Inside(i)||water[i]||road[i]>0||lot[i]||(!floor&&reserved[i]))yield break;
            double slope=Slope(i)/(200*step);
            double sun=Sat(.58+(height[i+stride]-height[i-stride])/(step*240));
            bool dry=cfg.Biome==3||cfg.Biome==4;
            double wet=moisture[i]/255.0;
            double soil=cover[i]/255.0;
            double forest=Sat((soil-.31)*2.3+.55*wet-.21*sun-slope*.48)*cfg.v[4]*.14;
            if(dry)forest*=.12;
            float x=(X(i)-n/2)*step,z=(Z(i)-n/2)*step;
            var r=Stream(StreamId.EcologySeed,i);
            bool crag=r.Pick(100)<(slope>.92?4:slope>.52?32:dry?27:5);
            bool shade=slope<.7&&!crag&&r.Pick(1000)<forest*1000;
            if(!floor)
            {
                if(crag)
                {
                    float size=(slope>.52?2.4f:1f)+r.Pick(120)*.01f;
                    x+=step*(r.Pick(520)-260)*.001f;z+=step*(r.Pick(520)-260)*.001f;
                    yield return new Piece("Rock"+r.Pick(20),x,Surface(x,z)-.5f*size,z,r.Pick(360),size);
                }
                else if(shade)
                {
                    int count=forest>.56?3:1;
                    for(int a=0;a<count;a++)
                    {
                        float u=x+step*(a==0?-.21f:.21f),v=z+step*(a==1?-.25f:a==2?.25f:0);
                        int type=cfg.Biome==2||height[i]>3400?10+r.Pick(5):r.Pick(15);
                        yield return new Piece("Tree"+type,u,Surface(u,v)-.13f,v,r.Pick(360),.72f+r.Pick(62)*.01f);
                    }
                }
                yield break;
            }
            if(slope>.55)yield break;
            r=Stream(StreamId.DetailsSeed,i);
            int clusters=(int)(2+cfg.v[4]*(wet+.5)*(dry?.24:1));
            for(int a=0;a<clusters;a++)
            {
                float u=x+step*(r.Pick(850)-425)*.001f,v=z+step*(r.Pick(850)-425)*.001f;
                int k=r.Pick(100);
                string id=reserved[i]?"Grass"+r.Pick(15):k<8?"Pebble":a==0&&shade&&k<22?"Log"+r.Pick(8):a==0&&shade&&k<39?"Stump"+r.Pick(8):
                    shade&&k<29?new[]{"Moss","Twig","Cap","Ivy","Litter"}[r.Pick(5)]:
                    k<45&&forest>.22?"Shrub"+r.Pick(12):k>88&&sun>.42&&!dry&&cfg.Biome!=2?"Flower"+r.Pick(10):"Grass"+r.Pick(15);
                yield return new Piece(id,u,Surface(u,v)-.03f,v,r.Pick(360),.65f+r.Pick(82)*.01f);
            }
        }
        public string House(Plot b)
        {
            if(b.kind==11)return "Archive";
            int alt=Stream(StreamId.BuildingSeed,b.cell).Pick(4);
            if(b.kind==0 && alt==0)return "Market";
            if(b.kind==2 && alt==0)return "Barn";
            if(b.kind==3 && alt==0)return "Power";
            if(b.kind==4 && alt==0)return "Pump";
            if(b.kind==6 && alt==0)return "Hangar";
            return new[]{"House","Flats","Farm","Mill","Depot","Station","Hangar","Arch","Cave","Chapel","Ruin"}[b.kind];
        }
        public IEnumerable<Piece> Yard(Plot b)
        {
            if(b.kind==7||b.kind==8)yield break;
            float x=(X(b.cell)-n/2)*step,z=(Z(b.cell)-n/2)*step,y=height[b.cell]*.01f;
            var r=Stream(StreamId.DetailsSeed,-b.cell);
            yield return new Piece("Lamp",x-4.85f,y,z-4.7f,180);
            yield return new Piece(b.kind==11?"Sign":"Mail",x+4.6f,y,z-4.7f);
            yield return new Piece("Pole",x-5.8f,y,z+4.8f);
            for(int j=0;j<26;j++)
            {
                float dx=j%2==0?-1:1;
                float u=x+dx*(1.73f+r.Pick(225)*.01f),v=z-3.95f-r.Pick(124)*.01f;
                yield return new Piece(j%6==1?"Flower"+r.Pick(10):"Grass"+r.Pick(10),u,y-.04f,v,r.Pick(360),.78f);
            }
            yield return new Piece("Drain",x+1.5f,y,z-4.4f);
            yield return new Piece("Flag",x-3.4f,y+3.18f,z-3.86f);
            if(b.kind==2||b.kind==0)
                yield return new Piece("Fence",x+2.51f,y,z+4.9f);
            else if(b.kind>=3)
                yield return new Piece("Pallet",x+4.99f,y,z+1);
            yield return new Piece(b.kind>=3?"Barrel":"Bin",x+4.8f,y,z-1.44f);
            if(b.kind==10||r.Pick(6)==0)yield return new Piece("Wreck",x-5.68f,y,z-.65f,6);
        }
        public string Room(Plot b)
        {
            if(b.kind==7||b.kind==8)return "";
            if(b.kind==11||b.kind==5)return "Office";
            if(b.kind>=3||House(b)=="Barn")return "Store";
            return new[]{"Kitchen","Lounge","Bedroom","Bath"}[Stream(StreamId.InteriorSeed,b.cell).Pick(4)];
        }
    }
}
