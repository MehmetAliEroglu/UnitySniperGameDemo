using System;

namespace Operations
{
    /// Directions on every map of the game. North is +Z and always up, east is +X and always right.
    public static class Bearings
    {
        /// Clockwise degrees from north, the same number as the Y angle of a transform that looks along (x,z).
        public static float Bearing(float x,float z)=>(float)(Math.Atan2(x,z)*180/Math.PI);
        /// Z rotation of a symbol that is drawn pointing up. UI angles run counter clockwise, bearings clockwise.
        public static float Turn(float bearing)=>-bearing;
        /// Bearing of a view. A camera that looks almost straight up or down has no usable forward, its right axis still does.
        public static float View(float fx,float fz,float rx,float rz)=>fx*fx+fz*fz>.04f?Bearing(fx,fz):Bearing(-rz,rx);
    }

    /// The part of the world a north-up map shows. Positions are in map units from the middle of the panel.
    public struct MapWindow
    {
        public float x,z,scale,halfW,halfH;      // centre in metres, map units per metre, half panel in map units
        public void Project(float px,float pz,out float u,out float v){u=(px-x)*scale;v=(pz-z)*scale;}
        /// False when the point lies outside; u and v then sit on the frame, on the line from the centre.
        public bool Fit(ref float u,ref float v,float margin)
        {
            float k=Math.Max(Math.Abs(u)/Math.Max(1,halfW-margin),Math.Abs(v)/Math.Max(1,halfH-margin));
            if(k<=1)return true;
            u/=k;v/=k;return false;
        }
    }

    /// Draws a Land as a navigation map: filled terrain, relief, shorelines, smooth roads and building footprints.
    /// Runs on any thread and returns RGBA32 mip levels, first row south.
    public sealed class Cartography
    {
        public struct Ink
        {
            public float r,g,b;
            public Ink(int hex){r=hex>>16&255;g=hex>>8&255;b=hex&255;}
            public static Ink Mix(Ink a,Ink b,float t){a.r+=(b.r-a.r)*t;a.g+=(b.g-a.g)*t;a.b+=(b.b-a.b)*t;return a;}
        }
        public static readonly Ink Main=new Ink(0xF4C766),Street=new Ink(0xE4EAEC),Track=new Ink(0xA3AFAB),Casing=new Ink(0x141C1F),
            House=new Ink(0x9FAEB9),Water=new Ink(0x1F6392),Shore=new Ink(0x64AEDA),Wood=new Ink(0x1F4C38),Rock=new Ink(0x50575B),
            Field=new Ink(0x62603A),Outside=new Ink(0x11181A);
        static readonly Ink[] Ground={new Ink(0x3A4A40),new Ink(0x4A443A),new Ink(0x4A555B),new Ink(0x57503F),new Ink(0x57463C),
            new Ink(0x404744),new Ink(0x3F4B47),new Ink(0x494C39),new Ink(0x434948)};

        readonly Land w;
        readonly int size;
        float x0,z0,mpp;
        readonly byte[] pixels,mark;
        readonly byte[][] levels;
        readonly float[] gx,gz,level,farm,roadX,roadZ;
        readonly byte[] links;            // bit k: joined to the neighbour east, north, west, south

        /// One sheet of px * px pixels (a power of two). The same instance can be painted again elsewhere without new buffers.
        public Cartography(Land land,int px)
        {
            w=land;size=px;
            pixels=new byte[px*px*4];mark=new byte[px*px];
            gx=new float[w.length];gz=new float[w.length];level=new float[w.length];farm=new float[w.length];
            roadX=new float[w.length];roadZ=new float[w.length];links=new byte[w.length];
            Vertices();Network();
            int count=1;for(int v=px;v>1;v>>=1)count++;
            levels=new byte[count][];levels[0]=pixels;
            for(int l=1;l<count;l++)levels[l]=new byte[(px>>l)*(px>>l)*4];
        }
        /// Mip levels of the sheet whose south-west corner is given in world metres. Valid until the next call.
        public byte[][] Paint(float west,float south,float metresPerPixel)
        {
            x0=west;z0=south;mpp=metresPerPixel;
            Terrain();Roads();Houses();
            return Levels();
        }

