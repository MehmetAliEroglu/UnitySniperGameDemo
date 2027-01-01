using System;

namespace Roaming
{
    /// <summary>
    /// Smoothing whose result does not depend on the frame rate: every function is the exact solution over the
    /// elapsed time, with the target taken to move in a straight line since the last call.
    /// </summary>
    public static class Smooth
    {
        /// <summary>Value that follows a moving target with a fixed time constant 1/rate.</summary>
        public static float Follow(float value,float before,float now,float rate,float dt)
        {
            if(dt<=0)return value;
            float drift=(now-before)/dt,lag=drift/rate;
            return now-(lag+(before-value-lag)*(float)Math.Exp(-rate*dt));
        }
        public static float Angle(float a){a%=360;return a>180?a-360:a<-180?a+360:a;}
        /// <summary>The same for headings; returns how far the follower trails, limited to maxLag.</summary>
        public static float Trail(float lag,float before,float now,float rate,float maxLag,float dt)
        {
            if(dt<=0)return lag;
            float turn=Angle(now-before);
            float left=-Follow(-lag,0,turn,rate,dt)+turn;
            return Math.Max(-maxLag,Math.Min(maxLag,left));
        }
        /// <summary>Damped oscillator x''=push-k*x-c*x' with constant push during dt (underdamped only).</summary>
        public static void Spring(ref float x,ref float v,float push,float k,float c,float dt)
        {
            float rest=push/k,h=c*.5f,w=(float)Math.Sqrt(Math.Max(.01f,k-h*h));
            float y=x-rest,b=(v+h*y)/w,e=(float)Math.Exp(-h*dt),cos=(float)Math.Cos(w*dt),sin=(float)Math.Sin(w*dt);
            x=rest+e*(y*cos+b*sin);
            v=e*(-h*(y*cos+b*sin)+w*(b*cos-y*sin));
        }
        /// <summary>Steering travel in -1..1 after dt; slower on the way in at speed, quick back to the centre.</summary>
        public static float Steer(float state,float want,float kph,float dt)
        {
            float t=Math.Max(0,Math.Min(1,kph/DriveTuning.Steering.FastKph));
            float rate=DriveTuning.Steering.InSlow+(DriveTuning.Steering.InFast-DriveTuning.Steering.InSlow)*t;
            if(Math.Abs(want)<Math.Abs(state)||want*state<0)rate=DriveTuning.Steering.Out;
            float d=want-state,m=rate*dt;
            return Math.Abs(d)<=m?want:state+Math.Sign(d)*m;
        }
    }

    /// <summary>What happens when the vehicle meets a person. All numbers come from DriveTuning.Hit.</summary>
    public static class Collide
    {
        public enum Level{None,Nudge,Stagger,Kill}
        public struct Touching
        {
            public bool overlap;
            public float nx,nz;      // away from the car, in car space
            public float depth;      // distance to move along n until the person is free
            public float speed;      // effective impact speed
        }
        /// <summary>
        /// Person as a circle against the car's footprint. px,pz relative to the footprint centre; ux,uz velocity of the person
        /// relative to the car at that place. The side comes from where the person entered, so a bumper hit stays a bumper hit.
        /// </summary>
        public static Touching Test(float px,float pz,float ux,float uz,float halfX,float halfZ)
        {
            var t=new Touching();
            float hx=halfX+DriveTuning.Hit.PersonRadius,hz=halfZ+DriveTuning.Hit.PersonRadius;
            if(Math.Abs(px)>=hx||Math.Abs(pz)>=hz)return t;
            t.overlap=true;
            bool side;int sx=px<0?-1:1,sz=pz<0?-1:1;
            float u=(float)Math.Sqrt(ux*ux+uz*uz);
            if(u<.25f)side=hx-Math.Abs(px)<hz-Math.Abs(pz);
            else
            {
                if(Math.Abs(ux)>.02f)sx=ux>0?-1:1;
                if(Math.Abs(uz)>.02f)sz=uz>0?-1:1;
                float ax=(hx-sx*px)/Math.Max(.0001f,Math.Abs(ux)),az=(hz-sz*pz)/Math.Max(.0001f,Math.Abs(uz));
                side=ax<az;
            }
            t.nx=side?sx:0;t.nz=side?0:sz;
            t.depth=side?hx-sx*px:hz-sz*pz;
            float closing=Math.Max(0,-(ux*t.nx+uz*t.nz)),along=side?uz:ux;
            float graze=along*DriveTuning.Hit.Graze;
            t.speed=(float)Math.Sqrt(closing*closing+graze*graze);
            return t;
        }
        /// <summary>Speed change of the person: the lighter the vehicle, the weaker the same speed hits.</summary>
        public static float Effective(float speed,float mass)=>speed*mass/(mass+DriveTuning.Hit.PersonMass);
        public static Level Judge(float speed)
            =>speed<DriveTuning.Hit.Ignore?Level.None:speed<DriveTuning.Hit.Stagger?Level.Nudge:speed<DriveTuning.Hit.Lethal?Level.Stagger:Level.Kill;
        public static float Damage(float speed)
        {
            if(speed<DriveTuning.Hit.Stagger)return 0;
            float t=Math.Min(1,(speed-DriveTuning.Hit.Stagger)/(DriveTuning.Hit.Lethal-DriveTuning.Hit.Stagger));
            return DriveTuning.Hit.DamageLow+(DriveTuning.Hit.DamageHigh-DriveTuning.Hit.DamageLow)*(float)Math.Pow(t,DriveTuning.Hit.DamageCurve);
        }
        /// <summary>Forward and upward speed of the body. Faster cars lift it over the bonnet instead of pushing it farther.</summary>
        public static void Throw(float speed,out float forward,out float up)
        {
            forward=Math.Min(DriveTuning.Hit.ThrowMax,speed*DriveTuning.Hit.ThrowGain);
            up=Math.Min(DriveTuning.Hit.LiftMax,DriveTuning.Hit.LiftMin+speed*DriveTuning.Hit.LiftGain);
            if(speed>DriveTuning.Hit.ThrowMax)up=Math.Min(DriveTuning.Hit.RollMax,up+(speed-DriveTuning.Hit.ThrowMax)*DriveTuning.Hit.RollGain);
        }
        /// <summary>Share of the vehicle's speed that remains.</summary>
        public static float Keep(float mass)=>1-Math.Min(DriveTuning.Hit.SlowMax,DriveTuning.Hit.PersonMass/(mass+DriveTuning.Hit.PersonMass));
    }

