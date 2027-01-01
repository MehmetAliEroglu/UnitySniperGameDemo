namespace Roaming
{
    /// <summary>
    /// Every adjustable number of the vehicle camera, steering, people impacts and sound, in one place.
    /// Speeds are m/s (km/h / 3.6), angles degrees, times seconds unless a name says otherwise.
    /// </summary>
    public static class DriveTuning
    {
        public static class View
        {
            // The slider "Araç kamera hassasiyeti" multiplies raw mouse movement; on foot the default is 2.
            public const float Default=1f,Min=.1f,Max=4f;
            public const float PadRate=85;              // right stick, degrees per second at sensitivity 1
            public const float MouseSmooth=32;          // 1/s; 32 is about 30 ms, enough to remove stepping and not felt as delay
            public const float ChaseFollow=8.5f;        // 1/s; how quickly the outside camera turns behind the car
            public const float ChaseMaxLag=9;           // the camera never trails the car by more than this
            public const float CabinFollow=13;          // the driver's head against the cabin
            public const float CabinMaxLag=4;
            public const float AimFollow=20;            // softens bumps of the outside camera
            public const float BoomOut=4.5f;            // camera distance recovers after an obstacle
            public const float IdleBeforeReturn=.9f;    // seconds without looking around before the view returns
            public const float ReturnRate=2.2f,ReturnKph=12;
        }
        public static class Steering
        {
            public const float InSlow=2.0f,InFast=1.15f; // steering travel per second while parking / at FastKph
            public const float Out=3.0f;                 // back to the centre
            public const float FastKph=100;
            public const float Falloff=.00080f,FalloffCompact=.00088f; // angle = lock / (1 + kph² * falloff)
            public const float WheelRate=85,WheelRateCompact=105;      // degrees per second at the front wheels
        }
        /// <summary>Running into people. Below Stagger they are only pushed, from Lethal on they die.</summary>
        public static class Hit
        {
            public const float Ignore=.4f;               // slower contact is no impact at all
            public const float Stagger=3.0f;             // 11 km/h
            public const float Lethal=9.5f;              // 34 km/h
            public const float DamageLow=12,DamageHigh=78,DamageCurve=1.25f; // at Stagger and just below Lethal; soldiers have 100
            public const float Graze=.28f;               // share of the speed along the side panels that counts as impact
            public const float PersonMass=75;            // with the vehicle mass this weakens motorcycle and ATV impacts
            public const float PersonRadius=.28f,PersonHeight=1.7f;
            public const float Cooldown=.9f;             // the same person can not be hurt again sooner
            public const float Separate=.35f;            // and only after having been free of the car this long
            public const float StaggerTime=1.15f;
            public const float Aside=.38f,AsideMin=1.3f; // sideways push as a share of the speed, and at least this
            // Throw
            public const float ThrowMax=13;              // forward speed cap: nobody flies farther than about 28 m
            public const float ThrowGain=1.06f;
            public const float LiftMin=.7f,LiftGain=.15f,LiftMax=3,RollMax=5.5f,RollGain=.28f; // Roll*: over the bonnet above ThrowMax
            public const float PartMax=18;               // no limb moves faster than this
            public const float SlowMax=.05f;             // largest share of its speed the car loses to one person
            public const float LightObject=12;           // kg; a dropped rifle or a can does not damage the car
        }
        /// <summary>Damage to the vehicle from walls, trees and other vehicles (unchanged values).</summary>
        public static class Crash
        {
            public const float MinSpeed=3.6f,Damage=13,Cooldown=.32f;
        }
        public static class Sound
        {
            public const float Near=5,Far=170;           // full volume inside Near, silent beyond Far
            public const float CabinCutoff=1250,CabinCutoffOpen=7500,OutsideCutoff=20000; // low pass; Open = ATV and motorcycle
            public const float CabinVolume=.72f,CabinBlend=.25f;
            public const float FadeRate=14;              // 1/s for engine volume and pitch
            public const float LowPeak=.24f;             // share of the rev range where the low loop is alone
            public const float PitchMin=.5f,PitchMax=2.2f;   // safety only
            public const float Engine=.52f,OffThrottle=.55f,LoadPitch=.035f;
            public const float Brake=.42f,BrakeFromKph=6,BrakeFullKph=45;
            public const float StartOff=.34f;            // ignition and switching off, against the loops
            public const float Impact=.6f;
            // Firing frequency (Hz) measured in the idle, low and high loop, and how steeply the note climbs with the revs
            // (1 = exactly with the revs; less keeps the high loop from sounding like a toy). Order as in Spec.All.
            public static readonly float[][] Engines={
                new[]{49.4f,106.3f,110.8f,.74f},   // Ranger: petrol V6
                new[]{63.0f,84.3f,109.9f,.55f},   // Titan: V8
                new[]{25.6f,72.9f,104.9f,.95f},    // Nomad: four-cylinder diesel
                new[]{11.2f,35.6f,49.0f,.95f},     // Vortex: single-cylinder quad
                new[]{19.3f,45.0f,60.0f,.88f}};  // Falcon: single-cylinder enduro
        }
    }
}
