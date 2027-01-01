using System.Collections.Generic;
using System.Numerics;

namespace Kit
{
    public enum LineKind { Asphalt, Narrow, Highway, Town, Dirt, Path, Rail, River, Trench, StoneWall, GuardRail, Fence, Wire, Sandbags, PowerLine }
    public enum Family { Road, Rail, River, Trench, Follower }

    /// What a line looks like in cross-section. Offsets are metres from the centre line, to the right.
    public sealed class LineStyle
    {
        public struct Edge
        {
            public float o, y, dig;      // offset, height above the line, share of the trench depth
            public string skin; public Vector3 tint;
            public Edge(float offset, float height, string layer, float shade = 1, float deep = 0) { o = offset; y = height; dig = deep; skin = layer; tint = new Vector3(shade); }
            public Edge Tint(float r, float g, float b) { tint = new Vector3(r, g, b); return this; }
        }
        public string title;
        public Family family;
        public float half;               // half width of the surface
        public int rank;                 // the higher one keeps its height at a junction
        public Edge[] surface;           // left to right; an edge's skin covers the strip that starts at it
        public Edge[] border;            // outwards from the surface edge, used on both sides and around corners
        public float corner = 4;         // extra length of every arm at a junction
        public float mask, grade = .14f; // painted under the line; steepest slope
        public float depth;              // trench and river bed
        public bool lanes, centre, median, stop;
        // Followers: a repeated model or a swept profile that hugs the ground
        public string module; public float pitch = 1; public bool upright;
        public Edge[] wall;

        public float Outer { get { float o = half; if (border != null) foreach (var b in border) o = System.Math.Max(o, half+b.o); return o; } }

