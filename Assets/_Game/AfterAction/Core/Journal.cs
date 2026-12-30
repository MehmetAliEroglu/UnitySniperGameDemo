using System;
using System.IO;
using UnityEngine;

namespace Debrief
{
    public static class Journal
    {
        public static string PathName => Path.Combine(Application.persistentDataPath, "after-action-v1.json");
        public const int Limit = 256 * 1024;

        static Archive Read(string file, out bool future)
        {
            future = false;
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > Limit) return null;
                var a = JsonUtility.FromJson<Archive>(File.ReadAllText(file));
                if (a == null) return null;
                if (a.version > 1) future = true;
                if (a.version != 1 || a.recent == null || a.recent.Count > 20) return null;
                foreach (var r in a.recent)
                    if (r == null || string.IsNullOrEmpty(r.id) || string.IsNullOrEmpty(r.title) ||
                        r.shots < 0 || r.successful < 0 || r.successful > r.shots || r.Points < 0 || r.Points > 1000 ||
                        float.IsNaN(r.seconds) || float.IsInfinity(r.seconds)) return null;
                return a;
            }
            catch (Exception) { return null; }
        }

        public static Archive Load(string path) =>
            Read(path, out _) ?? Read(path + ".bak", out _) ?? new Archive();

        public static bool Save(Report r, string path)
        {
            try
            {
                var main = Read(path, out bool future);
                if (future) return false;
                var a = main ?? Read(path + ".bak", out future) ?? new Archive();
                if (future) return false;
                if (!a.Add(r)) return true;
                string json = JsonUtility.ToJson(a);
                if (System.Text.Encoding.UTF8.GetByteCount(json) > Limit) return false;
                File.WriteAllText(path + ".tmp", json);
                if (File.Exists(path)) File.Replace(path + ".tmp", path, main != null ? path + ".bak" : null);
                else File.Move(path + ".tmp", path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Görev geçmişi yazılamadı. " + e.Message);
                return false;
            }
        }
    }
}
