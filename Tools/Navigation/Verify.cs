// Harita çizicisinin ve yön hesabının Unity'siz denetimi.
// dotnet run -c Release --project Tools/Navigation/Navigation.csproj -- <çıktı klasörü>
using System;
using System.Diagnostics;
using System.IO;
using Operations;
using Ink=Operations.Cartography.Ink;

static class Verify
{
    static int bad;
    static void Check(bool ok,string text){if(!ok){bad++;Console.WriteLine("HATA  "+text);}}
    static float Gap(byte[] p,int i,Ink c)=>Math.Abs(p[i]-c.r)+Math.Abs(p[i+1]-c.g)+Math.Abs(p[i+2]-c.b);
    static void Save(string path,byte[] rgba,int w,int h)
    {
        using var f=File.Create(path);var head=System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n");f.Write(head);
        var row=new byte[w*3];
        for(int y=h-1;y>=0;y--){for(int x=0;x<w;x++){int i=(x+y*w)*4;row[x*3]=rgba[i];row[x*3+1]=rgba[i+1];row[x*3+2]=rgba[i+2];}f.Write(row);}
    }
    static (float r,float g,float b,float a) Read(byte[] s,int n,float u,float v)     // bilinear, -1..1
    {
        u=(u+1)*n*.5f-.5f;v=(v+1)*n*.5f-.5f;int x=(int)MathF.Floor(u),y=(int)MathF.Floor(v);float e=u-x,f=v-y;float R=0,G=0,B=0,A=0;
        for(int j=0;j<2;j++)for(int i=0;i<2;i++)
        {
            int X=x+i,Y=y+j;if(X<0||Y<0||X>=n||Y>=n)continue;
            float k=(i==0?1-e:e)*(j==0?1-f:f);int p=(X+Y*n)*4;R+=s[p]*k;G+=s[p+1]*k;B+=s[p+2]*k;A+=s[p+3]*k/255;
        }
        return (R,G,B,A);
    }
    // Same transform as RectTransform: position, size and localRotation (0,0,degrees), counter clockwise.
    static void Blit(byte[] canvas,int w,int h,byte[] s,int n,float cx,float cy,float sx,float sy,float degrees,float alpha=1)
    {
        float c=MathF.Cos(degrees*MathF.PI/180),q=MathF.Sin(degrees*MathF.PI/180),r=MathF.Max(sx,sy)*.75f;
        for(int y=Math.Max(0,(int)(cy-r));y<Math.Min(h,cy+r);y++)for(int x=Math.Max(0,(int)(cx-r));x<Math.Min(w,cx+r);x++)
        {
            float dx=x+.5f-cx,dy=y+.5f-cy,u=(dx*c+dy*q)*2/sx,v=(-dx*q+dy*c)*2/sy;
            if(MathF.Abs(u)>1||MathF.Abs(v)>1)continue;
            var t=Read(s,n,u,v);float a=t.a*alpha;int p=(x+y*w)*4;
            canvas[p]=(byte)(canvas[p]+(t.r-canvas[p])*a);canvas[p+1]=(byte)(canvas[p+1]+(t.g-canvas[p+1])*a);canvas[p+2]=(byte)(canvas[p+2]+(t.b-canvas[p+2])*a);
        }
    }
    static byte[] Window(byte[] map,int n,float west,float south,float mpp,MapWindow m,int w,int h)
    {
        var o=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float wx=m.x+(x+.5f-w*.5f)/m.scale,wz=m.z+(y+.5f-h*.5f)/m.scale;
            var t=Read(map,n,(wx-west)/mpp/n*2-1,(wz-south)/mpp/n*2-1);int p=(x+y*w)*4;
            o[p]=(byte)t.r;o[p+1]=(byte)t.g;o[p+2]=(byte)t.b;o[p+3]=255;
        }
        return o;
    }
    static int Main(string[] args)
    {
        string dir=args.Length>0?args[0]:".";Directory.CreateDirectory(dir);
        byte[] arrow=MapSymbols.Arrow(128),cone=MapSymbols.Cone(128);

        // 1. Which way does the drawn arrow point? Measured on pixels after the same rotation the UI applies.
        string[] names={"kuzey","doğu","güney","batı","kuzeydoğu"};
        float[] yaws={0,90,180,-90,45};
        var strip=new byte[5*160*160*4];
        for(int j=0;j<5;j++)
        {
            float rad=yaws[j]*MathF.PI/180,fx=MathF.Sin(rad),fz=MathF.Cos(rad);           // forward of Quaternion.Euler(0,yaw,0)
            float bearing=Bearings.View(fx,fz,fz,-fx);
            Check(MathF.Abs(MathF.IEEERemainder(bearing-yaws[j],360))<.01f,$"{names[j]}: açı {bearing}");
            float vertical=Bearings.View(fx*.01f,fz*.01f,fz,-fx);
            Check(MathF.Abs(MathF.IEEERemainder(vertical-yaws[j],360))<.01f,$"{names[j]}: dik bakışta açı {vertical}");
            var blank=new byte[160*160*4];for(int i=0;i<blank.Length;i++)blank[i]=128;
            Blit(blank,160,160,cone,128,80,80,150,150,Bearings.Turn(bearing),1);
            double mx=0,my=0,sum=0;
            for(int y=0;y<160;y++)for(int x=0;x<160;x++){int p=(x+y*160)*4;double k=Math.Abs(blank[p]-128);mx+=k*(x-79.5);my+=k*(y-79.5);sum+=k;}
            Check(MathF.Abs(MathF.IEEERemainder(Bearings.Bearing((float)mx,(float)my)-yaws[j],360))<2,$"{names[j]}: koni {Bearings.Bearing((float)mx,(float)my):0}°");
            Blit(blank,160,160,arrow,128,80,80,56,56,Bearings.Turn(bearing));
            float far=0,tx=0,ty=0;
            for(int y=0;y<160;y++)for(int x=0;x<160;x++)
            {
                int p=(x+y*160)*4;if(!(blank[p+2]>200&&blank[p]<90))continue;       // blue body
                float dx=x-79.5f,dy=y-79.5f,d=dx*dx+dy*dy;if(d>far){far=d;tx=dx;ty=dy;}
            }
            float tip=Bearings.Bearing(tx,ty);
            Check(far>100&&MathF.Abs(MathF.IEEERemainder(tip-yaws[j],360))<6,$"{names[j]}: okun ucu {tip:0}°");
            Console.WriteLine($"Ok: {names[j],-10} bakış {yaws[j],4}°  çizilen uç {tip,5:0}°");
            for(int y=0;y<160;y++)Array.Copy(blank,y*160*4,strip,(j*160+y*800)*4,640);
        }
        Save(Path.Combine(dir,"ok.ppm"),strip,800,160);

        // 2. The window: north up, east right, points outside end on the frame, never beyond it.
        var m=new MapWindow{x=100,z=-50,scale=.5f,halfW=150,halfH=85};
        m.Project(120,-50,out float u,out float v);Check(u==10&&v==0,"doğu sağda değil");
        m.Project(100,-30,out u,out v);Check(u==0&&v==10,"kuzey yukarıda değil");
        var rnd=new Random(4);
        for(int i=0;i<20000;i++)
        {
            m.Project((float)(rnd.NextDouble()-.5)*6000,(float)(rnd.NextDouble()-.5)*6000,out u,out v);float a=u,b=v;bool inside=m.Fit(ref u,ref v,12);
            Check(MathF.Abs(u)<=138.01f&&MathF.Abs(v)<=73.01f,"işaret çerçevenin dışında");
            Check(inside==(a==u&&b==v)&&a*v-b*u<Math.Abs(a*b)*.001f+.5f,"işaret yönü kaydı");
        }

        // 3. Painted maps against the world data, every size and biome.
        var clock=new Stopwatch();
        for(int k=0;k<9;k++)
        {
            var c=new Config{seed=(ulong)(482951+k*77)};c.v[0]=k%4;c.v[1]=k;
            var w=Land.Build(c);int px=2048;float mpp=c.Size/(float)px,half=c.Size*.5f;
            clock.Restart();var mips=new Cartography(w,px).Paint(-half,-half,mpp);long ms=clock.ElapsedMilliseconds;
            Check(mips.Length==12&&mips[11].Length==4,"mip sayısı");
            int At(int cell){int x=Math.Min(px-1,(int)(w.X(cell)*w.step/mpp)),y=Math.Min(px-1,(int)(w.Z(cell)*w.step/mpp));return (x+y*px)*4;}
            int roads=0,wrong=0,wet=0,dryWet=0;
            for(int i=0;i<w.length;i++)
            {
                if(!w.Inside(i))continue;
                int p=At(i);
                if(w.road[i]>0)
                {
                    roads++;
                    // A bend is rounded: the road may pass up to .45 of a cell beside the corner of its cell.
                    float near=999;int reach=(int)(w.step*.45f/mpp)+1;
                    for(int a=-reach;a<=reach;a++)for(int b=-reach;b<=reach;b++)
                    {
                        int q=p+(a+b*px)*4;if(q<0||q>=mips[0].Length)continue;
                        near=Math.Min(near,Math.Min(Gap(mips[0],q,Cartography.Main),Math.Min(Gap(mips[0],q,Cartography.Street),Gap(mips[0],q,Cartography.Track))));
                    }
                    if(near>60)wrong++;
                }
                else if(w.water[i]&&w.road[i+1]==0&&w.road[i-1]==0&&w.road[i+w.stride]==0&&w.road[i-w.stride]==0){wet++;if(Gap(mips[0],p,Cartography.Water)>40)dryWet++;}
            }
            int lost=0;foreach(var h in w.buildings)if(Gap(mips[0],At(h.cell),Cartography.House)>20)lost++;
            Check(wrong==0,$"yolda olmayan yol hücresi {wrong}/{roads}");Check(dryWet==0,$"su görünmüyor {dryWet}/{wet}");Check(lost==0,$"bina görünmüyor {lost}/{w.buildings.Count}");
            Console.WriteLine($"Harita {c.Size,4} m · {mpp:0.00} m/piksel (eski {w.step:0.0}) · {ms} ms · yol {roads} su {wet} bina {w.buildings.Count}");
            if(k==1||k==3)Save(Path.Combine(dir,$"harita{c.Size}.ppm"),mips[0],px,px);
            Save(Path.Combine(dir,$"kucuk{k}.ppm"),mips[2],512,512);
            // 4. The sheet that follows the vehicle must continue the overview without a visible jump.
            float sx=(w.X(w.spawn)-w.n*.5f)*w.step,sz=(w.Z(w.spawn)-w.n*.5f)*w.step;const float fine=.625f;const int tile=1024;
            var sheet=new Cartography(w,tile);sheet.Paint(-half,-half,fine);clock.Restart();var near1=sheet.Paint(sx-320,sz-320,fine);ms=clock.ElapsedMilliseconds;
            if(k==2)
            {
                // Repainting a used sheet elsewhere must give the same picture as a fresh one.
                var fresh=new Cartography(w,tile).Paint(sx-320,sz-320,fine);bool same=true;
                for(int l=0;l<fresh.Length;l++)same&=fresh[l].AsSpan().SequenceEqual(near1[l]);
                Check(same,"yeniden çizilen pafta farklı");
            }
            if(k%4==3)Console.WriteLine($"   yakın pafta {ms} ms");
            // The two vehicle displays with the numbers of NavPanel: dashboard (k even) and driving HUD at 2x.
            bool hud=k%2==1;int W=hud?640:880,H=hud?464:498;float metres=hud?340:280,unit=hud?60:76;
            var win=new MapWindow{x=sx,z=sz,scale=W/metres,halfW=W*.5f,halfH=H*.5f};
            var view=c.Size>1000?Window(near1[0],tile,sx-320,sz-320,fine,win,W,H):Window(mips[0],px,-half,-half,mpp,win,W,H);
            win.Project((w.X(w.goal)-w.n*.5f)*w.step,(w.Z(w.goal)-w.n*.5f)*w.step,out u,out v);win.Fit(ref u,ref v,unit*.72f*.6f);
            var gold=MapSymbols.Disc(64);for(int i=0;i<gold.Length;i+=4){gold[i]=(byte)(gold[i]*237/255);gold[i+1]=(byte)(gold[i+1]*190/255);gold[i+2]=(byte)(gold[i+2]*100/255);}
            Blit(view,W,H,gold,64,W*.5f+u,H*.5f+v,unit*.72f,unit*.72f,0);
            Blit(view,W,H,cone,128,W*.5f,H*.5f,unit*4.4f*1.1f,unit*4.4f,Bearings.Turn(20));Blit(view,W,H,arrow,128,W*.5f,H*.5f,unit,unit,Bearings.Turn(50));
            Save(Path.Combine(dir,$"ekran{k}.ppm"),view,W,H);
            // the old picture at the same spot, for comparison
            if(k==1)
            {
                var old=new byte[w.length*4];
                for(int i=0;i<w.length;i++)
                {
                    float r=.6f,g=.44f,b=.26f,f=.52f+.2f*w.cover[i]/255f+.18f*Math.Clamp(w.height[i]/4500f,0,1);r*=f;g*=f;b*=f;
                    if(w.water[i]){r=27/255f;g=72/255f;b=92/255f;}
                    if(w.road[i]>0){float t=w.road[i]*.25f;r+=(.92f-r)*t;g+=(.82f-g)*t;b+=(.58f-b)*t;}
                    if(w.lot[i]){r=13/255f;g=18/255f;b=20/255f;}
                    old[i*4]=(byte)(r*255);old[i*4+1]=(byte)(g*255);old[i*4+2]=(byte)(b*255);
                }
                Save(Path.Combine(dir,"eski.ppm"),Window(old,w.stride,-half,-half,c.Size/(float)w.stride,win,W,H),W,H);
            }
        }
        Console.WriteLine(bad==0?"TAMAM: 0 hata":bad+" HATA");return bad==0?0:1;
    }
}
