// Araç kamerası, direksiyon, insana çarpma ve motor ses geçişinin Unity dışında ölçümü.
// Oyunda çalışan aynı saf C# kodunu kullanır:  dotnet run -c Release --project Tools/Driving
using System;
using System.Collections.Generic;
using System.Linq;
using Roaming;

static class Verify
{
    static int failures;
    static void Require(bool ok,string what){if(ok)return;failures++;Console.WriteLine("  HATA "+what);}
    const float Step=1/120f;            // projenin fizik adımı

    // ---------------------------------------------------------------- kamera + direksiyon
    /// <summary>Aynı oyuncu girdisi farklı kare hızlarında. Döner: 0,1 sn aralıklarla bakış yönü.</summary>
    static List<float> Drive(float fps,out float peakRate,out float steerTime)
    {
        var s=Spec.All[0];var view=new List<float>();
        float yaw=0,before=0,steerIn=0,steer=0,turn=0,acc=0,lag=0,lastYaw=0,lookYaw=0,left=0,head=0,hv=0,prevYaw=0;
        float kph=50,v=kph/3.6f,wheelbase=2.9f;peakRate=0;steerTime=0;
        float dt=1/fps;int frames=(int)Math.Round(6*fps),mark=0;
        for(int n=0;n<frames;n++)
        {
            float t=n*dt;
            turn=t<1?0:t<3?1:t<4?-1:0;                       // A/D
            // Fare saniyede 40 birim; hareket bir mesafedir, kareye bölünür.
            float mouse=t>=4&&t<5?40*dt:0;
            acc+=dt;int steps=0;
            while(acc>=Step-1e-6f)
            {
                acc-=Step;steps++;before=yaw;
                steerIn=Smooth.Steer(steerIn,turn,kph,Step);
                float want=Grip.Steer(s,steerIn,kph),m=DriveTuning.Steering.WheelRate*Step;
                steer+=Math.Max(-m,Math.Min(m,want-steer));
                if(steerTime==0&&steerIn>=.999f)steerTime=t-1+dt;
                yaw+=v*(float)Math.Tan(steer/57.29578f)/wheelbase*57.29578f*Step;
            }
            float shown=before+(yaw-before)*Math.Min(1,acc/Step);if(steps==0)shown=before+(yaw-before)*acc/Step;
            left+=mouse*DriveTuning.View.Default;float part=left*(1-(float)Math.Exp(-DriveTuning.View.MouseSmooth*dt));left-=part;lookYaw+=part;
            lag=Smooth.Trail(lag,lastYaw,shown,DriveTuning.View.ChaseFollow,DriveTuning.View.ChaseMaxLag,dt);lastYaw=shown;
            Smooth.Spring(ref head,ref hv,t>=2&&t<2.5f?8*.17f:0,150,16,dt);
            float now=shown-lag+lookYaw;
            peakRate=Math.Max(peakRate,Math.Abs(now-prevYaw)/dt);prevYaw=now;
            if(t+dt>=(mark+1)*.1f-1e-4f){view.Add(now);mark++;}
        }
        return view;
    }
    static void Camera()
    {
        Console.WriteLine("KAMERA  50 km/h, tam direksiyon + fare");
        var reference=Drive(600,out _,out _);
        foreach(float fps in new[]{30f,60f,144f})
        {
            var a=Drive(fps,out float peak,out float full);
            int count=Math.Min(a.Count,reference.Count);float worst=0;
            for(int i=0;i<count;i++)worst=Math.Max(worst,Math.Abs(a[i]-reference[i]));
            // Bir kare ve bir fizik adımı kadar zaman kayması kaçınılmaz: onun karşılığı olan açı sınırdır.
            float limit=peak*(1/fps+Step)+.3f;
            Console.WriteLine($"  {fps,4:0} FPS  son yön {a[^1],7:0.00}°  en büyük fark {worst:0.00}° (sınır {limit:0.00}°)  en hızlı dönüş {peak:0}°/sn  tam kırma {full:0.00} sn");
            Require(worst<=limit,$"{fps} FPS farklı davranıyor");
            Require(Math.Abs(a[^1]-reference[^1])<1.3f,$"{fps} FPS son yön farkı {a[^1]-reference[^1]}");
        }
        // Takip gecikmesi: sabit dönüşte açı ve zaman.
        foreach(float fps in new[]{30f,60f,144f})
        {
            float lag=0,yaw=0,dt=1/fps;for(int i=0;i<fps*3;i++){float b=yaw;yaw+=45*dt;lag=Smooth.Trail(lag,b,yaw,DriveTuning.View.ChaseFollow,DriveTuning.View.ChaseMaxLag,dt);}
            Require(Math.Abs(lag-45/DriveTuning.View.ChaseFollow)<.02f,"takip gecikmesi "+lag);
            if(fps==60)Console.WriteLine($"  45°/sn dönüşte dış kamera {lag:0.0}° geriden gelir ({lag/45*1000:0} ms)");
            // Baş yayı: aynı itmenin tepe değeri.
            float x=0,v=0,peak=0;for(int i=0;i<fps*2;i++){Smooth.Spring(ref x,ref v,1.36f,150,16,dt);peak=Math.Max(peak,x);}
            Require(Math.Abs(x-1.36f/150)<1e-4f&&peak<.0115f,"baş yayı "+x+" "+peak);
        }
        // 360 sınırından geçiş
        Require(Math.Abs(Smooth.Trail(0,359,1,8,9,1/60f))<2,"359 -> 1 derece geçişi");
        Console.WriteLine("DİREKSİYON  tam kırıkta ön teker açısı ve tam kırma süresi");
        foreach(var s in Spec.All)
        {
            string line=$"  {s.key,-7}";float last=999;
            foreach(float kph in new[]{0f,20,50,80,120})
            {
                float a=Grip.Steer(s,1,kph),t=0,x=0;while(x<1&&t<3){x=Smooth.Steer(x,1,kph,Step);t+=Step;}
                line+=$"  {kph,3:0} km/h {a,4:0.0}° {t:0.00}sn";Require(a<last,s.key+" açı hızla azalmıyor");last=a;
                Require(t>=.45f&&t<1.1f,s.key+" kırma süresi "+t);
            }
            Console.WriteLine(line);
        }
    }

