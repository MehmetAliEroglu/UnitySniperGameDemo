using System;
using System.Collections.Generic;

namespace Operations
{
    // Ground of a hand-made story map. Pure data: no Unity types, so Tools/Stage can check the very same heights.
    // The layout itself (houses, routes, trees) stays in WorldBuilder; this only shapes and paints what lies under it.
    public sealed class StageLand
    {
        public struct Flat { public float x0,z0,x1,z1; public Flat(float x,float z,float w,float d){x0=x;z0=z;x1=x+w;z1=z+d;} }
        public struct Pad { public float x,z,yaw,w,d; public Pad(float a,float b,float turn,float width,float depth){x=a;z=b;yaw=turn;w=width;d=depth;} }
        public sealed class Track { public float width,wear; public float[] p; public Track(float w,float r,params float[] q){width=w;wear=r;p=q;} }
        public float minX,maxX,minZ,maxZ;                       // playable bounds, same as WorldBuilder.Boundaries
        public float hillX,hillY,hillZ,hillA,hillB,hillC;       // ellipsoid the player starts on
        public readonly List<Flat> flats=new List<Flat>();      // ground that must stay level for the mission
        public readonly List<Pad> pads=new List<Pad>();         // under buildings
        public readonly List<Track> tracks=new List<Track>();
        public float[] stream;                                  // centre line x,z,x,z...
        public float half=4.4f,bank=.55f;                       // stream half width and depth of the ice below its banks
        public float fireX,fireZ,fire;                          // thawed circle
        public float[] X,Z,H;                                   // grid lines and vertex heights
        public int Nx=>X.Length; public int Nz=>Z.Length;
        int salt;

        // ------------------------------------------------------------------ maps
        public static StageLand SnowValley(int seed)
        {
            var s=new StageLand{salt=seed,minX=-160,maxX=160,minZ=-110,maxZ=260,hillX=0,hillY=-6,hillZ=-2,hillA=36,hillB=12,hillC=31,fireX=0,fireZ=139,fire=2.4f};
            s.flats.Add(new Flat(-48,103,96,71));               // village and patrols
            s.flats.Add(new Flat(-23,-40,46,146));              // hill and line of sight
            s.flats.Add(new Flat(-41,-76,27,32));               // extraction
            s.stream=new float[]{104,420,98,330,95,263,93,214,97,168,94,125,77,95,46,78,16,74,0,72,-24,65,-35,67,-62,54,-84,20,-103,-36,-101,-74,-88,-140,-104,-240};
            s.tracks.Add(new Track(2.1f,.58f,0,31,1.5f,50,0,66,0,79,-2,96,0,112,0,128,0,134));
            s.tracks.Add(new Track(1.7f,.52f,-3,-29,-10,-40,-22,-50,-28,-62));
            s.tracks.Add(new Track(1.6f,.52f,0,34,-14,30,-30,12,-30,-14,-20,-40,-28,-58));
            s.tracks.Add(new Track(1.6f,.56f,-2,135,-12,127,-17,124));
            s.tracks.Add(new Track(1.6f,.56f,2,135,11,125,15.5f,122.5f));
            s.tracks.Add(new Track(1.6f,.56f,-2,142,-9,144.5f,-14,146));
            s.tracks.Add(new Track(1.6f,.56f,2,142,9,146,14.7f,147.5f));
            s.tracks.Add(new Track(2.2f,.60f,0,143,0,157));
            s.tracks.Add(new Track(1.3f,.50f,-9,144,-20,141,-26,139.5f));
            s.tracks.Add(new Track(1.3f,.50f,9,146,20,141.5f,26,138.5f));
            s.tracks.Add(new Track(1.2f,.50f,-8,108,8,108));
            s.tracks.Add(new Track(1.2f,.50f,42,118,42,158,34,164));
            s.tracks.Add(new Track(1.2f,.50f,-42,156,-42,118));
            return s;
        }

