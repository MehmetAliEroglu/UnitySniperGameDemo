using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Operations;
using Roaming;

static class Checks
{
    static int failures;
    static void Require(bool ok,string what){if(ok)return;failures++;Console.WriteLine("  FAIL "+what);}

    // ------------------------------------------------------------------ longitudinal vehicle on a flat or sloped road
    sealed class Rig
    {
        public readonly Spec s;public readonly Powertrain p;
        public float v,time,distance,peakSlip;public readonly float[] w;public int shifts;
        readonly float wheelbase,cg;readonly int n;
        public Rig(Spec spec)
        {
            s=spec;p=new Powertrain(s);n=s.bike?2:4;w=new float[n];
            wheelbase=s.bike?1.46f:s.compact?1.27f:2.9f;cg=s.bike?.62f:s.compact?.42f:.56f;
        }
        static float Curve(float x)   // WheelFrictionCurve set by SetupVehicles
        {
            x=Math.Abs(x);
            if(x<.35f){float t=x/.35f;return t*(2-t);}
            if(x<.9f)return 1-(x-.35f)/.55f*.28f;
            return .72f;
        }
        float accel;readonly float[] tcs={1,1,1,1},abs={1,1,1,1};
        public void Step(float throttle,Road road,float wet=0,float grade=0)
        {
            const float dt=.02f;
            float mean=0;for(int i=0;i<n;i++)mean+=w[i]/n;
            var o=p.Step(new Powertrain.Input{dt=dt,forward=v,throttle=throttle,wheelRpm=spec(mean*s.radius*3.6f),health=100,powered=true,active=true});
            if(p.Shifted)shifts++;
            float mu=Grip.Mu(road,wet,false);
            var load=new float[n];var slip=new float[n];float shareSum=0;var share=new float[n];
            for(int i=0;i<n;i++)
            {
                bool front=i<n/2;
                float transfer=s.mass*(accel+9.81f*(float)Math.Sin(Math.Atan(grade)))*cg/wheelbase/(n/2);
                load[i]=Math.Max(0,s.mass*9.81f/n+(front?-transfer:transfer));
                slip[i]=(w[i]*s.radius-v)/Math.Max(1.5f,Math.Abs(v));
                share[i]=s.bike&&front?0:Math.Max(.48f,Math.Min(1.34f,load[i]/(s.mass*9.81f/n)))/(1+Math.Abs(slip[i]));
                shareSum+=share[i];
                tcs[i]=Grip.Follow(tcs[i],Grip.Tcs(slip[i]),dt);abs[i]=Grip.Follow(abs[i],Grip.Abs(slip[i],Math.Abs(v)*3.6f),dt);
            }
            float limit=s.mass*9.81f*1.35f*s.radius,force=0;
            const int sub=60; // tyre stiffness over a light wheel needs steps below 0.4 ms
            for(int k=0;k<sub;k++)
            {
                force=0;
                for(int i=0;i<n;i++)
                {
                    bool front=i<n/2;
                    float bias=(front?.62f:.38f)/(n/2);
                    float sl=(w[i]*s.radius-v)/Math.Max(1.5f,Math.Abs(v));
                    float f=load[i]*mu*Curve(sl)*Math.Sign(sl);
                    float drive=Grip.Carry(o.torque*share[i]/shareSum,load[i],mu,s.radius)*tcs[i]*Spec.Drive[(int)road];
                    if(s.bike)drive*=Math.Max(.55f,Math.Min(1,load[0]/(s.mass*.9f)));
                    float brake=(o.brake*limit*bias*abs[i]+o.engineBrake/n);
                    float inertia=.5f*(s.compact?14:31)*s.radius*s.radius;
                    float h=dt/sub;
                    float free=w[i]+(drive-f*s.radius)*h/inertia;
                    float b=brake*h/inertia;
                    w[i]=Math.Abs(free)<=b?0:free-Math.Sign(free)*b;
                    // Implicit-like clamp: a freely rolling wheel cannot oscillate around road speed.
                    if(Math.Abs(drive)<1&&brake<1)w[i]=v/s.radius;
                    force+=f;peakSlip=Math.Max(peakSlip,Math.Abs(sl));
                }
                float drag=s.mass*Grip.Damping(s)*v+Math.Sign(v)*Grip.Air(s,v)+(Math.Abs(v)>.05f?Math.Sign(v)*s.mass*9.81f*.012f:0);
                accel=(force-drag)/s.mass-9.81f*(float)Math.Sin(Math.Atan(grade));
                v+=accel*dt/sub;distance+=v*dt/sub;
            }
            time+=dt;
        }
        float spec(float kph)=>s.Rev(kph,p.Gear);
    }

