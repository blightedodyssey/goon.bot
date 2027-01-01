using System;
using System.IO;
using UnityEngine;

namespace Gutrot
{
    /// <summary>One life on disk: how far you are, how big, what you hold and everything you ate. The world itself is regrown from its seed.</summary>
    [Serializable]
    public sealed class SaveFile
    {
        public const int Now = 1;

        public int Version = Now;
        public int Evening, Won, Bursts, Dives;
        /// <summary>Meals since the last dive. Older saves do not have it and may dive at once.</summary>
        public int Since = 8;
        public float Clock;
        /// <summary>How full the belly is, from 1 down to 0. An old save has no number and stays full.</summary>
        public float Hunger = 1f;
        /// <summary>The size a burst sends you back to, and the size you are.</summary>
        public float Base = Growth.StartRadius, Radius = Growth.StartRadius;
        /// <summary>0 means a world nobody has seen yet.</summary>
        public int Seed;
        public int[] PowerKinds = new int[0], PowerTiers = new int[0];
        /// <summary>What became of each littermate, as a Fate.</summary>
        public int[] Litter = new int[4];
        public int[] Meals = new int[0];
        public float[] Sizes = new float[0];

        public Power[] Powers
        {
            get
            {
                var held = new Power[PowerKinds.Length];
                for (int i = 0; i < held.Length; i++) held[i] = new Power((FoodKind)PowerKinds[i], (Tier)PowerTiers[i]);
                return held;
            }
            set
            {
                PowerKinds = Array.ConvertAll(value, p => (int)p.Kind);
                PowerTiers = Array.ConvertAll(value, p => (int)p.Tier);
            }
        }

        public Morsel[] Eaten
        {
            get
            {
                var all = new Morsel[Meals.Length];
                for (int i = 0; i < all.Length; i++) all[i] = new Morsel((FoodKind)Meals[i], Sizes[i]);
                return all;
            }
            set
            {
                Meals = Array.ConvertAll(value, m => (int)m.Kind);
                Sizes = Array.ConvertAll(value, m => m.Size);
            }
        }

        /// <summary>Null when the text is not a whole, believable save.</summary>
        public static SaveFile Parse(string json)
        {
            SaveFile s;
            try { s = JsonUtility.FromJson<SaveFile>(json); }
            catch (ArgumentException) { return null; }
            if (s == null || json.IndexOf("\"Version\"", StringComparison.Ordinal) < 0 || s.Version != Now) return null;
            if (s.Evening < 0 || s.Evening >= Gutrot.Evening.All.Length || s.Won < 0 || s.Bursts < 0 || s.Dives < 0 || s.Since < 0 || !(s.Clock >= 0f)) return null;
            if (!Sane(s.Base) || !Sane(s.Radius)) return null;
            if (!(s.Hunger >= 0f && s.Hunger <= 1f)) return null;
            if (s.PowerKinds.Length != s.PowerTiers.Length || s.Meals.Length != s.Sizes.Length || s.Meals.Length > 2000) return null;
            if (s.Litter.Length != 4) return null;
            foreach (int f in s.Litter) if (f < 0 || f > (int)Fate.Eaten) return null;
            int kinds = Enum.GetValues(typeof(FoodKind)).Length;
            foreach (int k in s.PowerKinds) if (k < 0 || k >= kinds) return null;
            foreach (int t in s.PowerTiers) if (t < 0 || t > (int)Tier.Hallowed) return null;
            foreach (int k in s.Meals) if (k < 0 || k >= kinds) return null;
            foreach (float f in s.Sizes) if (!(f > 0f && f < 20f)) return null;
            return s;
        }

        static bool Sane(float r) => r >= Growth.StartRadius * 0.99f && r <= Growth.MaxRadius * 1.01f;

        /// <summary>Finishes a second file first and then swaps them, so a crash never costs you the old one. False if the disk said no.</summary>
        public bool Write(string path)
        {
            try
            {
                string half = path + ".new";
                using (var file = new FileStream(half, FileMode.Create, FileAccess.Write))
                {
                    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(this));
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (File.Exists(path)) File.Replace(half, path, path + ".old"); else File.Move(half, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("could not save: " + e.Message);
                return false;
            }
        }

        /// <summary>The save, or the one before it if that is damaged, or null.</summary>
        public static SaveFile Read(string path)
        {
            if (!File.Exists(path)) return null;
            foreach (string p in new[] { path, path + ".old" })
            {
                try { if (File.Exists(p) && Parse(File.ReadAllText(p)) is SaveFile s) return s; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("could not read the save: " + e.Message); }
            }
            return null;
        }

        /// <summary>This life is over. The last one stays beside it under another name.</summary>
        public static void End(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                File.Copy(path, path + ".ended", true);
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("could not end the save: " + e.Message); }
        }
    }
}