        // ------------------------------------------------------------------ noise
        static float Frac(double v)=>(float)(v-Math.Floor(v));
        float Hash(int x,int z)=>(uint)(Stream64.Mix((ulong)(uint)(x*73856093)^((ulong)(uint)(z*19349663)<<24)^((ulong)(uint)salt<<48)+0x51ED27UL)>>32)/4294967296f;
        public float Noise(float x,float z)
        {
            int a=(int)Math.Floor(x),b=(int)Math.Floor(z);float u=x-a,v=z-b;u=u*u*u*(u*(u*6-15)+10);v=v*v*v*(v*(v*6-15)+10);
            float p=Hash(a,b),q=Hash(a+1,b),r=Hash(a,b+1),t=Hash(a+1,b+1);
            return (p+(q-p)*u)*(1-v)+(r+(t-r)*u)*v;
        }
        float Fbm(float x,float z,int n){float s=0,k=.5f,sum=0;for(int i=0;i<n;i++){s+=k*Noise(x,z);sum+=k;k*=.5f;x=x*2.03f+17.1f;z=z*2.03f-9.7f;}return s/sum;}
        float Ridge(float x,float z,int n)
        {
            float s=0,k=.55f,sum=0,w=1;
            for(int i=0;i<n;i++){float r=1-Math.Abs(2*Noise(x,z)-1);r*=r;s+=k*r*w;sum+=k;w=Clamp(r*1.6f);k*=.5f;x=x*2.07f+31.7f;z=z*2.07f+4.3f;}
            return s/sum;
        }
        static float Clamp(float v)=>v<0?0:v>1?1:v;
        static float Smooth(float a,float b,float v){v=Clamp((v-a)/(b-a));return v*v*(3-2*v);}
        static float Mix(float a,float b,float t)=>a+(b-a)*t;