    // ---------------------------------------------------------------- insana çarpma
    struct Result{public int hits;public Collide.Level level;public float damage,deepest,speedAfter,clear;}
    /// <summary>DriveImpact.Living ile aynı sıra: dene, yargıla, iten adımı uygula.</summary>
    static Result Ram(Spec s,float kph,float dt,float offsetX,float phase)
    {
        float half=s.bike?.38f:s.compact?.6f:.98f,halfZ=s.compact?1.05f:2.35f;
        float v=kph/3.6f,car=-halfZ-4-phase*v*dt,px=offsetX,pz=0,sx=0,sz=0;var gate=new ContactGate();
        var r=new Result();float time=0;
        while(time<8&&car<14)
        {
            px+=sx*dt;pz+=sz*dt;float fade=(float)Math.Exp(-3.2f*dt);sx*=fade;sz*=fade;
            var t=Collide.Test(px,pz-car-v*dt,0,-v,half,halfZ);
            if(t.overlap)
            {
                bool fresh=gate.Enter(time);
                float speed=Collide.Effective(t.speed,s.mass);
                if(fresh)
                {
                    var level=Collide.Judge(speed);
                    if(level>r.level)r.level=level;
                    if(level>=Collide.Level.Stagger)
                    {
                        gate.Hurt(time);r.hits++;r.damage+=Collide.Damage(speed);v*=Collide.Keep(s.mass);
                        if(level==Collide.Level.Kill){r.speedAfter=v*3.6f;return r;}
                        sx=t.nx*Math.Min(speed,5)*.55f;sz=t.nz*Math.Min(speed,5)*.55f;
                    }
                }
                px+=t.nx*(t.depth+.01f);pz+=t.nz*(t.depth+.01f);
                if(t.nz!=0)px+=(px>=0?1:-1)*Math.Max(DriveTuning.Hit.AsideMin,v*DriveTuning.Hit.Aside)*dt;
            }
            car+=v*dt;time+=dt;
            // Gövdenin içinde kalan derinlik (kişinin yarıçapı hariç): içinden geçme ölçüsü.
            float inX=half-Math.Abs(px),inZ=halfZ-Math.Abs(pz-car);
            if(inX>0&&inZ>0)r.deepest=Math.Max(r.deepest,Math.Min(inX,inZ));
        }
        r.speedAfter=v*3.6f;r.clear=pz-car;return r;
    }
    static void People()
    {
        Console.WriteLine("İNSANA ÇARPMA  (100 canlı asker, aracın ortası)");
        foreach(var s in Spec.All)
        {
            string line=$"  {s.key,-7}";
            foreach(float kph in new[]{1f,6,15,25,40,80,140})
            {
                var levels=new HashSet<Collide.Level>();Result r=default;
                foreach(float dt in new[]{1/120f,1/50f})foreach(float x in new[]{0f,.25f,-.5f})for(int p=0;p<5;p++)
                {
                    r=Ram(s,kph,dt,x*(s.bike?.5f:1),p*.2f);levels.Add(r.level);
                    Require(r.hits<=1,$"{s.key} {kph} km/h aynı çarpmada {r.hits} hasar");
                    Require(r.deepest<.05f,$"{s.key} {kph} km/h gövdeye {r.deepest:0.00} m girdi");
                    Require(r.speedAfter>=kph*.945f,$"{s.key} {kph} km/h fazla yavaşladı: {r.speedAfter}");
                }
                Require(levels.Count==1,$"{s.key} {kph} km/h sonucu adıma bağlı: {string.Join("/",levels)}");
                line+=$"  {kph:0}:{r.level switch{Collide.Level.Kill=>"ölüm",Collide.Level.Stagger=>"yara "+r.damage.ToString("0"),Collide.Level.Nudge=>"itme",_=>"yok"}}";
                if(kph<=6)Require(r.level<Collide.Level.Stagger,s.key+" yavaşta yaraladı");
                if(kph==25&&!s.compact)Require(r.level==Collide.Level.Stagger&&r.damage<100,s.key+" orta hız");
                if(kph>=80)Require(r.level==Collide.Level.Kill,s.key+" yüksek hızda ölmedi");
            }
            Console.WriteLine(line);
        }
        // Yandan sürtme, çarpma sayılmaz.
        var graze=Collide.Test(1.2f,.5f,0,-12,.98f,2.35f);
        Require(graze.overlap&&graze.nz!=0||graze.speed<4,"sürtme "+graze.speed);
        var side=Collide.Test(1.2f,.5f,-1,-12,.98f,2.35f);
        Require(side.overlap&&side.nx==1&&side.speed<4,"yandan değme "+side.speed);
        float worst=0;
        for(float v=0;v<60;v+=.5f)
        {
            Collide.Throw(v,out float f,out float u);
            Require(f<=DriveTuning.Hit.ThrowMax+1e-3f&&u<=DriveTuning.Hit.RollMax+1e-3f,"savrulma sınırı "+v);
            float air=2*u/9.81f;worst=Math.Max(worst,f*air+f*f/(2*.65f*9.81f));
        }
        Console.WriteLine($"  Savrulma üst sınırı: ileri {DriveTuning.Hit.ThrowMax} m/sn, yukarı {DriveTuning.Hit.RollMax} m/sn, en uzak yaklaşık {worst:0} m");
        Require(worst<32,"çok uzağa uçuyor "+worst);
        var g=new ContactGate();int count=0;
        for(int i=0;i<600;i++)if(g.Enter(i*Step)){count++;g.Hurt(i*Step);}
        Require(count==1,"sürekli temas "+count+" kez hasar verdi");
        Require(!g.Enter(600*Step+.1f)&&g.Enter(600*Step+.1f+.5f),"ayrılıp yeniden çarpma");
    }

