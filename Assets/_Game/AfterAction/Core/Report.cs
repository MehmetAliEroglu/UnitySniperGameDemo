using System;
using System.Collections.Generic;

namespace Debrief
{
    // No Unity objects, game events or economy calls. These are also the v1 save fields.
    [Serializable]
    public sealed class Report
    {
        public string id, level, title, date, weapon, reason;
        public bool success, survival, openCombat;
        public int shots, successful, hits, heads, kills, alarms, detections, waves, credits, xp;
        public int stars, score, masteryStart, masteryEnd, masteryPoints, rank, xpAfter;
        public int goals, done, required, achieved, bonuses, quietShots, multi, movingHeads;
        public float seconds, par = 300, longest, sumDistance, damage, taken, walked, longestHead;
        public int objectives, accuracyPoints, stealth, timing, health, extra, medals, unlocked;
        public int Misses => Math.Max(0, shots - successful);
        public float Accuracy => Ratio(successful, shots);
        public float HeadRatio => Ratio(heads, hits);
        public float Average => hits == 0 ? 0 : sumDistance / hits;
        public int Points => objectives + accuracyPoints + stealth + timing + health + extra;
        public string Grade => GradeFor(Points);
        public static string GradeFor(int n) => n >= 950 ? "S+" : n >= 900 ? "S" : n >= 800 ? "A" : n >= 700 ? "B" : n >= 500 ? "C" : "D";
        static float Ratio(int a, int b) => b > 0 ? Clamp((float)a / b) : 0;
        static float Clamp(float x) => Math.Max(0, Math.Min(1, x));
        static int Part(int weight, float value) => (int)Math.Round(weight * Clamp(value));

        public void Hit(ShotScore shot, float distance, float dealt, bool head, bool moving, bool key, bool killed)
        {
            if (++shot.hits == 1) successful++;
            if (shot.hits == 2) multi++;
            hits++;
            damage += dealt;
            sumDistance += distance;
            longest = Math.Max(longest, distance);
            if (head)
            {
                heads++;
                longestHead = Math.Max(longestHead, distance);
                if (moving) movingHeads++;
            }
            shot.farthest = Math.Max(shot.farthest, distance);
            shot.damage += dealt;
            shot.moving |= moving;
            shot.key |= key;
            shot.head |= head;
            if (killed) shot.kills++;
        }

        public void Evaluate()
        {
            float progress = survival ? Ratio(waves, 10) : success ? 1 : Ratio(achieved, required);
            objectives = Part(350, progress);
            accuracyPoints = Part(200, Accuracy);
            // Replace stealth with defence in forced combat. Never reward dying quickly.
            stealth = openCombat ? Part(200, survival ? Ratio(waves, 5) : progress)
                : Math.Max(0, 200 - 50 * Math.Min(4, detections) - 100 * Math.Min(1, alarms));
            timing = survival ? Part(100, Ratio(waves, 8)) :
                success ? Part(100, 2 - seconds / Math.Max(1, par)) : 0;
            health = Part(100, 1 - taken / (survival ? 500 : 100));
            extra = Math.Min(50, 25 * (Math.Min(2, bonuses) + (multi > 0 ? 1 : 0)
                + (movingHeads > 0 ? 1 : 0) + (longest >= 250 ? 1 : 0) + (waves >= 5 ? 1 : 0)));
            medals = 0;
            for (int i = 0; i < Awards.All.Length; i++)
                if (Awards.All[i].Earned(this)) medals |= 1 << i;
        }
    }

    public class ShotScore
    {
        public int hits, kills;
        public bool head, moving, key;
        public float farthest, damage;
        public float Merit => hits == 0 ? 0 : 500 + Math.Min(farthest, 1200) * .5f +
            (hits - 1) * 350 + (moving ? 130 : 0) + (key ? 250 : 0) +
            (head ? 120 : 0) + (kills > 1 ? 180 : 0) + (head && moving ? 90 : 0);
    }

    public sealed class Awards
    {
        public readonly string name, description;
        public readonly Func<Report, bool> Earned;
        Awards(string name, string description, Func<Report, bool> test)
        { this.name = name; this.description = description; Earned = test; }

        public static readonly Awards[] All = {
            new Awards("Ghost", "Tespit ve alarm olmadan görevi bitir.", r => r.success && !r.openCombat && r.detections + r.alarms == 0),
            new Awards("Sharpshooter", "En az 5 atışta %90 isabete ulaş.", r => r.shots >= 5 && r.Accuracy >= .9f),
            new Awards("Perfect Accuracy", "En az 3 atış yap ve hiç kaçırma.", r => r.shots >= 3 && r.successful == r.shots),
            new Awards("Untouchable", "Hasar almadan görevi tamamla.", r => r.success && r.taken == 0),
            new Awards("Long Distance", "En az 250 m mesafeden isabet ettir.", r => r.longest >= 250),
            new Awards("One Shot Wonder", "Tek atışla birden çok hedefi vur.", r => r.multi > 0),
            new Awards("Silent Professional", "Sadece sessiz atışlarla, alarmsız kazan.", r => r.success && !r.openCombat && r.alarms == 0 && r.shots > 0 && r.quietShots == r.shots),
            new Awards("Speedrunner", "Referans sürenin %70'inde kazan.", r => r.success && r.seconds <= r.par * .7f),
            new Awards("Flawless Mission", "Tüm hedefleri hasarsız ve alarmsız bitir.", r => r.success && r.done == r.goals && r.taken == 0 && r.alarms == 0),
            new Awards("Survivor", "Son Mevzi'de 5 dalga atlat.", r => r.survival && r.waves >= 5),
            new Awards("Eagle Eye", "400 m veya ötesinden kafa isabeti al.", r => r.longestHead >= 400),
            new Awards("Master Sniper", "5 kafa isabeti ve %90 isabetle kazan.", r => r.success && r.heads >= 5 && r.Accuracy >= .9f)
        };
    }

    [Serializable]
    public sealed class Archive
    {
        public int version = 1, awards, bestScore, bestWave;
        public float bestDistance, bestAccuracy;
        public List<Report> recent = new List<Report>();
        public bool Add(Report r)
        {
            foreach (var old in recent) if (old.id == r.id) return false;
            r.unlocked = r.medals & ~awards;
            awards |= r.medals;
            bestDistance = Math.Max(bestDistance, r.longest);
            bestAccuracy = Math.Max(bestAccuracy, r.Accuracy);
            bestScore = Math.Max(bestScore, r.Points);
            bestWave = Math.Max(bestWave, r.waves);
            recent.Insert(0, r);
            if (recent.Count > 20) recent.RemoveRange(20, recent.Count - 20);
            return true;
        }
    }
}