        // ------------------------------------------------------------------ distances
        static float Along(float[] p,float x,float z)
        {
            float best=float.MaxValue;
            for(int i=0;i+3<p.Length;i+=2)
            {
                float ax=p[i],az=p[i+1],dx=p[i+2]-ax,dz=p[i+3]-az,t=Clamp(((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz+1e-6f));
                float ex=x-ax-dx*t,ez=z-az-dz*t;best=Math.Min(best,ex*ex+ez*ez);
            }
            return (float)Math.Sqrt(best);
        }
        float[] fine;       // smoothed centre line
        public float Stream(float x,float z)
        {
            if(stream==null)return 1000;
            if(fine==null)
            {
                var q=new List<float>();int n=stream.Length/2;
                for(int i=0;i<n-1;i++)for(int k=0;k<6;k++)
                {
                    float t=k/6f;
                    for(int c=0;c<2;c++)
                    {
                        float P(int j)=>stream[Math.Max(0,Math.Min(n-1,j))*2+c];
                        float a=P(i-1),b=P(i),d=P(i+1),e=P(i+2);q.Add(.5f*(2*b+(d-a)*t+(2*a-5*b+4*d-e)*t*t+(3*b-a-3*d+e)*t*t*t));
                    }
                }
                q.Add(stream[n*2-2]);q.Add(stream[n*2-1]);fine=q.ToArray();
            }
            return Along(fine,x,z);
        }
        float Level(float x,float z)
        {
            float best=1000;
            foreach(var f in flats){float a=Math.Max(0,Math.Max(f.x0-x,x-f.x1)),b=Math.Max(0,Math.Max(f.z0-z,z-f.z1));best=Math.Min(best,(float)Math.Sqrt(a*a+b*b));}
            return best;
        }
        // Negative inside the playable bounds.
        public float Outside(float x,float z)
        {
            float a=Math.Max(minX-x,x-maxX),b=Math.Max(minZ-z,z-maxZ);
            if(a<=0&&b<=0)return Math.Max(a,b);
            a=Math.Max(a,0);b=Math.Max(b,0);return (float)Math.Sqrt(a*a+b*b);
        }
        // Metres from the nearest building, 0 underneath.
        public float House(float x,float z)
        {
            float best=1000;
            foreach(var p in pads)
            {
                double a=p.yaw*Math.PI/180;float dx=x-p.x,dz=z-p.z,c=(float)Math.Cos(a),s=(float)Math.Sin(a),u=dx*c-dz*s,v=dx*s+dz*c;
                u=Math.Max(0,Math.Abs(u)-p.w*.5f);v=Math.Max(0,Math.Abs(v)-p.d*.5f);best=Math.Min(best,(float)Math.Sqrt(u*u+v*v));
            }
            return best;
        }

        // ------------------------------------------------------------------ height
        public float Hill(float x,float z)
        {
            float u=(x-hillX)/hillA,v=(z-hillZ)/hillC,k=1-u*u-v*v;
            return k<=0?-1000:hillY+hillB*(float)Math.Sqrt(k);
        }
        public float Height(float x,float z)
        {
            float s=Outside(x,z),d=Stream(x,z),open=Smooth(3,48,Level(x,z))*Smooth(half+3,34,d),valley=Mix(.10f,1,Smooth(12,95,d));
            float y=open*(Fbm(x*.021f,z*.021f,3)*3.4f-1.25f);
            y+=9*Smooth(-62,0,s)*valley;
            if(s>0)
            {
                float far=Smooth(0,250,s),peak=Ridge(x*.0058f,z*.0058f,5);
                y+=valley*(s*.20f+far*(34+175*peak)+Smooth(4,70,s)*(Ridge(x*.021f,z*.021f,3)-.35f)*20);
            }
            // Wind-packed ripples; none under buildings.
            float near=Clamp(House(x,z)-.4f),drift=Noise(x*.17f+z*.05f,z*.31f-x*.04f)-.5f;
            y+=(drift*.20f+(Noise(x*.62f,z*.71f)-.5f)*.06f)*near*Smooth(half,half+3,d);
            y-=.05f*(1-near);
            if(fire>0){float r=(float)Math.Sqrt((x-fireX)*(x-fireX)+(z-fireZ)*(z-fireZ));y=Mix(-.06f,y,Smooth(fire*.7f,fire*1.5f,r));}
            float hill=Hill(x,z);
            if(hill>y-1){float k=.5f,h=Clamp(.5f+.5f*(hill-y)/k);y=Mix(y,hill,h)+k*h*(1-h)*.5f;}
            if(d<half+3.2f){float b=Smooth(half-.9f,half+3.0f,d);y=Mix(9*Smooth(-62,0,s)*valley-bank,y,b);}
            return y;
        }

        // ------------------------------------------------------------------ paint: road, forest litter, moisture, ice
        public void Paint(float x,float z,out float road,out float litter,out float moist,out float ice)
        {
            road=0;float d=Stream(x,z),wob=(Noise(x*.7f,z*.7f)-.5f)*.7f;
            foreach(var t in tracks)
            {
                float r=Along(t.p,x,z)+wob-t.width*.5f;
                if(r<1.6f)road=Math.Max(road,t.wear*(1-Smooth(-.3f,1.6f,r)));
            }
            if(fire>0){float r=(float)Math.Sqrt((x-fireX)*(x-fireX)+(z-fireZ)*(z-fireZ))+wob;road=Math.Max(road,.66f*(1-Smooth(fire*.8f,fire*2.1f,r)));}
            float porch=House(x,z)+wob;if(porch<2.2f)road=Math.Max(road,.44f*(1-Smooth(.6f,2.2f,porch)));
            litter=Clamp(Smooth(-40,20,Outside(x,z))*.5f+.12f);
            moist=(1-Smooth(half,half+4,d))*.6f;
            ice=1-Smooth(half-1.5f,half+.1f,d+wob*.5f);
        }

        // ------------------------------------------------------------------ grid
        static float[] Lines(float lo,float hi,params float[] fineRanges)
        {
            // 1.25 m inside the given ranges, 2.5 m elsewhere in bounds, growing steps outside.
            var v=new List<float>();
            float a=lo;while(a<hi-.01f){v.Add(a);bool f=false;for(int i=0;i<fineRanges.Length;i+=2)if(a>=fineRanges[i]-.01f&&a<fineRanges[i+1]-.01f)f=true;a+=f?1.25f:2.5f;}
            v.Add(hi);float step=3.5f;float b=lo,c=hi;
            for(int k=0;k<34;k++){b-=step;c+=step;v.Insert(0,b);v.Add(c);step=Math.Min(26,step*1.09f);}
            return v.ToArray();
        }
        public void Grid()
        {
            X=Lines(minX,maxX,-50,50);Z=Lines(minZ,maxZ,-40,32.5f,60,85,100,175);H=new float[Nx*Nz];
            System.Threading.Tasks.Parallel.For(0,Nz,j=>{for(int i=0;i<Nx;i++)H[i+j*Nx]=Height(X[i],Z[j]);});
        }
        static int Find(float[] a,float v){int i=Array.BinarySearch(a,v);if(i<0)i=~i-1;return Math.Max(0,Math.Min(a.Length-2,i));}
        // Height of the triangle mesh, i.e. what feet and bullets actually touch.
        public float Surface(float x,float z)
        {
            int i=Find(X,x),j=Find(Z,z),k=i+j*Nx;float u=Clamp((x-X[i])/(X[i+1]-X[i])),v=Clamp((z-Z[j])/(Z[j+1]-Z[j]));
            float a=H[k],b=H[k+1],c=H[k+Nx],d=H[k+Nx+1];
            return u+v<=1?a+(b-a)*u+(c-a)*v:d+(c-d)*(1-u)+(b-d)*(1-v);
        }
        public void Normal(int i,int j,out float x,out float y,out float z)
        {
            int a=Math.Max(0,i-1),b=Math.Min(Nx-1,i+1),c=Math.Max(0,j-1),d=Math.Min(Nz-1,j+1);
            x=-(H[b+j*Nx]-H[a+j*Nx])/(X[b]-X[a]);z=-(H[i+d*Nx]-H[i+c*Nx])/(Z[d]-Z[c]);y=1/(float)Math.Sqrt(1+x*x+z*z);x*=y;z*=y;
        }
        float Steep(float x,float z){float e=1.5f,a=(Surface(x+e,z)-Surface(x-e,z))/(2*e),b=(Surface(x,z+e)-Surface(x,z-e))/(2*e);return (float)Math.Sqrt(a*a+b*b);}

        // ------------------------------------------------------------------ dressing. Never solid, never tall inside the bounds.
        public List<Piece> Forest(int percent)
        {
            var list=new List<Piece>();const float cell=8.5f;
            for(float z=minZ-250;z<maxZ+250;z+=cell)for(float x=minX-250;x<maxX+250;x+=cell)
            {
                var r=new Stream64((ulong)(uint)salt,StreamId.DetailsSeed,(int)((x+900)*7)*4099+(int)((z+900)*7));
                float u=x+r.Pick(1000)*.001f*cell,v=z+r.Pick(1000)*.001f*cell,s=Outside(u,v);int kind=r.Pick(6),roll=r.Pick(100),yaw=r.Pick(360),big=r.Pick(100);
                if(s<2.5f||s>246||roll>=percent||Stream(u,v)<half+5)continue;
                float y=Surface(u,v);
                if(Steep(u,v)>.95f||y>150-40*Noise(u*.02f,v*.02f)||Noise(u*.026f+40,v*.026f)<.25f)continue;
                list.Add(new Piece("Fir"+kind,u,y-.12f,v,yaw,(.62f+big*.0066f)*(y>80?.72f:1)));
            }
            return list;
        }
        public List<Piece> Scrub(int percent)
        {
            var list=new List<Piece>();const float cell=2.6f;
            for(float z=minZ-20;z<maxZ+20;z+=cell)for(float x=minX-20;x<maxX+20;x+=cell)
            {
                var r=new Stream64((ulong)(uint)salt,StreamId.DetailsSeed,-(int)((x+900)*9)*4099-(int)((z+900)*9));
                float u=x+r.Pick(1000)*.001f*cell,v=z+r.Pick(1000)*.001f*cell;int roll=r.Pick(1000),keep=r.Pick(100),yaw=r.Pick(360),pick=r.Pick(60);float size=.7f+r.Pick(60)*.01f;
                if(keep>=percent||House(u,v)<1.7f)continue;
                Paint(u,v,out float road,out _,out _,out float ice);
                if(road>.12f||ice>.05f)continue;
                bool level=Level(u,v)<1,shore=Stream(u,v)<half+5;float clump=Noise(u*.09f,v*.09f);
                string key=null;
                if(roll<(shore?330:clump>.58f?210:10))key=new[]{"Grass1","Grass4","Grass7","Grass10","Grass13","Grass3"}[pick%6];
                else if(level)continue;                          // nothing taller than grass where people fight
                else if(roll>985)key="Shrub11";
                else if(roll>972)key="Shrub7";
                else if(roll>962)key="Stump"+pick%8;
                else if(roll>956)key="Log"+pick%8;
                else if(roll>938)key="Twig";
                else if(roll>922){key="Crag"+pick%6;size*=.42f;}
                if(key!=null)list.Add(new Piece(key,u,Surface(u,v)-(key[0]=='G'?.10f:.05f),v,yaw,size));
            }
            return list;
        }
    }
}