        static Edge E(float o, float y, string skin, float shade = 1, float deep = 0) => new Edge(o, y, skin, shade, deep);
        static readonly Dictionary<(LineKind, int), LineStyle> made = new Dictionary<(LineKind, int), LineStyle>();
        public static LineStyle Of(LineKind kind, float cell = 3)
        {
            var key = (kind, (int)(cell*100));
            lock (made) { if (!made.TryGetValue(key, out var s)) made[key] = s = Make(kind, cell); return s; }
        }
        static LineStyle Make(LineKind kind, float cell)
        {
            switch (kind)
            {
                case LineKind.Asphalt: return new LineStyle { title = "Asfalt yol", family = Family.Road, half = 3.4f, rank = 50, mask = .42f, lanes = true, centre = true, stop = true,
                    surface = new[]{E(-3.4f,0,"Asphalt"),E(0,.05f,"Asphalt"),E(3.4f,0,"Asphalt")},
                    border = new[]{E(0,0,"Gravel",.9f),E(.9f,-.05f,"Gravel",.72f),E(1.9f,-.42f,"Gravel",.6f)} };
                case LineKind.Narrow: return new LineStyle { title = "Dar asfalt", family = Family.Road, half = 2.2f, rank = 40, mask = .42f, corner = 3, grade = .17f,
                    surface = new[]{E(-2.2f,0,"Asphalt",.94f),E(0,.03f,"Asphalt",.94f),E(2.2f,0,"Asphalt")},
                    border = new[]{E(0,0,"Gravel",.85f),E(.6f,-.05f,"Gravel",.7f),E(1.6f,-.42f,"Gravel",.6f)} };
                case LineKind.Highway: return new LineStyle { title = "Dört şeritli yol", family = Family.Road, half = 7.6f, rank = 60, mask = .42f, lanes = true, median = true, stop = true, corner = 6, grade = .08f,
                    surface = new[]{E(-7.6f,0,"Asphalt"),E(-.6f,.07f,"Asphalt"),E(.6f,.07f,"Asphalt"),E(7.6f,0,"Asphalt")},
                    border = new[]{E(0,0,"Gravel",.9f),E(1.2f,-.06f,"Gravel",.72f),E(2.4f,-.5f,"Gravel",.6f)} };
                case LineKind.Town: return new LineStyle { title = "Parke kasaba yolu", family = Family.Road, half = 2.9f, rank = 45, mask = .42f, corner = 2.5f,
                    surface = new[]{E(-2.9f,0,"Cobble"),E(0,.05f,"Cobble"),E(2.9f,0,"Cobble")},
                    border = new[]{E(0,0,"Concrete",.8f),E(.02f,.13f,"Concrete",.95f),E(.20f,.14f,"StoneBlock",.9f),E(1.6f,.17f,"Concrete",.75f),E(1.62f,-.4f,"Concrete",.6f)} };
                case LineKind.Dirt: return new LineStyle { title = "Toprak yol", family = Family.Road, half = 2.3f, rank = 30, mask = .5f, corner = 2.5f, grade = .2f,
                    surface = new[]{E(-2.3f,.02f,"DirtRoad",.92f),E(-1.25f,-.05f,"DirtRoad",.84f),E(-.75f,-.045f,"DirtRoad",.95f),E(-.35f,.05f,"DryGrass",.9f),E(.35f,.05f,"DirtRoad",.95f),E(.75f,-.045f,"DirtRoad",.84f),E(1.25f,-.05f,"DirtRoad",.92f),E(2.3f,.02f,"DirtRoad")},
                    border = new[]{E(0,.02f,"DirtRoad",.9f),E(.7f,-.05f,"Soil",.9f),E(1.6f,-.4f,"Soil",.8f)} };
                case LineKind.Path: return new LineStyle { title = "Patika", family = Family.Road, half = .7f, rank = 10, mask = .44f, corner = .8f, grade = .34f,
                    surface = new[]{E(-.7f,0,"DirtRoad",.95f),E(0,-.03f,"DirtRoad",.95f),E(.7f,0,"DirtRoad")},
                    border = new[]{E(0,0,"DirtRoad",.9f),E(.35f,-.03f,"Soil",.9f),E(.9f,-.32f,"Soil",.8f)} };
                case LineKind.Rail: return new LineStyle { title = "Demiryolu", family = Family.Rail, half = 1.5f, rank = 55, mask = .42f, corner = 2, grade = .05f,
                    surface = new[]{E(-1.5f,.18f,"Gravel",.72f),E(1.5f,.18f,"Gravel",.72f)},
                    border = new[]{E(0,.18f,"Gravel",.68f),E(1.1f,-.42f,"Gravel",.6f)} };
                case LineKind.River: return new LineStyle { title = "Nehir", family = Family.River, half = 5, rank = 5, depth = 1.5f };
                case LineKind.Trench:
                {
                    // Wide enough to hide the split cells of the ground beside the pit; never folds back over the parapet.
                    float rim = System.Math.Max(2.4f, cell*1.45f*2+.3f);
                    return new LineStyle { title = "Siper", family = Family.Trench, half = .8f, rank = 20, depth = 1.1f, corner = .5f, grade = .4f,
                        surface = new[]{E(-.8f,0,"WoodPlank",.7f),E(.8f,0,"WoodPlank",.7f)},
                        border = new[]{E(0,0,"WoodPlank",.62f),E(.06f,.16f,"WoodPlank",.8f,1),E(.14f,.18f,"Soil",.95f,1),E(.75f,.26f,"Soil",1,1),E(1.5f,.20f,"Soil",.95f,1),E(rim,.04f,"Soil",.9f,1),E(rim+1.4f,-.55f,"Soil",.8f,1)} };
                }
                case LineKind.StoneWall: return new LineStyle { title = "Taş duvar", family = Family.Follower, half = .28f,
                    wall = new[]{E(-.30f,-.6f,"StoneBlock",.8f),E(-.26f,.95f,"StoneBlock",.95f),E(-.34f,.95f,"Concrete",.7f),E(-.34f,1.08f,"Concrete",.85f),E(.34f,1.08f,"Concrete",.7f),E(.34f,.95f,"StoneBlock",.8f),E(.26f,.95f,"StoneBlock",.8f),E(.30f,-.6f,"StoneBlock")} };
                case LineKind.GuardRail: return new LineStyle { title = "Çelik bariyer", family = Family.Follower, half = .1f, module = "RailPost", pitch = 2, upright = true,
                    wall = new[]{E(.04f,.46f,"MetalPainted",.74f),E(.10f,.50f,"MetalPainted",.8f),E(.10f,.56f,"MetalPainted",.66f),E(.05f,.62f,"MetalPainted",.8f),E(.10f,.68f,"MetalPainted",.8f),E(.10f,.74f,"MetalPainted",.74f),E(.04f,.78f,"MetalPainted",.6f),E(.03f,.78f,"MetalPainted",.5f),E(.03f,.46f,"MetalPainted",.5f),E(.04f,.46f,"MetalPainted")} };
                case LineKind.Fence: return new LineStyle { title = "Ahşap çit", family = Family.Follower, module = "Paling", pitch = 2.8f, half = .1f };
                case LineKind.Wire: return new LineStyle { title = "Dikenli tel", family = Family.Follower, module = "Wire", pitch = 3, half = .5f };
                case LineKind.Sandbags: return new LineStyle { title = "Kum torbası hattı", family = Family.Follower, module = "Sandbags", pitch = 2.4f, half = .4f };
                default: return new LineStyle { title = "Elektrik hattı", family = Family.Follower, module = "Pylon", pitch = 32, upright = true, half = .2f };
            }
        }
        // Texture slice and metres per tile. Must agree with ArtSource/LivingWorld/layers.py; the test checks it.
        public static readonly Dictionary<string, (int slice, float tile)> Skins = new Dictionary<string, (int, float)>
        {
            ["Grass"]=(0,2.4f),["DryGrass"]=(1,2.4f),["Soil"]=(4,2.2f),["Mud"]=(5,2.4f),["Gravel"]=(6,2),["Cobble"]=(10,2.4f),["Asphalt"]=(11,3),["DirtRoad"]=(12,2.6f),
            ["StoneBlock"]=(18,3),["Concrete"]=(19,4),["WoodPlank"]=(20,2),["WoodBeam"]=(22,1.2f),["MetalPainted"]=(26,1.6f),["MetalRust"]=(27,1.6f),["Paint"]=(31,2),["Plain"]=(32,1)
        };
    }