        void Vertices()
        {
            int s=w.stride;
            for(int i=0;i<w.length;i++)
            {
                int x=w.X(i),z=w.Z(i),a=x>0?i-1:i,b=x<w.n?i+1:i,c=z>0?i-s:i,d=z<w.n?i+s:i;
                gx[i]=(w.height[b]-w.height[a])*.01f/((b-a)*w.step);
                gz[i]=(w.height[d]-w.height[c])*.01f/((d-c)/s*w.step);
                // Height above the water surface: its zero line is the real shore.
                level[i]=w.water[i]?-1.1f:Math.Max(.6f,Math.Min(1.6f,(w.height[i]-w.Sea(z))*.01f));
            }
            foreach(var t in w.towns)
            {
                if(t.kind!=2)continue;
                for(int a=-5;a<=5;a++)for(int b=-5;b<=5;b++)if(w.Inside(t.cell+a+b*s))farm[t.cell+a+b*s]=1;
            }
        }
        static float Step(float a,float b,float v){v=(v-a)/(b-a);return v<=0?0:v>=1?1:v*v*(3-2*v);}
        void Terrain()
        {
            var land=Ground[w.cfg.Biome];int s=w.stride;
            float k=mpp/w.step,half=w.n*.5f,woods=Math.Min(1,w.cfg.v[4]*.16f)*(w.cfg.Biome==3||w.cfg.Biome==4?.25f:1);
            float interval=mpp>1.2f?20:10;
            for(int y=0,p=0;y<size;y++)
            {
                float v=(z0+(y+.5f)*mpp)/w.step+half;
                for(int x=0;x<size;x++,p+=4)
                {
                    float u=(x0+(x+.5f)*mpp)/w.step+half;
                    if(u<0||v<0||u>w.n||v>w.n){Set(p,Outside);continue;}
                    int a=Math.Min(w.n-1,(int)u),b=Math.Min(w.n-1,(int)v),i=a+b*s;
                    float e=u-a,f=v-b,A=(1-e)*(1-f),B=e*(1-f),C=(1-e)*f,D=e*f;
                    float shore=level[i]*A+level[i+1]*B+level[i+s]*C+level[i+s+1]*D;
                    float dx=gx[i]*A+gx[i+1]*B+gx[i+s]*C+gx[i+s+1]*D,dz=gz[i]*A+gz[i+1]*B+gz[i+s]*C+gz[i+s+1]*D;
                    float steep=(float)Math.Sqrt(dx*dx+dz*dz);
                    float cover=(w.cover[i]*A+w.cover[i+1]*B+w.cover[i+s]*C+w.cover[i+s+1]*D)/255;
                    var c=Ink.Mix(land,Field,.75f*(farm[i]*A+farm[i+1]*B+farm[i+s]*C+farm[i+s+1]*D));
                    c=Ink.Mix(c,Wood,.8f*woods*Step(.47f,.53f,cover-steep*.12f));
                    c=Ink.Mix(c,Rock,.72f*Step(.52f,.66f,steep));
                    // Light from the north-west, as on printed maps.
                    float light=1+Math.Max(-.24f,Math.Min(.17f,(dx-dz)*.45f));
                    float high=(w.height[i]*A+w.height[i+1]*B+w.height[i+s]*C+w.height[i+s+1]*D)*.01f/interval;
                    float gap=steep*mpp/interval;              // contour lines crossed per pixel
                    if(gap<.22f&&gap>1e-5f)
                    {
                        float off=Math.Abs(high-(float)Math.Round(high))/gap;
                        light+=.17f*Math.Max(0,Math.Min(1,1.1f-off))*(1-gap/.22f);
                    }
                    c.r*=light;c.g*=light;c.b*=light;
                    // Shoreline: antialiased over one pixel with the local slope of the water field.
                    float lx=((level[i+1]-level[i])*(1-f)+(level[i+s+1]-level[i+s])*f)*k,lz=((level[i+s]-level[i])*(1-e)+(level[i+s+1]-level[i+1])*e)*k;
                    float away=shore/Math.Max(1e-4f,(float)Math.Sqrt(lx*lx+lz*lz));
                    if(away<2.2f)
                    {
                        c=Ink.Mix(c,Water,Math.Max(0,Math.Min(1,.5f-away)));
                        c=Ink.Mix(c,Shore,.85f*Math.Max(0,Math.Min(1,1.5f-Math.Abs(away))));
                    }
                    Set(p,c);
                }
            }
        }
        static byte Byte(float v)=>(byte)(v<0?0:v>255?255:v+.5f);
        void Set(int p,Ink c){pixels[p]=Byte(c.r);pixels[p+1]=Byte(c.g);pixels[p+2]=Byte(c.b);pixels[p+3]=255;}