    /// <summary>Counts one contact once: a second hit needs a gap and the cooldown.</summary>
    public struct ContactGate
    {
        float last,hurt;bool any,struck;
        public bool Overlapping(float time)=>any&&time-last<DriveTuning.Hit.Separate;
        /// <summary>Call in every physics step that overlaps. True only when this is a new impact.</summary>
        public bool Enter(float time)
        {
            bool fresh=!Overlapping(time)&&(!struck||time-hurt>=DriveTuning.Hit.Cooldown);
            last=time;any=true;
            return fresh;
        }
        public void Hurt(float time){hurt=time;struck=true;}
    }

    /// <summary>Loudness and pitch of the three engine loops for the current revs.</summary>
    public static class EngineMix
    {
        /// <summary>Equal-power crossfade, so the sum never dips between two loops. rev: 0 idle .. 1 limiter.</summary>
        public static void Weights(float rev,out float idle,out float low,out float high)
        {
            rev=Math.Max(0,Math.Min(1,rev));idle=high=0;
            float peak=DriveTuning.Sound.LowPeak;
            double a=rev<peak?rev/peak:(rev-peak)/(1-peak);
            a=a*a*(3-2*a)*Math.PI/2;
            if(rev<peak){idle=(float)Math.Cos(a);low=(float)Math.Sin(a);}
            else{low=(float)Math.Cos(a);high=(float)Math.Sin(a);}
        }
        public static float Rev(float rpm)=>Math.Max(0,Math.Min(1,(rpm-Powertrain.Idle)/(Powertrain.Redline-Powertrain.Idle)));
        /// <summary>The note the engine should have at these revs, the same for all three loops, so that they stay in tune.</summary>
        public static float Note(int model,float rpm)
        {
            var e=DriveTuning.Sound.Engines[model];
            return e[0]*(float)Math.Pow(Math.Max(.3f,rpm/Powertrain.Idle),e[3]);
        }
        /// <summary>loop: 0 idle, 1 low, 2 high.</summary>
        public static float Pitch(int model,int loop,float rpm,float load)
            =>Math.Max(DriveTuning.Sound.PitchMin,Math.Min(DriveTuning.Sound.PitchMax,Note(model,rpm)/DriveTuning.Sound.Engines[model][loop]))
                *(1+DriveTuning.Sound.LoadPitch*(load-.5f));
        /// <summary>Throttle opens the engine up; on a closed throttle it only hums.</summary>
        public static float Volume(float rev,float load)
            =>DriveTuning.Sound.Engine*(DriveTuning.Sound.OffThrottle+(1-DriveTuning.Sound.OffThrottle)*load)*(.72f+.28f*rev);
    }
}
