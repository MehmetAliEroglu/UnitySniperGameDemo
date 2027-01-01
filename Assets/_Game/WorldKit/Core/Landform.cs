using System;
using System.Numerics;

namespace Kit
{
    public enum Form { Mountain, Ridge, Hill, Plateau, Valley, Basin, Crater, Plain, Cliff, Dunes }

    /// A piece of landscape that is placed like an object. Heights are metres above the plain.
    public struct Landform
    {
        public Form kind;
        public float x, z, yaw;        // degrees, clockwise from north
        public float a, b, h;          // half width, half length, height (or depth)
        public float rough;            // 0 smooth .. 1 rugged
        public int seed;

        public float Reach => MathF.Max(a, b)*1.45f;

        /// Changes ground height `y` at a point. Plains and plateaus need the height they start from.
        public float Apply(float y, float px, float pz)
        {
            float dx = px-x, dz = pz-z, reach = Reach;
            if (dx*dx+dz*dz > reach*reach) return y;
            float t = yaw*MathF.PI/180, c = MathF.Cos(t), s = MathF.Sin(t);
            float u = (dx*c-dz*s)/a, v = (dx*s+dz*c)/b;          // local axes in half sizes
            float big = MathF.Max(4, MathF.Min(a, b)), q = 1/big;
            float lx = u*a, lz = v*b;
            // A slowly wandering outline keeps every form from looking like a stamped ellipse.
            float wander = Maths.Fractal(lx*q*1.5f, lz*q*1.5f, seed, 3);
            float r = MathF.Sqrt(u*u+v*v);
            float e = r*(1+wander*(.20f+.28f*rough));
            switch (kind)
            {
                case Form.Hill:
                {
                    float k = 1-e; if (k <= 0) return y;
                    float top = Maths.Smooth(k*1.02f);
                    return y+h*top*(1+.16f*rough*Maths.Fractal(lx*q*3.1f, lz*q*3.1f, seed+5, 4));
                }
                case Form.Mountain:
                {
                    float k = 1-e; if (k <= 0) return y;
                    // Spurs run down from the summit; gullies cut between them and deepen downhill.
                    float w = Maths.Noise(lx*q*1.1f+7, lz*q*1.1f, seed+3)*.55f;
                    float crest = Maths.Ridged(lx*q*1.35f+w, lz*q*1.35f-w, seed+11, 6);
                    float body = MathF.Pow(k, 1.55f)*.72f+.28f*Maths.Smooth(k);
                    float cut = Maths.Mix(1, .42f+.86f*crest, (.45f+.55f*rough)*Maths.Smooth(k*5)*(1-.45f*k*k));
                    float scree = .035f*rough*Maths.Fractal(lx*q*9, lz*q*9, seed+23, 3)*Maths.Smooth(k*4);
                    return y+h*(body*cut+scree);
                }
                case Form.Ridge:
                {
                    // The crest line meanders, dips into saddles and runs out at both ends.
                    float bend = Maths.Fractal(v*1.9f, 3.1f, seed+2, 2)*.55f;
                    float side = MathF.Abs(u-bend), end = 1-MathF.Abs(v); if (end <= 0) return y;
                    float wide = .30f+.70f*Maths.Smooth(end*2.2f);
                    float k = 1-side/wide*(1+wander*.35f); if (k <= 0) return y;
                    float saddle = .78f+.34f*Maths.Noise(v*3.6f, 8.4f, seed+4);
                    float crest = Maths.Ridged(lx*q*1.6f, lz*q*1.6f, seed+11, 5);
                    float cut = Maths.Mix(1, .48f+.80f*crest, (.35f+.55f*rough)*Maths.Smooth(k*4)*(1-.5f*k));
                    return y+h*saddle*Maths.Smooth(end*3)*MathF.Pow(k, 1.35f)*cut;
                }
                case Form.Plateau:
                {
                    float k = 1-e; if (k <= 0) return y;
                    float wall = Maths.Mix(.42f, .16f, rough), rise = Maths.Ease(0, wall, k);
                    float terrace = .5f+.5f*Maths.Smooth((k-wall*.45f)/(wall*.25f));
                    float shape = rise*Maths.Mix(1, terrace, rough*.55f*(1-rise));
                    return y+h*shape+h*.03f*rise*Maths.Fractal(lx*q*2.4f, lz*q*2.4f, seed+6, 3);
                }
                case Form.Cliff:
                {
                    // Rises gently from the south and breaks off on the north side.
                    float end = 1-MathF.Abs(u); if (end <= 0 || v < -1.2f) return y;
                    float line = .55f+Maths.Fractal(u*2.6f, 1.7f, seed, 4)*.24f*(.5f+rough);
                    float ramp = Maths.Ease(-1, .25f, v), drop = 1-Maths.Ease(line, line+.10f+.12f*(1-rough), v);
                    float face = .05f*rough*Maths.Ridged(lx*q*5, lz*q*5, seed+9, 3)*ramp*drop;
                    return y+h*(ramp*drop+face)*Maths.Smooth(end*3);
                }
                case Form.Valley:
                {
                    float bend = Maths.Fractal(v*1.7f, 5.2f, seed, 2)*.5f;
                    float side = MathF.Abs(u-bend), end = 1-MathF.Abs(v); if (end <= 0) return y;
                    float k = 1-side; if (k <= 0) return y;
                    float floor = Maths.Ease(0, .72f, k);
                    return y-h*floor*Maths.Smooth(end*2.4f)*(1+.10f*rough*Maths.Fractal(lx*q*3, lz*q*3, seed+6, 3));
                }
                case Form.Basin:
                {
                    float k = 1-e; if (k <= 0) return y;
                    return y-h*Maths.Ease(0, .55f, k);
                }
                case Form.Crater:
                {
                    if (r > 1.45f) return y;
                    float w = 1+.14f*Maths.Noise(u*2.1f, v*2.1f, seed), k = r*w;
                    float bowl = k < 1 ? -h*(1-k*k)*(1-.25f*k) : 0;
                    float rim = h*.30f*MathF.Exp(-(k-1)*(k-1)*26);
                    return y+bowl+rim*(1+.5f*Maths.Noise(u*5, v*5, seed+2))*(1-Maths.Ease(1.25f, 1.45f, r));
                }
                case Form.Plain:
                {
                    float k = 1-r; if (k <= 0) return y;
                    return Maths.Mix(y, h, Maths.Ease(0, .38f, k));
                }
                case Form.Dunes:
                {
                    float k = 1-e; if (k <= 0) return y;
                    float f = lz/big*5.5f+Maths.Fractal(lx*q*1.2f, lz*q*1.2f, seed+1, 2)*2.4f, p = f-MathF.Floor(f);
                    float wave = p < .72f ? Maths.Smooth(p/.72f) : Maths.Smooth((1-p)/.28f);
                    return y+h*wave*Maths.Smooth(k*2.5f)*(.7f+.6f*Maths.Noise(lx*q*2, lz*q*2, seed+8));
                }
            }
            return y;
        }
    }
}