    /// Plain vertex lists. Winding follows Unity (clockwise seen from outside), y is up.
    public sealed class Shape
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>(), code = new List<Vector2>();
        public readonly List<Vector4> tint = new List<Vector4>();
        public readonly List<int> t = new List<int>();
        public int Add(Vector3 p, Vector3 normal, Vector2 q, string skin, Vector3 shade, float ao = 1)
        {
            var k = LineStyle.Skins[skin];
            v.Add(p); n.Add(normal); uv.Add(q/k.tile); code.Add(new Vector2((k.slice+.5f)/64, .5f)); tint.Add(new Vector4(shade, ao));
            return v.Count-1;
        }
        public void Tri(int a, int b, int c)
        {
            if (Vector3.Cross(v[b]-v[a], v[c]-v[a]).LengthSquared() < 1e-12f) return;
            t.Add(a); t.Add(b); t.Add(c);
        }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
        /// Flat face, corners clockwise seen from outside.
        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string skin, Vector3 shade, float ao = 1)
        {
            var m = Vector3.Cross(b-a, c-a); if (m.LengthSquared() < 1e-12f) return; m = Vector3.Normalize(m);
            float w = Vector3.Distance(a, d), h = Vector3.Distance(a, b);
            Quad(Add(a, m, Vector2.Zero, skin, shade, ao), Add(b, m, new Vector2(0, h), skin, shade, ao), Add(c, m, new Vector2(w, h), skin, shade, ao), Add(d, m, new Vector2(w, 0), skin, shade, ao));
        }
        public void Box(Vector3 mid, Vector3 x, Vector3 y, Vector3 z, string skin, Vector3 shade)
        {
            // x, y, z are half axes of a right-handed-in-Unity (x right, y up, z forward) frame.
            void Side(Vector3 o, Vector3 up, Vector3 right) => Face(mid+o-right-up, mid+o-right+up, mid+o+right+up, mid+o+right-up, skin, shade);
            Side(z, y, -x); Side(-z, y, x); Side(x, y, z); Side(-x, y, -z); Side(y, z, x); Side(-y, -z, x);
        }
    }
}