        // ---- shapes are first collected as coverage and then tinted once, so joints and crossings leave no seams
        int left,right,low,top;
        void Begin(){Array.Clear(mark,0,mark.Length);left=low=size;right=top=-1;}
        void Cover(int x,int y,float v)
        {
            int i=x+y*size;byte b=(byte)(v>=1?255:v*255);
            if(b>mark[i])mark[i]=b;
        }
        bool Area(float ax,float ay,float bx,float by,out int a,out int b,out int c,out int d)
        {
            a=Math.Max(0,(int)Math.Floor(ax));b=Math.Min(size-1,(int)Math.Ceiling(bx));
            c=Math.Max(0,(int)Math.Floor(ay));d=Math.Min(size-1,(int)Math.Ceiling(by));
            if(a>b||c>d)return false;
            left=Math.Min(left,a);right=Math.Max(right,b);low=Math.Min(low,c);top=Math.Max(top,d);return true;
        }
        void Tint(Ink c)
        {
            for(int y=low;y<=top;y++)for(int x=left;x<=right;x++)
            {
                int i=x+y*size,m=mark[i];if(m==0)continue;
                float t=m/255f;int p=i*4;
                pixels[p]=Byte(pixels[p]+(c.r-pixels[p])*t);pixels[p+1]=Byte(pixels[p+1]+(c.g-pixels[p+1])*t);pixels[p+2]=Byte(pixels[p+2]+(c.b-pixels[p+2])*t);
            }
        }
        float U(float x)=>(x-x0)/mpp-.5f;
        float V(float z)=>(z-z0)/mpp-.5f;
        void Stroke(float ax,float ay,float bx,float by,float radius)      // pixels
        {
            if(!Area(Math.Min(ax,bx)-radius-1,Math.Min(ay,by)-radius-1,Math.Max(ax,bx)+radius+1,Math.Max(ay,by)+radius+1,out int a,out int b,out int c,out int d))return;
            float dx=bx-ax,dy=by-ay,q=dx*dx+dy*dy;
            for(int y=c;y<=d;y++)for(int x=a;x<=b;x++)
            {
                float t=q<1e-6f?0:Math.Max(0,Math.Min(1,((x-ax)*dx+(y-ay)*dy)/q)),ex=x-ax-dx*t,ey=y-ay-dy*t;
                float cover=radius+.5f-(float)Math.Sqrt(ex*ex+ey*ey);
                if(cover>0)Cover(x,y,cover);
            }
        }
        float Width(int type)=>Math.Max(type==3?1.7f:type==2?1.3f:1f,(type==3?3.7f:type==2?2.5f:1.6f)/mpp);      // half width in pixels
        void Roads()
        {
            float rim=Math.Max(1,1.1f/mpp);
            Begin();for(int type=1;type<=3;type++)Lines(type,Width(type)+rim);Tint(Casing);
            for(int type=1;type<=3;type++){Begin();Lines(type,Width(type));Tint(type==3?Main:type==2?Street:Track);}
        }
        int Side(int i,int k)=>k==0?i+1:k==1?i+w.stride:k==2?i-1:i-w.stride;
        bool Joined(int i,int k)=>(links[i]&1<<k)!=0;
        void Network()
        {
            int s=w.stride;
            for(int z=0;z<=w.n;z++)for(int x=0;x<=w.n;x++)
            {
                int i=w.Cell(x,z);roadX[i]=(x-w.n*.5f)*w.step;roadZ[i]=(z-w.n*.5f)*w.step;
                if(w.road[i]==0)continue;
                if(x<w.n&&w.road[i+1]>0){links[i]|=1;links[i+1]|=4;}
                if(z<w.n&&w.road[i+s]>0){links[i]|=2;links[i+s]|=8;}
            }
            // Two roads side by side: only the first and the last of their cross links are real connections.
            var all=(byte[])links.Clone();
            bool Closed(int i,int k,int side)=>(all[i]&1<<side)!=0&&(all[Side(i,k)]&1<<side)!=0&&(all[Side(i,side)]&1<<k)!=0;
            bool Branches(int i){int m=links[i],c=0;for(;m!=0;m&=m-1)c++;return c>2;}
            for(int i=0;i<w.length;i++)for(int k=0;k<2;k++)
            {
                if(!Joined(i,k)||!Branches(i)||!Branches(Side(i,k))||!Closed(i,k,1-k)||!Closed(i,k,3-k))continue;
                links[i]&=(byte)~(1<<k);links[Side(i,k)]&=(byte)~(1<<k+2);
            }
            // Roads in neighbouring rows touch in every cell. Open each closed square at its weakest edge, first at rungs
            // that lead nowhere else, so that two parallel roads stay two lines instead of a ladder.
            for(int z=0;z<w.n;z++)for(int x=0;x<w.n;x++)
            {
                int i=w.Cell(x,z);
                if(!Joined(i,0)||!Joined(i,1)||!Joined(i+1,1)||!Joined(i+s,0))continue;
                int best=99,from=0,side=0;
                for(int e=0;e<4;e++)
                {
                    int a=e==0?i+s:e==1?i+1:i,k=e==0||e==3?0:1,b=Side(a,k);
                    int score=Math.Min(w.road[a],w.road[b])*2+(Joined(a,k+2)||Joined(b,k)?1:0);
                    if(score<best){best=score;from=a;side=k;}
                }
                links[from]&=(byte)~(1<<side);links[Side(from,side)]&=(byte)~(1<<side+2);
            }
            // Pull bends towards the line between their neighbours; junctions and ends stay where they are.
            var lastX=new float[w.length];var lastZ=new float[w.length];
            for(int pass=0;pass<4;pass++)
            {
                Array.Copy(roadX,lastX,w.length);Array.Copy(roadZ,lastZ,w.length);
                for(int i=0;i<w.length;i++)
                {
                    int m=links[i];if(m==0||(m&m-1)==0)continue;
                    int a=0;while((m>>a&1)==0)a++;
                    int b=a+1;while((m>>b&1)==0)b++;
                    if(m!=(1<<a|1<<b))continue;
                    int p=Side(i,a),q=Side(i,b);
                    float ox=(w.X(i)-w.n*.5f)*w.step,oz=(w.Z(i)-w.n*.5f)*w.step,limit=w.step*.36f;
                    float dx=lastX[i]*.5f+(lastX[p]+lastX[q])*.25f-ox,dz=lastZ[i]*.5f+(lastZ[p]+lastZ[q])*.25f-oz,d=(float)Math.Sqrt(dx*dx+dz*dz);
                    if(d>limit){dx*=limit/d;dz*=limit/d;}
                    roadX[i]=ox+dx;roadZ[i]=oz+dz;
                }
            }
        }
        readonly int[] next=new int[4];
        void Lines(int type,float radius)
        {
            float reach=size*mpp,half=w.n*.5f;
            int a=Math.Max(0,(int)(x0/w.step+half)-2),b=Math.Min(w.n,(int)((x0+reach)/w.step+half)+3);
            int c=Math.Max(0,(int)(z0/w.step+half)-2),d=Math.Min(w.n,(int)((z0+reach)/w.step+half)+3);
            for(int z=c;z<=d;z++)for(int x=a;x<=b;x++)
            {
                int i=w.Cell(x,z);if(w.road[i]<type)continue;
                int count=0,best=0;
                for(int k=0;k<4;k++)if(Joined(i,k)){next[count++]=k;best=Math.Max(best,Math.Min(w.road[i],w.road[Side(i,k)]));}
                float u=U(roadX[i]),v=V(roadZ[i]);
                float X(int k)=>(u+U(roadX[Side(i,k)]))*.5f;
                float Y(int k)=>(v+V(roadZ[Side(i,k)]))*.5f;
                if(count==2)
                {
                    // A bend: a curve between the middles of the two edges, so staircases of cells become flowing roads.
                    if(best!=type)continue;
                    float px=X(next[0]),py=Y(next[0]),ex=X(next[1]),ey=Y(next[1]),lx=px,ly=py;
                    for(int j=1;j<=4;j++)
                    {
                        float t=j*.25f,o=1-t,qx=o*o*px+2*o*t*u+t*t*ex,qy=o*o*py+2*o*t*v+t*t*ey;
                        Stroke(lx,ly,qx,qy,radius);lx=qx;ly=qy;
                    }
                }
                else for(int j=0;j<count;j++)if(Math.Min(w.road[i],w.road[Side(i,next[j])])==type)Stroke(u,v,X(next[j]),Y(next[j]),radius);
            }
        }