    static float Launch(Spec s,Road road,float target,out Rig r)
    {
        r=new Rig(s);
        while(r.time<60&&r.v*3.6f<target)r.Step(1,road);
        return r.v*3.6f>=target?r.time:float.NaN;
    }
    static float Stop(Spec s,Road road,float kph,float wet)
    {
        var r=new Rig(s);r.v=kph/3.6f;for(int i=0;i<r.w.Length;i++)r.w[i]=r.v/s.radius;
        while(r.time<60&&r.v>.4f)r.Step(-1,road,wet);
        return r.distance;
    }

    static void Dynamics()
    {
        Console.WriteLine("\nPOWERTRAIN  (0-100 s, top speed km/h, 80-0 m per surface)");
        Console.WriteLine($"{"",-8}{"0-100",7}{"top",7}{"spec",6}{"shifts",8}  "+string.Join("",Enum.GetNames(typeof(Road)).Select(a=>$"{a,8}")));
        foreach(var s in Spec.All)
        {
            float t=Launch(s,Road.Asphalt,s.max<115?80:100,out var r);
            var top=new Rig(s);while(top.time<90)top.Step(1,Road.Asphalt);
            var cruise=new Rig(s);while(cruise.time<40)cruise.Step(cruise.v<16?.55f:.18f,Road.Asphalt);
            int early=cruise.shifts;while(cruise.time<70)cruise.Step(cruise.v<16?.55f:.18f,Road.Asphalt);
            var d=Enum.GetValues(typeof(Road)).Cast<Road>().Select(q=>Stop(s,q,80,0)).ToArray();
            Console.WriteLine($"{s.key,-8}{t,7:0.0}{top.v*3.6f,7:0}{s.max,6:0}{top.shifts,8}  "+string.Join("",d.Select(q=>$"{q,8:0}")));
            Require(Math.Abs(top.v*3.6f-s.max)<4,s.key+" top speed "+top.v*3.6f);
            Require(top.shifts<=6,s.key+" gear hunting at full throttle "+top.shifts);
            Require(cruise.shifts-early<=6,s.key+" gear hunting at cruise "+(cruise.shifts-early));
            Require(d[(int)Road.Asphalt]<d[(int)Road.Dirt]&&d[(int)Road.Dirt]<d[(int)Road.Sand]&&d[(int)Road.Snow]<d[(int)Road.Ice],s.key+" surface order");
            Require(Stop(s,Road.Asphalt,80,1)>d[0]*1.08f,s.key+" wet asphalt must lengthen braking");
            // Hill start on 45 % dirt, and reverse.
            var hill=new Rig(s);while(hill.time<12)hill.Step(1,Road.Dirt,0,.45f);
            Require(hill.v>2.5f,s.key+" cannot climb 45 % dirt: "+hill.v);
            var back=new Rig(s);while(back.time<10)back.Step(-1,Road.Asphalt);
            Require(back.p.Gear==-1&&back.v*3.6f< -20&&back.v*3.6f> -40,s.key+" reverse "+back.v*3.6f);
        }
        Console.WriteLine("\nSTEERING  angle at 0 / 60 / 120 km/h and motorcycle lean");
        foreach(var s in Spec.All)
            Console.WriteLine($"{s.key,-8}{Grip.Steer(s,1,0),6:0.0}{Grip.Steer(s,1,60),6:0.0}{Grip.Steer(s,1,120),6:0.0}");
        var bike=Spec.All[4];
        foreach(float kph in new[]{5f,15f,30f,60f,120f})
        {
            float v=kph/3.6f,lean=Grip.Lean(1,v,Grip.Mu(Road.Asphalt,0,false)),st=Grip.BikeSteer(bike,1,lean,v,1.46f);
            double lateral=v*v*Math.Tan(st/57.29578)/1.46/9.81,need=Math.Tan(lean/57.29578);
            Console.WriteLine($"  Falcon {kph,4:0} km/h lean {lean,5:0.0}  bar {st,5:0.0}  lateral {lateral:0.00} g");
            if(kph>=30)Require(Math.Abs(lateral-need)<.03,"uncoordinated turn at "+kph);
        }
        Require(Grip.Lean(1,20,Grip.Mu(Road.Ice,0,false))<14,"lean on ice");
    }