    // ---------------------------------------------------------------- motor sesi
    static void Engine()
    {
        float pi=-1,pl=-1,ph=-1;
        for(int i=0;i<=1000;i++)
        {
            float r=i/1000f;EngineMix.Weights(r,out float a,out float b,out float c);
            Require(Math.Abs(a*a+b*b+c*c-1)<1e-4f,"güç toplamı "+r);
            if(pi>=0)Require(Math.Abs(a-pi)<.01f&&Math.Abs(b-pl)<.01f&&Math.Abs(c-ph)<.01f,"geçişte sıçrama "+r);
            pi=a;pl=b;ph=c;
        }
        for(int m=0;m<5;m++)
        {
            float last=0,least=9,most=0;var q=DriveTuning.Sound.Engines[m];
            for(float rpm=Powertrain.Idle;rpm<=Powertrain.Redline;rpm+=10)
            {
                EngineMix.Weights(EngineMix.Rev(rpm),out float a,out float b,out float c);
                float heard=0,w=0;
                int loop=0;foreach(float g in new[]{a,b,c}){float p=EngineMix.Pitch(m,loop,rpm,.5f);heard+=g*g*p*q[loop++];w+=g*g;if(g>.3f){least=Math.Min(least,p);most=Math.Max(most,p);}}
                heard/=w;Require(heard>=last-.05f,Spec.All[m].key+" perde geri düşüyor "+rpm);last=heard;
            }
            Console.WriteLine($"  {Spec.All[m].key,-7} {q[0]:0} -> {last:0} Hz, duyulan döngülerde hız {least:0.00}-{most:0.00} kat");
            Require(least>=.5f&&most<2.15f,Spec.All[m].key+" döngü fazla esnetiliyor");
            Require(EngineMix.Pitch(m,1,3000,1)>EngineMix.Pitch(m,1,3000,0)&&EngineMix.Volume(.5f,1)>EngineMix.Volume(.5f,0)*1.3f,"gaz etkisi");
        }
        Console.WriteLine("MOTOR SESİ  geçişler eşit güçte, perde devirle sürekli artıyor");
    }
    static int Main()
    {
        Camera();People();Engine();
        Console.WriteLine(failures==0?"TAMAM: 0 hata":failures+" hata");return failures==0?0:1;
    }
}
