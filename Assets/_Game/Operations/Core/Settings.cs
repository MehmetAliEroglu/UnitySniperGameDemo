using System;
using System.Globalization;
using System.Text;

namespace Operations
{
    public enum StreamId { TerrainSeed, BiomeSeed, RoadSeed, BuildingSeed, VegetationSeed, WeatherSeed, NPCSeed, MissionSeed, LootSeed, EcologySeed, InteriorSeed, DetailsSeed, FaunaSeed, SkySeed }
    public enum Job { Auto, Eliminate, Vip, Rescue, Intel, Documents, Protect, Recover, Reach, Photo, Convoy, Hold, Extract }
    public enum Side { Quiet, Timed, Unhurt, Paper, Explore, Equipment, Civilian, Cache }
    public enum Site { Village, Town, Farm, Factory, Depot, Station, Base, Tunnel, Cave, Church, Ruin }

    // SplitMix64, high bits for bounded choices. No runtime-dependent string hashes.
    public struct Stream64
    {
        ulong state;
        public Stream64(ulong seed, StreamId domain, int cell = 0)
        {
            state = Mix(seed ^ Mix((ulong)domain + 1) ^ Mix((ulong)cell));
        }
        public static ulong Mix(ulong v)
        {
            unchecked {
                v = (v ^ (v >> 30)) * 0xbf58476d1ce4e5b9UL;
                v = (v ^ (v >> 27)) * 0x94d049bb133111ebUL;
                return v ^ (v >> 31);
            }
        }
        public static ulong Hash(string text)
        {
            ulong n = 14695981039346656037UL;
            foreach (byte b in Encoding.UTF8.GetBytes(text)) n = unchecked((n ^ b) * 1099511628211UL);
            return n;
        }
        public ulong Next() => Mix(unchecked(state += 0x9e3779b97f4a7c15UL));
        public int Pick(int count) => (int)(((Next() >> 32) * (uint)count) >> 32);
    }

    [Serializable]
    public sealed class Config
    {
        public const int Version = 2;
        public int version = Version;
        public ulong seed = 482951;
        public static readonly int[] Sizes = { 500, 1000, 2000, 4000 };
        public static readonly int[] Max = {3,8,10,10,10,10,10,10,10,3,3,64,12,5,1};
        public static readonly int[] Min = {0,0,0,0,0,0,0,0,0,0,0,4,0,0,0};
        // size, biome, relief, ridges, woods, settlements, roads, water, weather, light, difficulty, enemies, job, optional, hardcore
        public int[] v = {1,1,5,4,6,5,5,5,0,1,1,8,5,2,0};
        public int Size => Sizes[v[0]];
        public int Biome => v[1];
        public bool Hardcore => v[14] != 0;
        public Config Copy() => new Config { version = version, seed = seed, v = (int[])v.Clone() };
        public bool Valid()
        {
            if (version==1 && v!=null && v.Length>8 && v[8]>5 || version < 1 || version > Version || v == null || v.Length != Max.Length) return false;
            for (int i = 0; i < v.Length; i++) if (v[i] < Min[i] || v[i] > Max[i]) return false;
            return true;
        }
        public static ulong ParseSeed(string s)
        {
            s = s.Trim();
            if (ulong.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out ulong n)) return n;
            if (long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long k)) return unchecked((ulong)k);
            return Stream64.Hash(s.Normalize(NormalizationForm.FormC));
        }
        public string Code
        {
            get
            {
                var b = Array.ConvertAll(v, i => (byte)i);
                string body = "OP-V" + version + "-" + seed.ToString(CultureInfo.InvariantCulture) + "-" +
                    Convert.ToBase64String(b).Replace('+','.').Replace('/','_');
                return body + "-" + ((uint)Stream64.Hash(body)).ToString("X8");
            }
        }
        public static bool TryCode(string text, out Config result)
        {
            result = null;
            if (string.IsNullOrEmpty(text) || text.Length > 90) return false;
            string[] fields = text.Trim().Split('-');
            if (fields.Length != 5 || fields[0] != "OP" || fields[1] != "V1" && fields[1] != "V2" ||
                !ulong.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out ulong n)) return false;
            try {
                var c = new Config {version = fields[1]=="V1"?1:2, seed = n, v = Array.ConvertAll(Convert.FromBase64String(fields[3].Replace('.','+').Replace('_','/')), i => (int)i)};
                if (!c.Valid() || c.Code != text.Trim()) return false;
                result = c;
                return true;
            } catch (FormatException) { return false; }
        }
    }

    [Serializable]
    public sealed class Record
    {
        public string code, grade;
        public int plays, best;
        public float fastest;
        public bool favorite;
    }
}