        // Ground plan of every building model: west, east, south and north of its cell, in metres.
        static void Plan(string id,out float a,out float b,out float c,out float d)
        {
            a=-4;b=4;c=-4.5f;d=3.6f;
            switch(id)
            {
                case "Station":c=-5.8f;break;
                case "Pump":c=-7.8f;break;
                case "Mill":a=-5.8f;break;
                case "Power":b=6.1f;break;
                case "Ruin":b=5.8f;c=-3.6f;break;
                case "Depot":b=5.3f;break;
                case "Barn":b=5.4f;break;
                case "Chapel":a=-4.4f;b=4.4f;break;
                case "Arch":case "Cave":a=-5.7f;b=5.6f;c=-4.3f;d=4.1f;break;
            }
        }
        void Houses()
        {
            for(int pass=0;pass<2;pass++)
            {
                Begin();
                foreach(var h in w.buildings)
                {
                    Plan(w.House(h),out float a,out float b,out float c,out float d);
                    float x=(w.X(h.cell)-w.n*.5f)*w.step,z=(w.Z(h.cell)-w.n*.5f)*w.step,grow=pass==0?Math.Max(1,.9f/mpp):0;
                    Box(U(x+a)-grow,V(z+c)-grow,U(x+b)+grow,V(z+d)+grow);
                }
                Tint(pass==0?Casing:House);
            }
        }
        void Box(float ax,float ay,float bx,float by)
        {
            if(!Area(ax-1,ay-1,bx+1,by+1,out int a,out int b,out int c,out int d))return;
            for(int y=c;y<=d;y++)for(int x=a;x<=b;x++)
            {
                float m=Math.Min(Math.Min(x-ax,bx-x),Math.Min(y-ay,by-y))+.5f;
                if(m>0)Cover(x,y,m);
            }
        }
        byte[][] Levels()
        {
            for(int l=1;l<levels.Length;l++)
            {
                int s=size>>l,row=s*8;var a=levels[l-1];var b=levels[l];
                for(int y=0,q=0;y<s;y++)for(int x=0;x<s;x++)for(int c=0;c<4;c++,q++)
                {
                    int p=y*2*row+x*8+c;
                    b[q]=(byte)(a[p]+a[p+4]+a[p+row]+a[p+row+4]+2>>2);
                }
            }
            return levels;
        }
    }