    static void Layouts(int count)
    {
        var sync=new object();int total=0,startFar=0,few=0;var bays=new int[8];var models=new int[5];
        Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=2},j=>
        {
            var c=new Config();
            if(j!=0){c.seed=Stream64.Mix((ulong)j);c.v[0]=j%4==3&&j%16!=3?2:j%4;c.v[1]=j%9;c.v[11]=4+j%61;c.v[12]=j%13;}
            var w=Land.Build(c);var before=w.Fingerprint();var list=Parking.Plan(w);
            bool same=before==w.Fingerprint()&&list.SequenceEqual(Parking.Plan(Land.Build(c)));
            lock(sync)
            {
                Require(same,"seed "+j+" is not deterministic");
                Require(list.Count>0&&list[0].model==0,"seed "+j+" has no Ranger first");
                if(list.Count<5)few++;
                if(list.Count==0)return;
                float sx=(w.X(w.spawn)-w.n/2)*w.step,sz=(w.Z(w.spawn)-w.n/2)*w.step;
                if(Math.Sqrt(Math.Pow(list[0].x-sx,2)+Math.Pow(list[0].z-sz,2))>110)startFar++;
                foreach(var p in list)
                {
                    total++;bays[(int)p.bay]++;models[p.model]++;
                    Require(!w.water[p.cell]&&!w.guards.Any(g=>g.cell==p.cell),"seed "+j+" bay on water or guard");
                    foreach(var b in w.buildings)
                    {
                        float bx=(w.X(b.cell)-w.n/2)*w.step,bz=(w.Z(b.cell)-w.n/2)*w.step;
                        // oriented 2.1 x 5.2 m car against the 6.8 m building shell
                        bool along=p.heading%180==0;float hx=along?1.05f:2.6f,hz=along?2.6f:1.05f;
                        Require(Math.Abs(bx-p.x)>3.4f+hx-.01f||Math.Abs(bz-p.z)>3.4f+hz-.01f,"seed "+j+" "+p.bay+" inside building");
                    }
                    foreach(var q in list)if(q.cell!=p.cell)Require(Math.Pow(q.x-p.x,2)+Math.Pow(q.z-p.z,2)>=42,"seed "+j+" overlap");
                    if(w.job==Job.Convoy)Require(Math.Abs(w.Z(p.cell)-w.spine[w.X(p.cell)])>1,"seed "+j+" parked in the convoy lane");
                }
            }
        });
        Console.WriteLine($"\nPARKING  {count} seeds, {total} vehicles, {total/(float)count:0.0} per map, fewer than five: {few}, first car farther than 110 m: {startFar}");
        Console.WriteLine("  "+string.Join("  ",Enum.GetNames(typeof(Bay)).Select((b,i)=>b+" "+bays[i])));
        Console.WriteLine("  "+string.Join("  ",Spec.All.Select((s,i)=>s.key+" "+models[i])));
    }

    static int Main(string[] a)
    {
        Dynamics();
        Layouts(a.Length>0?int.Parse(a[0]):200);
        Console.WriteLine(failures==0?"\nPASS":"\nFAILED "+failures);
        return failures==0?0:1;
    }
}
