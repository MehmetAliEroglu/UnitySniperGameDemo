using System.Collections.Generic;
using UnityEngine;

namespace Debrief
{
    public struct Sample
    {
        public float time;
        public Vector3 position;
        public Quaternion rotation;
        public bool anchor;
        public Sample(float t, Vector3 p, Quaternion q, bool fixedPoint = false)
        { time = t; position = p; rotation = q; anchor = fixedPoint; }
    }

    public sealed class Track
    {
        public const int Limit = 192;
        public readonly List<Sample> frames = new List<Sample>(Limit);
        public Sample Last => frames[frames.Count - 1];

        public void Add(Sample s)
        {
            int n = frames.Count;
            if (n > 0 && s.time < Last.time) return;
            if (n > 0 && s.time == Last.time && s.position == Last.position)
            {
                s.anchor |= Last.anchor;
                frames[n - 1] = s;
                return;
            }
            if (n == Limit)
            {
                int write = 1;
                for (int i = 1; i < n - 1; i++)
                    if (frames[i].anchor || i % 2 == 0) frames[write++] = frames[i];
                if (write >= n - 1) write = n - 2;
                frames[write++] = frames[n - 1];
                frames.RemoveRange(write, n - write);
            }
            frames.Add(s);
        }

        public Sample At(float time)
        {
            if (frames.Count == 0) return default;
            if (time <= frames[0].time) return frames[0];
            if (time >= Last.time) return Last;
            int l = 0, h = frames.Count - 1;
            while (h - l > 1)
            {
                int mid = (l + h) / 2;
                if (frames[mid].time <= time) l = mid; else h = mid;
            }
            Sample a = frames[l], b = frames[h];
            float t = Mathf.InverseLerp(a.time, b.time, time);
            return new Sample(time, Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(a.rotation, b.rotation, t));
        }
    }

    public struct Contact
    {
        public string label;
        public Vector3 point;
        public float time, distance, damage;
        public bool target, killed, head, moving, key;
    }

    // Shared meshes/materials are read only. Bones are stored relative to the target root.
    public sealed class Part
    {
        public Mesh mesh;
        public Material[] materials;
        public Sample local;
        public Vector3 scale;
        public Sample[] bones;
        public Vector3[] boneScale;
    }

    public sealed class Actor
    {
        public readonly Track path = new Track();
        public readonly List<Part> parts = new List<Part>();
    }

    public sealed class Flight : ShotScore
    {
        public int number;
        public string id, weapon;
        public float fired, distance, clock;
        public bool ended, enemyHit;
        public readonly Track path = new Track();
        public readonly List<Contact> contacts = new List<Contact>();
        public readonly List<Actor> actors = new List<Actor>();
        public bool Special => hits > 1 || key || (head && (moving || farthest >= 400));
        public float Duration => path.Last.time;
        public Vector3 Origin => path.frames[0].position;

        public void Start(Report r, string name, float time, Vector3 origin)
        {
            number = ++r.shots;
            id = r.id + "-" + number;
            weapon = name;
            fired = time;
            hits = kills = 0;
            head = moving = key = ended = enemyHit = false;
            distance = farthest = damage = 0;
            contacts.Clear();
            actors.Clear();
            path.frames.Clear();
            path.Add(new Sample(0, origin, Quaternion.identity, true));
        }

        public void Advance(float time, Vector3 position, bool anchor)
        {
            if (ended) return;
            var delta = position - path.Last.position;
            distance += delta.magnitude;
            var q = delta.sqrMagnitude > 1e-9f ? Quaternion.LookRotation(delta) : path.Last.rotation;
            if (path.frames.Count == 1) path.frames[0] = new Sample(0, Origin, q, true);
            path.Add(new Sample(time, position, q, anchor));
        }
    }

    public sealed class Reel
    {
        public const int Capacity = 96;
        public readonly List<Flight> shots = new List<Flight>(Capacity);
        public Flight Best { get; private set; }

        public Flight Begin(Report r, string name, float time, Vector3 origin)
        {
            Flight f = null;
            if (shots.Count == Capacity)
            {
                // Never recycle a flight still referenced by a live bullet, or the best shot.
                for (int i = 0; i < shots.Count; i++)
                {
                    if (shots[i] == Best || !shots[i].ended) continue;
                    f = shots[i];
                    shots.RemoveAt(i);
                    break;
                }
            }
            if (f == null) f = new Flight();
            f.Start(r, name, time, origin);
            if (shots.Count < Capacity) shots.Add(f);
            return f;
        }

        public void End(Flight f)
        {
            if (f.ended) return;
            f.ended = true;
            if (shots.Contains(f) && f.hits > 0 && (Best == null || f.Merit > Best.Merit)) Best = f;
        }
    }

    public sealed class Playback
    {
        public static readonly float[] Speeds = { .1f, .25f, .5f, 1f, 2f };
        public bool playing;
        public float time, length;
        public int speed = 1;
        public void Seek(float seconds) { time = Mathf.Clamp(seconds, 0, length); }
        public void Toggle() { if (time >= length) time = 0; playing = !playing; }
        public void Tick(float realDelta)
        {
            if (!playing) return;
            Seek(time + realDelta * Speeds[speed]);
            if (time >= length) playing = false;
        }
    }
}
