using System;

namespace Roaming
{
    /// <summary>
    /// Engine, clutch, gearbox and brake logic without any UnityEngine dependency, so the same code
    /// that runs in FixedUpdate is measured by ArtSource/Drive2/Checks.
    /// </summary>
    public sealed class Powertrain
    {
        public const float Idle=850,Redline=6480,ShiftTime=.19f;
        readonly Spec spec;
        public int Gear=1;
        public bool Manual;
        public float RPM,Load;
        public float Change,Hold;
        public bool Shifted;      // true for the step in which a gear was selected
        public Powertrain(Spec s){spec=s;}

        public struct Input
        {
            public float dt,forward,throttle,wheelRpm,health;
            public bool powered,active;
        }
        public struct Output
        {
            public float torque;      // Nm at the wheels, all driven wheels together, signed
            public float brake;       // 0..1 foot brake
            public float engineBrake; // Nm at the wheels, unsigned
        }

        public bool Shift(int g,float forward)
        {
            if(Change>0||g==Gear||g>6||g==0||g< -1)return false;
            if(g<0&&forward>1||g>0&&forward< -1)return false;
            // Money shift protection: never select a gear that would exceed the limiter.
            if(g>0&&g<Gear&&spec.Rev(Math.Abs(forward)*3.6f,g)>Redline)return false;
            Gear=g;Change=ShiftTime;Hold=.62f;Shifted=true;return true;
        }

        public Output Step(Input a)
        {
            var o=new Output();
            Shifted=false;
            Change=Math.Max(0,Change-a.dt);Hold=Math.Max(0,Hold-a.dt);
            float speed=Math.Abs(a.forward)*3.6f;
            float want=a.active?Math.Max(-1,Math.Min(1,a.throttle)):0;
            if(!Manual&&speed<2.3f&&Math.Abs(want)>.09f)
            {
                int g=want<0?-1:1;
                if(g!=Math.Sign(Gear))Shift(g,a.forward);
            }
            int dir=Math.Sign(Gear);
            float gas=Math.Max(0,want*dir);
            o.brake=a.active?Math.Max(0,-want*dir):0;
            // Pressing against the direction of travel is always the brake pedal.
            if(want*a.forward< -.2f){o.brake=Math.Abs(want);gas=0;}
            float road=spec.Rev(speed,Gear);
            // The clutch slips from launch until the road speed catches the engine.
            float launch=a.powered?Idle+gas*1450:0;
            float target=a.powered?Math.Min(Redline+120,Math.Max(launch,Math.Max(road,a.wheelRpm*.35f+road*.65f))):road*(speed>4&&dir>0?1:0);
            if(Change>0&&a.powered)target=Math.Max(Idle,Math.Min(target,RPM-1500*a.dt/ShiftTime));
            RPM+=Math.Max(-a.dt*7200,Math.Min(a.dt*8800,target-RPM));
            if(a.powered&&!Manual&&Gear>0&&Change<=0&&Hold<=0)
            {
                float up=3350+gas*2350;                       // light throttle shifts early
                float down=Math.Max(1350,up*.36f+gas*560);
                if(road>up&&Gear<6)Shift(Gear+1,a.forward);
                else if(Gear>1&&road<down&&spec.Rev(speed,Gear-1)<up*.93f)Shift(Gear-1,a.forward);
            }
            bool cut=!a.powered||Change>0||road>Redline||speed>=(Gear<0?33:spec.max);
            Load=cut?0:gas;
            float health=Math.Max(0,Math.Min(1,a.health/65));
            float ratio=spec.Ratio(Gear);
            o.torque=cut?0:spec.motor*Spec.Curve(RPM)*ratio*gas*dir*.89f*(.31f+.69f*health);
            // Closed throttle: pumping losses grow with revs and gear reduction.
            if(gas<.02f&&a.powered&&Change<=0&&speed>3)
                o.engineBrake=spec.motor*(.045f+.13f*RPM/6000f)*ratio;
            if(speed>spec.max+1)o.engineBrake+=spec.mass*spec.radius*Math.Min(4,(speed-spec.max)*.6f);
            return o;
        }
    }

    public static class Grip
    {
        static float Ramp(float a,float b,float x)=>Math.Max(0,Math.Min(1,(x-a)/(b-a)));
        /// <summary>ABS releases the brake while the tyre is past its peak slip.</summary>
        public static float Abs(float slip,float kph)=>kph>9?1-.86f*Ramp(.22f,.50f,Math.Abs(slip)):1;
        /// <summary>Traction control reduces engine torque on a spinning wheel.</summary>
        public static float Tcs(float slip)=>1-.88f*Ramp(.16f,.52f,Math.Abs(slip));
        /// <summary>Per-wheel smoothing for ABS and TCS; without it the controller flips between on and off every physics step.</summary>
        public static float Follow(float state,float target,float dt)=>state+(target-state)*(1-(float)Math.Exp(-dt*11));
        /// <summary>
        /// Largest drive torque a loaded tyre can use, with 18 % left for wheelspin. Slip control alone reacts one physics
        /// step late, which lets a light wheel spin up to full speed and lose all traction.
        /// </summary>
        public static float Carry(float torque,float load,float mu,float radius)
        {
            float limit=load*mu*radius*1.18f;
            return Math.Max(-limit,Math.Min(limit,torque));
        }
        /// <summary>Usable friction coefficient of a surface for the current weather and tyre state.</summary>
        public static float Mu(Road type,float wet,bool flat)
            =>Spec.Friction[(int)type]*(flat?.38f:1)*(type==Road.Asphalt||type==Road.Rock?1-.24f*wet:1-.12f*wet);
        /// <summary>Linear damping used on the Rigidbody.</summary>
        public static float Damping(Spec s)=>s.bike?.018f:.037f;
        /// <summary>Aerodynamic drag in newtons at a speed in m/s.</summary>
        public static float Air(Spec s,float mps)=>mps*mps*(s.bike?.21f:s.compact?.24f:.52f);
        /// <summary>Front wheel angle for a steering input in -1..1; large at parking speed, calm at top speed.</summary>
        public static float Steer(Spec s,float turn,float kph)=>turn*s.steer/(1+kph*kph*(s.compact?DriveTuning.Steering.FalloffCompact:DriveTuning.Steering.Falloff));
        /// <summary>Lean angle in degrees the tyre can carry; the bike never leans past the grip of its surface.</summary>
        public static float Lean(float turn,float mps,float mu)
        {
            float limit=(float)(Math.Atan(Math.Min(.95f,mu*.80f))*57.29578);
            return turn*Math.Min(43,limit)*Ramp(1.2f,8.5f,Math.Abs(mps));
        }
        /// <summary>Coordinated steering: the bar angle that produces exactly the turn the lean asks for.</summary>
        public static float BikeSteer(Spec s,float turn,float lean,float mps,float wheelbase)
        {
            float v=Math.Max(1,Math.Abs(mps));
            float need=(float)(Math.Atan(wheelbase*9.81*Math.Tan(Math.Abs(lean)/57.29578)/(v*v))*57.29578);
            float low=Math.Abs(turn)*s.steer;
            float t=Ramp(2.5f,6.5f,v);
            float angle=low*(1-t)+Math.Min(low,need)*t;
            return Math.Sign(Math.Abs(turn)>.001f?turn:lean)*angle;
        }
    }
}