    /// Antialiased map symbols, RGBA32, pointing up (first row is the bottom).
    public static class MapSymbols
    {
        static readonly float[] Shape={0,.92f, .58f,-.60f, 0,-.30f, -.58f,-.60f};
        static float Inside(float x,float y)      // signed distance to the arrow, positive inside
        {
            float d=9;bool odd=false;int n=Shape.Length/2;
            for(int i=0,j=n-1;i<n;j=i++)
            {
                float ax=Shape[i*2],ay=Shape[i*2+1],bx=Shape[j*2],by=Shape[j*2+1],ex=bx-ax,ey=by-ay;
                float t=Math.Max(0,Math.Min(1,((x-ax)*ex+(y-ay)*ey)/(ex*ex+ey*ey))),dx=x-ax-ex*t,dy=y-ay-ey*t;
                d=Math.Min(d,dx*dx+dy*dy);
                if(ay>y!=by>y&&x<(bx-ax)*(y-ay)/(by-ay)+ax)odd=!odd;
            }
            return (float)Math.Sqrt(d)*(odd?1:-1);
        }
        static byte[] Draw(int n,Func<float,float,(Cartography.Ink c,float a)> f)
        {
            var b=new byte[n*n*4];
            for(int y=0,p=0;y<n;y++)for(int x=0;x<n;x++,p+=4)
            {
                var (c,a)=f((x+.5f)*2/n-1,(y+.5f)*2/n-1);
                b[p]=(byte)c.r;b[p+1]=(byte)c.g;b[p+2]=(byte)c.b;b[p+3]=(byte)(Math.Max(0,Math.Min(1,a))*255);
            }
            return b;
        }
        /// Blue body, white border and a thin dark line around it: readable on snow, water, sand and forest.
        public static byte[] Arrow(int n)=>Draw(n,(x,y)=>
        {
            float d=Inside(x,y)*n*.5f,px=n/64f;
            var c=Cartography.Ink.Mix(new Cartography.Ink(0x0B1114),new Cartography.Ink(0xFFFFFF),Math.Max(0,Math.Min(1,d/px+.5f)));
            return (Cartography.Ink.Mix(c,new Cartography.Ink(0x1E8BFF),Math.Max(0,Math.Min(1,(d-4.2f*px)/px+.5f))),(d+3*px)/px+.5f);
        });
        /// View cone with its tip in the middle. It opens 45 degrees to each side; the width is scaled to the real field of view.
        public static byte[] Cone(int n)=>Draw(n,(x,y)=>
        {
            float r=(float)Math.Sqrt(x*x+y*y),edge=(y-Math.Abs(x))*.7071f*n*.5f;
            if(y<=0||r>=1)return (new Cartography.Ink(0xFFFFFF),0);
            float a=.62f*(1-r)+.10f*Math.Min(1,(1-r)*12);
            return (new Cartography.Ink(0xFFFFFF),a*Math.Max(0,Math.Min(1,edge+.5f)));
        });
        /// White disc with a dark rim; the disc takes the colour of the image, the rim stays dark.
        public static byte[] Disc(int n)=>Draw(n,(x,y)=>
        {
            float d=(.92f-(float)Math.Sqrt(x*x+y*y))*n*.5f,px=n/32f;
            return (Cartography.Ink.Mix(new Cartography.Ink(0x0B1114),new Cartography.Ink(0xFFFFFF),Math.Max(0,Math.Min(1,(d-3.2f*px)/px+.5f))),d/px+.5f);
        });
    }
}
